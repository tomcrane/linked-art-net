using LinkedArtNet.Alignment.Output;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>The index of a written output: every document by its address, and what points at each.</summary>
public sealed class OutputIndexTests : IDisposable
{
    private const string Base = "https://data.example.org/x/";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "out-index-" + Guid.NewGuid().ToString("n"));

    public OutputIndexTests()
    {
        void Doc(string path, string json)
        {
            var file = Path.Combine(_folder, path.Replace('/', Path.DirectorySeparatorChar) + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, json);
        }
        static string Sort(string value) => $"{{\"type\":\"Identifier\",\"content\":\"{value}\",\"classified_as\":[{{\"id\":\"http://vocab.getty.edu/aat/300456575\",\"type\":\"Type\"}}]}}";
        Doc("archive", $"{{\"id\":\"{Base}archive\",\"type\":\"Set\",\"_label\":\"The whole\"}}");
        Doc("archive/set/A", $"{{\"id\":\"{Base}archive/set/A\",\"type\":\"Set\",\"_label\":\"Papers\",\"member_of\":[{{\"id\":\"{Base}archive\",\"type\":\"Set\"}}]}}");
        // two items of the set, written in the wrong order of label: their sort values say which is first
        Doc("archive/item/A_10", $"{{\"id\":\"{Base}archive/item/A_10\",\"type\":\"HumanMadeObject\",\"_label\":\"A letter\",\"identified_by\":[{Sort("A/000010")}],\"member_of\":[{{\"id\":\"{Base}archive/set/A\",\"type\":\"Set\"}}],"
            + $"\"produced_by\":{{\"type\":\"Production\",\"carried_out_by\":[{{\"id\":\"{Base}person/p1\",\"type\":\"Person\"}}]}},\"classified_as\":[{{\"id\":\"{Base}archive/level/item\",\"type\":\"Type\"}},{{\"id\":\"http://vocab.getty.edu/aat/1\",\"type\":\"Type\"}}]}}");
        Doc("archive/item/A_2", $"{{\"id\":\"{Base}archive/item/A_2\",\"type\":\"HumanMadeObject\",\"_label\":\"Zebra drawing\",\"identified_by\":[{Sort("A/000002")}],\"member_of\":[{{\"id\":\"{Base}archive/set/A\",\"type\":\"Set\"}}]}}");
        Doc("person/p1", $"{{\"id\":\"{Base}person/p1\",\"type\":\"Person\",\"_label\":\"Painter, A\"}}");
        // a group whose formation is written inside it, at an address just below its own; another group formed following from that
        Doc("group/g1", $"{{\"id\":\"{Base}group/g1\",\"type\":\"Group\",\"_label\":\"The old firm\",\"dissolved_by\":{{\"id\":\"{Base}group/g1/dissolution\",\"type\":\"Dissolution\"}}}}");
        Doc("group/g2", $"{{\"id\":\"{Base}group/g2\",\"type\":\"Group\",\"_label\":\"The new firm\",\"formed_by\":{{\"id\":\"{Base}group/g2/formation\",\"type\":\"Formation\",\"caused_by\":[{{\"id\":\"{Base}group/g1/dissolution\",\"type\":\"Dissolution\"}}]}}}}");
        File.WriteAllText(Path.Combine(_folder, "_entities.run"), "{}");
        File.WriteAllText(Path.Combine(_folder, "_not-a-document.json"), "{}");
    }

    public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

    [Fact]
    public void A_document_is_found_by_its_address_or_path_with_what_it_is_in_and_what_points_at_it()
    {
        Assert.Equal((false, false), OutputIndex.StateOf(_folder));
        var made = OutputIndex.Build(_folder, Base);
        Assert.Equal(7, made.Documents);
        Assert.Equal(1, made.Missing);   // the level's type has no document
        Assert.Equal((true, false), OutputIndex.StateOf(_folder));

        var index = OutputIndex.Load(_folder);
        Assert.Equal(Base, index.IdentifierBase);
        Assert.Equal(7, index.Documents.Count);
        var set = index.Find(Base + "archive/set/A")!;
        Assert.Same(set, index.Find("archive/set/A"));
        Assert.Same(set, index.Find("archive/set/A.json"));
        Assert.Null(index.Find("archive/set/B"));

        // what it is in, nearest first; the top has members and is in nothing
        var item = index.Find("archive/item/A_10")!;
        Assert.Equal(["Papers", "The whole"], index.Trail(item).Select(d => d.Label));
        Assert.Equal("The whole", Assert.Single(index.Tops(10)).Label);
        Assert.Equal([Base + "archive/level/item"], index.MissingOf(item));

        // what points at the set: its two items, in the order of their sort values, not of their labels
        var group = Assert.Single(index.Inbound(set));
        Assert.Equal(("member_of", "HumanMadeObject", 2), (group.By, group.Type, group.Count));
        Assert.Equal(["Zebra drawing", "A letter"], index.Inbound(set, "member_of", "HumanMadeObject", 0, 10).Select(d => d.Label));
        Assert.Equal(["A letter"], index.Inbound(set, "member_of", "HumanMadeObject", 1, 10).Select(d => d.Label));

        // a link deep in a document says the way to it
        var person = index.Find("person/p1")!;
        Assert.Equal("produced_by/carried_out_by", Assert.Single(index.Inbound(person)).By);

        // a part written inside a document is that document: no dead link, and the one that follows from it points at the group
        var old = index.Find("group/g1")!;
        Assert.Same(old, index.Find("group/g1/dissolution"));
        Assert.Empty(index.MissingOf(old));
        var follows = Assert.Single(index.Inbound(old));
        Assert.Equal(("formed_by/caused_by", "Group"), (follows.By, follows.Type));

        Assert.Equal(["Painter, A"], index.Search("paint", null, 10).Select(d => d.Label));
        Assert.Empty(index.Search("paint", "Set", 10));
        Assert.Equal(["Painter, A"], index.Search("a painter", "Person", 10).Select(d => d.Label));   // the words in any order
        Assert.Contains(("HumanMadeObject", 2), index.ByType());
    }

    [Fact]
    public void An_index_older_than_what_a_writer_last_wrote_is_stale()
    {
        OutputIndex.Build(_folder, Base);
        File.SetLastWriteTimeUtc(Path.Combine(_folder, "_entities.run"), DateTime.UtcNow.AddMinutes(5));
        Assert.Equal((true, true), OutputIndex.StateOf(_folder));
    }
}

