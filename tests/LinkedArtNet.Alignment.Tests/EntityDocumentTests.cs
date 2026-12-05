using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Output;
using LinkedArtNet.Serialization;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>A project's entity as a Linked Art document (step 4): nothing the store holds of it lost, and what the tool learned added.</summary>
public class EntityDocumentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 0, 0, 0, TimeSpan.Zero);

    private static Entity An(EntityClass cls, string id, string label, string[]? labels = null, Lifespan? life = null, params string[] equivalents) =>
        new("https://data.example.org/x/" + id, "x", cls, label, labels ?? [label], life, [], [], equivalents.Length > 0 ? EntityStatus.Aligned : EntityStatus.Provisional, null,
            [.. equivalents.Select(u => new Equivalent(u, AuthorityUris.SourceOf(u), DecisionMethod.Vote, 1.0, Now))], Now, Now, null);

    private static JsonElement Json(LinkedArtObject doc) => JsonDocument.Parse(LinkedArtJson.Serialize(doc)).RootElement;

    [Fact]
    public void A_person_carries_every_name_the_dates_and_each_identifier()
    {
        var doc = Json(EntityDocument.Of(An(EntityClass.Person, "person/a", "Brettingham, Matthew, the elder", ["Brettingham, Matthew, the elder", "Brettingham, Matthew, 1699-1769", "Brettingham, Matthew"],
            GettyVocabLoader.LifespanFromYears("1699", "1769"), "http://vocab.getty.edu/ulan/500014540", "http://id.loc.gov/authorities/names/n83015270")));
        Assert.Equal("Person", doc.GetProperty("type").GetString());
        Assert.Equal("https://linked.art/ns/v1/linked-art.json", doc.GetProperty("@context").GetString());
        var names = doc.GetProperty("identified_by").EnumerateArray().ToList();
        Assert.Equal(3, names.Count);
        Assert.Equal("http://vocab.getty.edu/aat/300404670", names[0].GetProperty("classified_as")[0].GetProperty("id").GetString());   // the project's name: primary
        Assert.Equal("http://vocab.getty.edu/aat/300264273", names[1].GetProperty("classified_as")[0].GetProperty("id").GetString());   // the others: alternate
        Assert.StartsWith("1699", doc.GetProperty("born").GetProperty("timespan").GetProperty("begin_of_the_begin").GetString());
        Assert.StartsWith("1769", doc.GetProperty("died").GetProperty("timespan").GetProperty("end_of_the_end").GetString());
        Assert.Equal(["http://vocab.getty.edu/ulan/500014540", "http://id.loc.gov/authorities/names/n83015270"],
            doc.GetProperty("equivalent").EnumerateArray().Select(q => q.GetProperty("id").GetString()!).ToArray());
        Assert.All(doc.GetProperty("equivalent").EnumerateArray(), q => Assert.Equal("Person", q.GetProperty("type").GetString()));
    }

    [Fact]
    public void An_entity_nothing_was_found_for_is_still_written_with_no_identifier()
    {
        var doc = Json(EntityDocument.Of(An(EntityClass.Group, "group/b", "Bonhams (Firm : 2001)")));
        Assert.Equal("Group", doc.GetProperty("type").GetString());
        Assert.False(doc.TryGetProperty("equivalent", out _));
    }

    [Fact]
    public void A_place_carries_what_its_authority_record_adds()
    {
        var doc = Json(EntityDocument.Of(An(EntityClass.Place, "place/c", "Edinburgh", null, null, "http://vocab.getty.edu/tgn/7009546"),
            new PlaceFacts("http://vocab.getty.edu/tgn/7009546", 55.95, -3.2, "http://vocab.getty.edu/aat/300008347", "inhabited places", ("https://data.example.org/x/place/d", "Scotland"))));
        Assert.Equal("POINT(-3.2 55.95)", doc.GetProperty("defined_by").GetString());                                // WKT: longitude first
        Assert.Equal("https://data.example.org/x/place/d", doc.GetProperty("part_of")[0].GetProperty("id").GetString());
        Assert.Equal("http://vocab.getty.edu/aat/300008347", doc.GetProperty("classified_as")[0].GetProperty("id").GetString());
    }

    [Fact]
    public void A_subdivided_heading_points_at_its_parts_in_order_whatever_their_class()
    {
        // linked.art, model/concept, "Creation and Influences": a concept that is the coordination of others is influenced by them,
        // "which can refer to any entity": so a query for the place reaches the heading
        var doc = Json(EntityDocument.Of(An(EntityClass.Type, "concept/e", "Arts, Modern--20th century--Scotland"), null,
            [An(EntityClass.Type, "concept/f", "Arts, Modern"), An(EntityClass.Period, "period/g", "twentieth century"), An(EntityClass.Place, "place/d", "Scotland")]));
        var parts = doc.GetProperty("created_by").GetProperty("influenced_by").EnumerateArray().ToList();
        Assert.Equal(["Type", "Period", "Place"], parts.Select(p => p.GetProperty("type").GetString()!).ToArray());
        Assert.Equal(["Arts, Modern", "twentieth century", "Scotland"], parts.Select(p => p.GetProperty("_label").GetString()!).ToArray());
    }

    [Fact]
    public void Working_dates_are_an_activity_not_a_life()
    {
        var active = LocNamesLoader.SplitHeading("Bolton, James, active 1775-1795").Lifespan;
        var doc = Json(EntityDocument.Of(An(EntityClass.Person, "person/h", "Bolton, James", null, active)));
        Assert.False(doc.TryGetProperty("born", out _));
        Assert.Equal("http://vocab.getty.edu/aat/300393177", doc.GetProperty("carried_out")[0].GetProperty("classified_as")[0].GetProperty("id").GetString());
    }

    [Fact]
    public void A_document_goes_in_the_file_its_address_names() =>
        Assert.Equal("person/abc12345.json", EntityOutput.PathOf("https://data.example.org/x/person/abc12345", "https://data.example.org/x/"));
}
