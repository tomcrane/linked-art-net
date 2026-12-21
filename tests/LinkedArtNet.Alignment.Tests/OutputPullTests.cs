using System.Text.Json;
using LinkedArtNet.Alignment.Output;

namespace LinkedArtNet.Alignment.Tests;

public class OutputPullTests
{
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement;

    [Fact]
    public void The_addresses_a_document_points_at_are_given_once_each_under_the_property_that_first_reaches_them()
    {
        var doc = J("""
        {"@context":"https://linked.art/ns/v1/linked-art.json","id":"https://x.org/p/person/a","type":"Person","_label":"A Painter",
         "identified_by":[{"type":"Name","content":"A Painter","classified_as":[{"id":"http://vocab.getty.edu/aat/300404670","type":"Type","_label":"preferred terms"}],
            "language":[{"id":"http://vocab.getty.edu/aat/300388277","type":"Language","_label":"English"}]}],
         "classified_as":[{"id":"http://vocab.getty.edu/aat/300025103","type":"Type","_label":"artists"}],
         "born":{"type":"Birth","took_place_at":[{"id":"https://x.org/p/place/v","type":"Place","_label":"A Village"}]},
         "died":{"type":"Death","took_place_at":[{"id":"https://x.org/p/place/v","type":"Place","_label":"A Village"}]},
         "equivalent":[{"id":"http://vocab.getty.edu/ulan/500000001","type":"Person"}]}
        """);
        var links = OutputPull.Links(doc, "https://x.org/p/person/a");
        Assert.Equal([("classified_as", "http://vocab.getty.edu/aat/300025103"), ("born", "https://x.org/p/place/v"), ("equivalent", "http://vocab.getty.edu/ulan/500000001")], links.Select(l => (l.By, l.Address)));
        Assert.Equal("A Village", links[1].Label);
    }

    [Fact]
    public void A_document_says_itself_in_a_few_lines_and_a_place_gives_its_point()
    {
        var place = J("""
        {"id":"https://x.org/p/place/v","type":"Place","_label":"A Village","defined_by":"POINT(1.0167 51.9667)",
         "identified_by":[{"type":"Name","content":"A Village"},{"type":"Name","content":"Village, A"}],
         "part_of":[{"id":"https://x.org/p/place/c","type":"Place","_label":"A County"}],
         "equivalent":[{"id":"http://vocab.getty.edu/tgn/7000001","type":"Place"}]}
        """);
        var said = OutputPull.Says(place);
        Assert.Equal((51.9667, 1.0167), (said.Latitude, said.Longitude));
        Assert.Equal(["also: Village, A", "part of A County", "the same as http://vocab.getty.edu/tgn/7000001"], said.Lines);
        var person = J("""{"type":"Person","born":{"type":"Birth","timespan":{"type":"TimeSpan","begin_of_the_begin":"1776-01-01T00:00:00Z"}},"referred_to_by":[{"type":"LinguisticObject","content":"A painter of landscapes."}]}""");
        Assert.Equal(["born 1776", "A painter of landscapes."], OutputPull.Says(person).Lines);
        Assert.Null(OutputPull.Point(J("""{"defined_by":"POLYGON((0 0, 1 1))"}""")));
    }
}
