using LinkedArtNet.Alignment.Reconciliation;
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

    [Fact]
    public void The_name_of_another_body_it_is_connected_to_is_not_written_as_another_name_of_this_one()
    {
        var gallery = An(EntityClass.Group, "group/gallery", "A Gallery", ["A Gallery", "A Gallery North", "The Gallery"]);
        var north = An(EntityClass.Group, "group/north", "A Gallery North");
        var branch = new FamilyRelation("a gallery north", "part_of", "a gallery", "A Gallery", "since 2000", "", "a-model") { FromLabel = "A Gallery North" };
        string[] Names(JsonElement d) => [.. d.GetProperty("identified_by").EnumerateArray().Where(n => n.GetProperty("type").GetString() == "Name").Select(n => n.GetProperty("content").GetString()!)];
        Assert.Equal(["A Gallery", "A Gallery North", "The Gallery"], Names(Json(EntityDocument.Of(gallery))));
        Assert.Equal(["A Gallery", "The Gallery"], Names(Json(EntityDocument.Of(gallery, relations: [new("gallery", branch, false, FamilyRelation.SaysBack("part_of"), "A Gallery North", north)]))));
    }

    [Fact]
    public void The_kept_relations_of_a_family_are_said_between_the_groups_and_in_words_with_who_said_them()
    {
        var (later, earlier, larger) = (An(EntityClass.Group, "group/later", "Christie, Manson & Woods"), An(EntityClass.Group, "group/earlier", "Christie & Ansell"), An(EntityClass.Group, "group/larger", "Christie's International"));
        static FamilyRelation R(string kind, string from, string to, string when, bool check = false) => new(from.ToLowerInvariant(), kind, to.ToLowerInvariant(), to, when, "", "a-model", check) { FromLabel = from };
        var follows = R("succeeded_by", "Christie & Ansell", "Christie, Manson & Woods", "1859");
        var branch = R("part_of", "Christie, Manson & Woods", "Christie's International", "1973");
        var outside = R("absorbed", "Christie, Manson & Woods", "Edmiston's", "", check: true);

        var doc = Json(EntityDocument.Of(later, relations:
        [
            new("christie", follows, false, FamilyRelation.SaysBack("succeeded_by"), "Christie & Ansell", earlier),
            new("christie", branch, true, FamilyRelation.Says("part_of"), "Christie's International", larger),
            new("christie", outside, true, FamilyRelation.Says("absorbed"), "Edmiston's", null),       // the other body has no entity: in words only
        ]));
        Assert.Equal(larger.Id, doc.GetProperty("member_of")[0].GetProperty("id").GetString());
        var formed = doc.GetProperty("formed_by");
        Assert.Equal(later.Id + "/formation", formed.GetProperty("id").GetString());
        Assert.Equal("Dissolution", formed.GetProperty("caused_by")[0].GetProperty("type").GetString());
        Assert.Equal(earlier.Id + "/dissolution", formed.GetProperty("caused_by")[0].GetProperty("id").GetString());
        var said = doc.GetProperty("referred_to_by").EnumerateArray().Select(x => x.GetProperty("content").GetString()!).ToList();
        Assert.Equal(2, said.Count);                                                                 // one statement for each source and standing
        Assert.Contains(said, x => x.Contains("Christie & Ansell") && x.Contains("(1859).") && x.Contains("Christie's International") && !x.Contains("as a different body"));
        Assert.Contains(said, x => x.Contains("took over Edmiston's") && !x.Contains("checked"));
        // a sentence whoever told the relation gave for it is used as it stands
        Assert.Equal("Christie & Ansell became Christie, Manson & Woods in 1859.", (R("renamed_to", "Christie & Ansell", "Christie, Manson & Woods", "1859") with { InWords = "Christie & Ansell became Christie, Manson & Woods in 1859" }).Sentence());
        Assert.Equal("A was succeeded by B (about 1900).", R("succeeded_by", "A", "B", "about 1900").Sentence("A", "B"));
        // where each came from is a note on the statement, not words in it
        Assert.Contains(doc.GetProperty("referred_to_by").EnumerateArray(), x => x.GetProperty("referred_to_by")[0].GetProperty("content").GetString() == "Suggested by an AI helper (a-model); not checked against a published source.");

        // a merger is written as a succession: the body that came of it is formed because the one that went into it ended
        var merger = R("merged_into", "Christie & Ansell", "Christie, Manson & Woods", "1859");
        var merged = Json(EntityDocument.Of(later, relations: [new("christie", merger, false, FamilyRelation.SaysBack("merged_into"), "Christie & Ansell", earlier)]));
        Assert.Equal(earlier.Id + "/dissolution", merged.GetProperty("formed_by").GetProperty("caused_by")[0].GetProperty("id").GetString());
        Assert.Equal(earlier.Id + "/dissolution", Json(EntityDocument.Of(earlier, relations: [new("christie", merger, true, FamilyRelation.Says("merged_into"), "Christie, Manson & Woods", later)])).GetProperty("dissolved_by").GetProperty("id").GetString());

        // the other end of the succession has the address its successor points at
        var before = Json(EntityDocument.Of(earlier, relations: [new("christie", follows, true, FamilyRelation.Says("succeeded_by"), "Christie, Manson & Woods", later)]));
        Assert.Equal(earlier.Id + "/dissolution", before.GetProperty("dissolved_by").GetProperty("id").GetString());
    }

    [Fact]
    public void A_name_record_is_called_by_its_Latin_heading_and_a_date_with_no_comma_before_it_is_read()
    {
        Assert.Equal("Schimmel, Annemarie, 1922-2003", LocNamesLoader.PreferredLabel(["\u060C\u0634\u064A\u0645\u0644 1922-2003", "Schimmel, Annemarie, 1922-2003"]));
        Assert.Equal("D\u00FCrer, Albrecht, 1471-1528", LocNamesLoader.PreferredLabel(["D\u00FCrer, Albrecht, 1471-1528"]));
        Assert.Equal("Takeuchi, Jun\u02BCichi, 1941-", LocNamesLoader.PreferredLabel(["\u7AF9\u5185\u9806\u4E00, 1941-", "Takeuchi, Jun\u02BCichi, 1941-"]));
        Assert.Equal("\u7AF9\u5185", LocNamesLoader.PreferredLabel(["\u7AF9\u5185"]));          // no Latin one: what there is
        Assert.Null(LocNamesLoader.PreferredLabel([]));

        var (name, dates, life) = LocNamesLoader.SplitHeading("Green, Lara 1991-");
        Assert.Equal(("Green, Lara", "1991-"), (name, dates));
        Assert.Equal(1991, life!.BeginEarliest!.Value.Year);
        Assert.Equal("Xu, Wei, jin shi 1541-", LocNamesLoader.SplitHeading("Xu, Wei, jin shi 1541-").Name);     // a degree's year, not a life
        Assert.Equal("Henry VIII 1509", LocNamesLoader.SplitHeading("Henry VIII 1509").Name);
    }

    [Fact]
    public void What_is_said_of_an_entity_is_printable_as_it_stands_and_its_source_is_beside_it()
    {
        var doc = Json(EntityDocument.Of(An(EntityClass.Person, "person/n", "Duncan Robinson"), notes:
            [new("Art Historian and Museum Director", "The archive's authority file"), new("Wrote on Stanley Spencer", "An AI helper", Unchecked: true)]));
        var said = doc.GetProperty("referred_to_by").EnumerateArray().ToList();
        Assert.Equal("Art Historian and Museum Director", said[0].GetProperty("content").GetString());
        Assert.Equal("http://vocab.getty.edu/aat/300435422", said[0].GetProperty("classified_as")[0].GetProperty("id").GetString());
        Assert.Equal("The archive's authority file.", said[0].GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.Equal("An AI helper; not checked against a published source.", said[1].GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.Equal("Art Historian", LinkedArtNet.Alignment.Import.DScribeArchiveCollector.SaidOf("""{"name":["X"],"activity":["Art Historian"]}"""));
        Assert.Null(LinkedArtNet.Alignment.Import.DScribeArchiveCollector.SaidOf("""{"name":["X"]}"""));
    }

    [Fact]
    public void An_entity_that_waits_for_a_person_says_so_when_asked_to()
    {
        var doc = Json(EntityDocument.Of(An(EntityClass.Person, "person/w", "Michael Curtiz"), waiting: 2));
        Assert.Equal("Not yet identified in an authority file: 2 possible matches are under review.", doc.GetProperty("referred_to_by")[0].GetProperty("content").GetString());
        Assert.False(Json(EntityDocument.Of(An(EntityClass.Person, "person/w", "Michael Curtiz"))).TryGetProperty("referred_to_by", out _));
    }
}