[Collection("postgres")]
public class OutputLanguageTests(PostgresFixture pg)
{
    [Fact]
    public async Task A_language_the_profile_gives_no_label_is_named_by_the_authority_without_its_qualifier()
    {
        var term = "http://vocab.getty.edu/aat/3003-test-" + Guid.NewGuid().ToString("N")[..8];
        await pg.Store.PutAuthorityAsync(new LinkedArtNet.Alignment.AuthorityRecord(term, "aat", "Welsh (language)", ["Welsh (language)"], "Language", null, [], null, DateTimeOffset.UtcNow, "test"));
        var profile = new LinkedArtNet.Alignment.Output.OutputProfile { Languages = new() { ["CYM"] = new(term), ["WEL"] = new(term), ["ENG"] = new("http://vocab.example.org/english", "English, as said"), ["XXX"] = new("http://vocab.example.org/unknown") } };
        var named = await LinkedArtNet.Alignment.Output.OutputRuns.NamedLanguagesAsync(pg.Store, profile);
        Assert.Equal("Welsh", named.LanguageOf("cym")!.Label);
        Assert.Equal("Welsh", named.LanguageOf("WEL")!.Label);
        Assert.Equal("English, as said", named.LanguageOf("eng")!.Label);
        Assert.Null(named.LanguageOf("xxx")!.Label);   // not in the index: a link with no label, as before
    }
}
