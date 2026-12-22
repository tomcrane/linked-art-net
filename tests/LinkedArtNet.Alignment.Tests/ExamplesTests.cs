using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

[Collection("postgres")]
public class ExamplesTests(PostgresFixture pg)
{
    [PostgresFact]
    public async Task A_publishers_place_is_hinted_from_the_table_the_projects_records_and_its_entity()
    {
        // the owner, 2026-11-15, at "Cambridge": 276 of the string's 525 records are Cambridge University Press, four are American
        Assert.Equal("Cambridge, England", PublisherPlaces.Find("Cambridge University Press")!.Place);
        Assert.Equal("http://vocab.getty.edu/tgn/7013527", PublisherPlaces.Find("the MIT press")!.Uri);
        Assert.Equal("Stanford, California", PublisherPlaces.Find("Stanford University Press")!.Place);
        Assert.Null(PublisherPlaces.Find("Yale University Press")); // two offices: absent until an entry can carry several
        Assert.Contains("general knowledge", PublisherPlaces.Notes);

        var ds = "ph" + Guid.NewGuid().ToString("N")[..6];
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var cambridge = await pg.Store.CollectAsync(ds, "place", "Cambridge");
        var cupString = await pg.Store.CollectAsync(ds, "publisher", "Cambridge University Press");
        var cup = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Cambridge University Press"), scheme);
        await pg.Store.DecideAsync(cupString.Id, cup.Id, DecisionMethod.Human, null, "tester");
        static string Fields(string place, string publisher) => $"{{\"place\":[\"{place}\"],\"publisher\":[\"{publisher}\"]}}";
        await pg.Store.PutRecordsAsync(ds, "c1", [new SourceRecord("library", "R3", "Elsewhere", "2001", Fields("Cambridge [England]; New York", "Cambridge University Press"), null)]);
        await pg.Store.PutExamplesAsync([
            new StringExample(cambridge.Id, "R1", "library", "Ten books", "1999", "place", Fields("Cambridge", "Cambridge University Press")),
            new StringExample(cambridge.Id, "R2", "library", "Digital", "2012", "place", Fields("Cambridge", "Kettle's Yard"))]);
        var desk = new ReviewService(pg.Store, scheme, new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions()));
        var recs = await desk.RecordsForAsync(cambridge, null, ProjectManifest.PmcDefault);
        Assert.Equal("publisher", recs.By);
        var hints = recs.Hints["Cambridge University Press"];
        Assert.Equal(["table", "records", "entity"], hints.Select(h => h.From));
        Assert.Equal("Cambridge, England", hints[0].Place); Assert.Equal("http://vocab.getty.edu/tgn/7010874", hints[0].Uri);
        Assert.Equal("Cambridge [England]", hints[1].Place); Assert.Contains("1 record", hints[1].Text);
        Assert.Null(hints[2].Place); Assert.Equal(cup.Id, hints[2].EntityId);
        Assert.False(recs.Hints.ContainsKey("Kettle's Yard")); // nothing known: no hint

        // the project's search: strings whatever their field, one written exactly so first; records by title, with their strings
        var found = await pg.Store.SearchStringsAsync(ds, "cambridge");
        Assert.Equal(["Cambridge", "Cambridge University Press"], found.Select(h => h.String.Raw));
        Assert.Equal((2, (string?)null), (found[0].Records, found[0].Method));
        Assert.Equal((DecisionMethod.Human, cup.Id), (found[1].Method, found[1].EntityId));
        Assert.Empty(await pg.Store.SearchStringsAsync(ds, "100%"));
        var record = Assert.Single(await pg.Store.SearchRecordsAsync(ds, "ten bo"));
        Assert.Equal("R1", record.RecordId);
        Assert.Contains(record.Strings, x => x.Raw == "Cambridge" && x.Id == cambridge.Id);
        Assert.Equal("R2", Assert.Single(await pg.Store.SearchRecordsAsync(ds, "R2")).RecordId);

        // a longer form of a name, in the same field and decided: "Cambridge University Press" for "University Press"; not across fields
        var shortForm = await pg.Store.CollectAsync(ds, cupString.Context, "University Press");
        var longer = Assert.Single(await pg.Store.LongerFormsAsync(shortForm.Id));
        Assert.Equal((cupString.Id, cup.Id, "Cambridge University Press"), (longer.StringId, longer.EntityId, longer.EntityLabel));
        Assert.Empty(await pg.Store.LongerFormsAsync(cambridge.Id));
        // the string as another name's qualifier, after a comma, is not a longer form of it
        var qualifierOf = await pg.Store.CollectAsync(ds, cupString.Context, "Syndics, University Press");
        await pg.Store.DecideAsync(qualifierOf.Id, cup.Id, DecisionMethod.Human, null, "tester");
        Assert.Single(await pg.Store.LongerFormsAsync(shortForm.Id));
        Assert.Empty(await pg.Store.StandingOnAsync(ds, ["http://example.org/nothing-stands-on-this"]));

        // two aligned entities of one label are paired as possibly one, until a note on either says they are two things and names the other
        var now = DateTimeOffset.UtcNow;
        var twinA = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Holburne Museum", Status: EntityStatus.Aligned), scheme);
        var twinB = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Holburne Museum", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(twinA.Id, new Equivalent("http://example.org/holburne-a", "loc", DecisionMethod.Human, 1.0, now));
        await pg.Store.AddEquivalentAsync(twinB.Id, new Equivalent("http://example.org/holburne-b", "ulan", DecisionMethod.Human, 1.0, now));
        var pair = Assert.Single(await pg.Store.PossibleDuplicatesAsync(ds, "Two things: "), d => d.ALabel == "Holburne Museum");
        Assert.True(pair.SameLabel); Assert.False(pair.Linked);
        await pg.Store.AddNoteAsync(ds, twinA.Id, "tester", "Two things: " + twinB.Id);
        Assert.DoesNotContain(await pg.Store.PossibleDuplicatesAsync(ds, "Two things: "), d => d.ALabel == "Holburne Museum");

        // the project's OWN entities of one label are paired too, once a string is decided as each: a person entered in the field for
        // bodies beside the person. One a waiting string merely stands on is not, and nor is one nothing was decided as.
        var asPerson = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Wynter, Adelaide"), scheme);
        var asBody = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Wynter, Adelaide"), scheme);
        var waiting = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Wynter, Adelaide"), scheme);
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "person", "Wynter, Adelaide")).Id, asPerson.Id, DecisionMethod.Minted, null, "tester");
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "body", "Wynter, Adelaide")).Id, asBody.Id, DecisionMethod.Minted, null, "tester");
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "publisher", "Wynter, Adelaide")).Id, waiting.Id, DecisionMethod.Queued, null, "tester");
        var own = Assert.Single(await pg.Store.PossibleDuplicatesAsync(ds, "Two things: "), d => d.ALabel == "Wynter, Adelaide");
        Assert.Equal(new[] { asBody.Id, asPerson.Id }.Order(), new[] { own.AId, own.BId }.Order());
        Assert.False(await pg.Store.HasImportedIdentifiersAsync(ds));
    }

    // four Heritage records in the export's shape: three name Langford's auction house (two kept at two per string), one is Hodgkin's
    // catalogue with a publisher, a place, keywords and a compound keyword; the notes' (HIE) place is the hierarchical one
    private const string Xml = """
        <?xml version="1.0"?>
        <dataexport xmlns="x-schema:EF-34074-Export.dtd" file="MAIN_CAT">
          <record ID="0951249363">
            <stdno>0951249363</stdno>
            <title>Eliot Hodgkin 1905-1987 : painter and collector</title>
            <persauthorfull>Hodgkin, Eliot (author)</persauthorfull>
            <corpauthor>Hazlitt, Gooden &amp; Fox.</corpauthor>
            <medium>Text</medium>
            <place>London</place>
            <publisher>Hazlitt, Gooden &amp; Fox</publisher>
            <year>c1990</year>
            <keywords>Hodgkin, Eliot, 1905-1987</keywords>
            <keywords>Paintings</keywords>
            <keywords>Hodgkin, Eliot, 1905-1987 -- Catalogs</keywords>
            <keywords>Arts, Modern-20th century-Scotland</keywords>
            <notescsvx>(ACN) ||(GEN) Catalogue of an exhibition, 14 March to 10 April 1990.</notescsvx>
          </record>
          <record ID="L1">
            <stdno>L1</stdno>
            <title>A catalogue of the genuine and capital collection of pictures ... which will be sold by auction by Messrs Langford</title>
            <persauthorfull></persauthorfull>
            <corpauthor>Messrs Langford</corpauthor>
            <medium>Text</medium>
            <place>[London]</place>
            <publisher></publisher>
            <year>1760</year>
            <notescsvx>(HIE) London, England||(GEN) Sale catalogue.</notescsvx>
          </record>
          <record ID="L2">
            <stdno>L2</stdno>
            <title>A catalogue of the ... prints and drawings ... sold by auction by Messrs Langford</title>
            <corpauthor>Messrs Langford</corpauthor>
            <medium>Text</medium>
            <year>1761</year>
          </record>
          <record ID="L3">
            <stdno>L3</stdno>
            <title>A third Langford sale</title>
            <corpauthor>Messrs Langford</corpauthor>
            <medium>Text</medium>
            <year>1762</year>
            <series>Les contemporains : BADBYTEuvres et portraits</series>
          </record>
        </dataexport>
        """;

    [PostgresFact]
    public async Task The_records_behind_a_string_are_collected_from_the_library_export()
    {
        var ds = "ex" + Guid.NewGuid().ToString("N")[..6];
        var langford = await pg.Store.CollectAsync(ds, "corpauthor", "Messrs Langford");
        var hodgkin = await pg.Store.CollectAsync(ds, "persauthorfull", "Hodgkin, Eliot (author)");
        var publisher = await pg.Store.CollectAsync(ds, "publisher", "Hazlitt, Gooden & Fox");
        var london = await pg.Store.CollectAsync(ds, "place", "London");
        var londonEngland = await pg.Store.CollectAsync(ds, "place", "London, England");
        var paintings = await pg.Store.CollectAsync(ds, "keywords", "Paintings");
        var compound = await pg.Store.CollectAsync(ds, "keywords", "Hodgkin, Eliot, 1905-1987 -- Catalogs");
        var head = await pg.Store.CollectAsync(ds, "keywords:head", "Hodgkin, Eliot, 1905-1987");
        var cleaned = await pg.Store.CollectAsync(ds, "keywords:sub", "Exhibition catalogues"); // a cleaned form the export does not carry
        var modern = await pg.Store.CollectAsync(ds, "keywords", "Arts, Modern--20th century--Scotland");   // the 2024 process's cleaned form of a raw keyword
        var modernHead = await pg.Store.CollectAsync(ds, "keywords:head", "Arts, Modern");
        var scotland = await pg.Store.CollectAsync(ds, "keywords:sub", "Scotland");
        await pg.Store.LinkPartAsync(compound.Id, 0, head.Id);
        await pg.Store.LinkPartAsync(compound.Id, 1, cleaned.Id);
        var unseen = await pg.Store.CollectAsync(ds, "corpauthor", "Nobody at All");

        var path = Path.Combine(Path.GetTempPath(), ds + ".xml");
        var dump = Path.Combine(Path.GetTempPath(), ds + ".sql");
        await File.WriteAllTextAsync(dump, """
            INSERT INTO public.pmc_subjects_csv (record_id, record_keywords, keywords_cleaned, aat, tgn, ulan) VALUES ('0951249363', 'Arts, Modern-20th century-Scotland', 'Arts, Modern--20th century--Scotland', null, null, null);
            INSERT INTO public.pmc_subjects_csv (record_id, record_keywords, keywords_cleaned, aat, tgn, ulan) VALUES ('X', 'O''Neill, Hugh-Biography', 'O''Neill, Hugh--Biography', null, null, '500000001');
            """);
        var map = HeritageExampleCollector.ReadCleanedKeywords(dump);
        Assert.Equal("Arts, Modern--20th century--Scotland", map["Arts, Modern-20th century-Scotland"]);
        Assert.Equal("O'Neill, Hugh--Biography", map["O'Neill, Hugh-Biography"]); // the doubled quote undone
        // the March 2024 export carries one byte that is not UTF-8 (0x9D in a series field); the collector reads past it
        var bytes = System.Text.Encoding.UTF8.GetBytes(Xml);
        var marker = System.Text.Encoding.UTF8.GetBytes("BADBYTE");
        var at = bytes.AsSpan().IndexOf(marker);
        Assert.True(at > 0);
        await File.WriteAllBytesAsync(path, [.. bytes[..at], (byte)0x9D, .. bytes[(at + marker.Length)..]]);
        try
        {
            var report = await new HeritageExampleCollector(pg.Store, map).CollectAsync(ds, path, "test-export", perString: 2);
            Assert.Equal(4, report.Records);
            Assert.Equal((1, 2), report.ByContext["corpauthor"]); // Langford covered, Nobody not
            Assert.Equal((2, 2), report.ByContext["place"]);     // the element and the notes' hierarchical place

            var langfords = await pg.Store.ExamplesForAsync(langford.Id, 3);
            Assert.Equal(2, langfords.Count); // three records name the house; two kept
            Assert.All(langfords, e => { Assert.Equal("corpauthor", e.Field); Assert.Equal("test-export", e.Source); });
            Assert.Contains(langfords, e => e.RecordId == "L1" && e.Date == "1760" && e.Title!.Contains("sold by auction"));
            var (name, values) = langfords.First(e => e.RecordId == "L1").NamingFields().First();
            Assert.Equal("corpauthor", name); Assert.Equal(["Messrs Langford"], values); // the string's own field leads the card

            var h = Assert.Single(await pg.Store.ExamplesForAsync(hodgkin.Id, 3));
            Assert.Equal("0951249363", h.RecordId); Assert.Equal("c1990", h.Date); Assert.Equal("persauthorfull", h.Field);
            Assert.Single(await pg.Store.ExamplesForAsync(publisher.Id, 3));
            Assert.Equal(2, (await pg.Store.ExamplesForAsync(london.Id, 3)).Count); // Hodgkin's "London" and Langford's "[London]", the brackets trimmed
            Assert.Single(await pg.Store.ExamplesForAsync(londonEngland.Id, 3)); // the (HIE) place
            Assert.Single(await pg.Store.ExamplesForAsync(paintings.Id, 3));
            Assert.Single(await pg.Store.ExamplesForAsync(head.Id, 3));          // the head of the compound keyword, matched as a part
            Assert.Empty(await pg.Store.ExamplesForAsync(cleaned.Id, 3));
            Assert.Single(await pg.Store.ExamplesForAsync(modern.Id, 3));     // reached through the cleaned form
            Assert.Single(await pg.Store.ExamplesForAsync(modernHead.Id, 3)); // and its parts
            Assert.Single(await pg.Store.ExamplesForAsync(scotland.Id, 3));
            Assert.Empty(await pg.Store.ExamplesForAsync(unseen.Id, 3));

            // the desk: a part with no examples of its own shows its parents'
            var desk = new ReviewService(pg.Store, new IdentifierScheme("https://data.example.org/" + ds), new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds), [], ProjectManifest.PmcDefault.ToOptions()));
            var viaParent = await desk.ExamplesForAsync(cleaned.Id);
            Assert.Equal("0951249363", Assert.Single(viaParent).RecordId);

            // collected again, the source's examples are replaced, not doubled
            Assert.Equal(13, await pg.Store.ClearExamplesAsync(ds, "test-export"));
            Assert.Empty(await pg.Store.ExamplesForAsync(langford.Id, 3));
            var again = await new HeritageExampleCollector(pg.Store, map).CollectAsync(ds, path, "test-export", perString: 3);
            Assert.Equal(3, (await pg.Store.ExamplesForAsync(langford.Id, 3)).Count);
            Assert.Equal(14, again.Examples);

            // records and occurrences (doc 12 section 14.1 and 14.2): every record has its row, whether or not a string of the store's
            // is in it; a string's records are counted and grouped by a field; a part knows the whole value it is a part of
            var systems = Assert.Single(await pg.Store.RecordSystemsAsync(ds));
            Assert.Equal(("test-export", 4, 0), (systems.System, systems.Records, systems.Gone));
            Assert.Equal(3, await pg.Store.RecordCountAsync(langford.Id));
            var groups = await pg.Store.RecordGroupsAsync(langford.Id, "year", groups: 5, perGroup: 2);
            Assert.Equal(3, groups.Sum(g => g.Records));
            Assert.All(groups, g => Assert.InRange(g.First.Count, 1, 2));
            Assert.Equal(modern.Id, Assert.Single(await pg.Store.ExamplesForAsync(modernHead.Id, 3)).ParentStringId);
            Assert.Null(Assert.Single(await pg.Store.ExamplesForAsync(modern.Id, 3)).ParentStringId);
            // a later export without a record: the record is marked gone and kept
            var fewer = path + ".fewer.xml";
            var xml = await File.ReadAllTextAsync(path, System.Text.Encoding.Latin1);
            var cut = xml.IndexOf("<record ID=\"L1\"", StringComparison.Ordinal);
            var end = xml.IndexOf("</record>", cut, StringComparison.Ordinal) + "</record>".Length;
            await File.WriteAllTextAsync(fewer, xml[..cut] + xml[end..], System.Text.Encoding.Latin1);
            try
            {
                await pg.Store.ClearExamplesAsync(ds, "test-export");
                var collector = new HeritageExampleCollector(pg.Store, map);
                var later = await collector.CollectAsync(ds, fewer, "test-export", collect: "later");
                Assert.Equal(3, later.Records); Assert.Equal(1, collector.Gone);
                var after = Assert.Single(await pg.Store.RecordSystemsAsync(ds));
                Assert.Equal((4, 1, "later"), (after.Records, after.Gone, after.LastCollect));
                Assert.Equal(2, await pg.Store.RecordCountAsync(langford.Id));
            }
            finally { File.Delete(fewer); }
        }
        finally { File.Delete(path); File.Delete(dump); }
    }

    [Fact]
    public void A_record_yields_one_string_a_value_to_a_project_that_has_none()
    {
        var record = System.Xml.Linq.XElement.Parse("""
            <record ID="R1">
              <persauthorfull>Smith, Ann (author)</persauthorfull>
              <persauthorfull>Taride, Alphonse (publisher)</persauthorfull>
              <persauthorfull>[Jones, Mary] (addressee)</persauthorfull>
              <corpauthor>[Tate Gallery]</corpauthor>
              <publisher>[Osterley Park]</publisher>
              <publisher>Tate ; Ipswich Borough Council</publisher>
              <keywords>Hodgkin, Eliot, 1905-1987-Exhibitions</keywords>
              <keywords>Art, Modern</keywords>
              <place>[London]</place>
            </record>
            """);
        var cleaned = new Dictionary<string, string> { ["Hodgkin, Eliot, 1905-1987-Exhibitions"] = "Hodgkin, Eliot, 1905-1987--Exhibitions" };
        var made = HeritageExampleCollector.Primaries(record, cleaned).ToList();
        Assert.Equal(
        [
            ("persauthorfull", "Smith, Ann (author)"),
            ("publisher", "Taride, Alphonse (publisher)"),               // a publisher's string, and no author's
            ("keywords", "[Jones, Mary] (addressee)"),                   // a subject (its outer brackets are not a pair around the whole)
            ("corpauthor", "Tate Gallery"),
            ("publisher", "Osterley Park"),
            ("publisher", "Tate ; Ipswich Borough Council"),             // the list whole: the reconcile makes its members
            ("keywords", "Hodgkin, Eliot, 1905-1987--Exhibitions"),      // the cleaned form, whole: no head or subdivision here
            ("keywords", "Art, Modern"),
            ("place", "London"),
        ], made);
    }

    [Fact]
    public void A_manifest_says_which_records_and_values_a_collect_makes_no_strings_of()
    {
        var manifest = LinkedArtNet.Alignment.Reconciliation.ProjectManifest.PmcDefault;
        string? Out(string xml)
        {
            var record = System.Xml.Linq.XElement.Parse(xml);
            return manifest.LeftOut(f => f == "id" ? [record.Attribute("ID")!.Value] : record.Elements(f).Select(e => e.Value.Trim()).ToList());
        }
        // a class of material, only where a second field agrees
        Assert.Contains("photographic archive", Out("<record ID='E1'><class>PHOTOGRAPHIC ARCHIVE</class><corpauthor>Paul Mellon Centre for Studies in British Art photographic archive</corpauthor></record>"));
        Assert.Null(Out("<record ID='E2'><class>PHOTOGRAPHIC ARCHIVE</class><corpauthor>Tate Photographic Archive</corpauthor></record>"));
        // case and round brackets apart; a value that starts with the text
        Assert.Equal("missing from the shelf", Out("<record ID='M1'><class>(Missing)</class></record>"));
        Assert.Equal("a journal", Out("<record ID='P1'><class>JOURNALS - V</class><class>Library Store 2</class></record>"));
        Assert.Equal("a journal", Out("<record ID='P2'><medium>Journal</medium></record>"));
        Assert.NotNull(Out("<record ID='Q$'><medium>Text</medium></record>"));
        // a record on the shelf, and one still being catalogued, yield their strings
        Assert.Null(Out("<record ID='B1'><class>IN PROCESS</class><medium>Text</medium></record>"));

        Assert.False(manifest.Makes("publisher", "Printed for J. Johnson"));
        Assert.False(manifest.Makes("publisher", "[printed by W Hawkes Smith"));
        Assert.True(manifest.Makes("publisher", "Printworks"));
        Assert.False(manifest.Makes("persauthorfull", "Sargent, John Singer [1856-1925] (former owner)"));
        Assert.False(manifest.Makes("persauthorfull", "Croft-Murray, Edward (donor)"));
        Assert.True(manifest.Makes("persauthorfull", "Smith, Ann (author)"));
        Assert.True(manifest.Makes("keywords", "Printed for the author"));
        // a manifest that lists nothing leaves nothing out
        Assert.Null(new LinkedArtNet.Alignment.Reconciliation.ProjectManifest().LeftOut(f => ["MISSING"]));
        // and the rules travel in the project's saved manifest
        var again = LinkedArtNet.Alignment.Reconciliation.ProjectManifest.FromJson(manifest.ToJson());
        Assert.Equal(manifest.LeaveOut.Count, again.LeaveOut.Count);
        Assert.Equal(manifest.RolesNotMade, again.RolesNotMade);
    }

    [Fact]
    public void A_works_contributor_is_set_beside_the_catalogues_name()
    {
        // the record's own title: the main title, whole, in the work's line; case and punctuation apart
        Assert.Equal("The history and treasures of Windsor Castle", LinkedArtNet.Alignment.Authorities.LocWorks.MainTitle("The history and treasures of Windsor Castle / by B.J.W. Hill"));
        Assert.Equal("Gordon Craig", LinkedArtNet.Alignment.Authorities.LocWorks.MainTitle("Gordon Craig : the story of his life"));
        // a kept work is the record's own book when its line ends at the main title, or goes on with the record's subtitle or with dates
        static bool Own(string record, string work) => LinkedArtNet.Alignment.Authorities.LocWorks.IsOfRecord(record, work);
        Assert.True(Own("Ivon Hitchens : space through colour", "Khoroche, Peter. Ivon Hitchens"));
        Assert.True(Own("The formation of English Gothic : architecture and identity / Peter Draper", "Draper, Peter. The formation of English Gothic : architecture and identity"));
        Assert.True(Own("Joseph Wright", "Firth, C. H. (Charles Harding), 1857-1936. Joseph Wright, 1855-1930"));
        Assert.False(Own("Tom Hunter : the way home", "Hunter, Tom. Tom Hunter, working in the coal mines"));
        Assert.False(Own("Glenn Brown : etchings (portraits)", "Brown, Glenn, 1854-1932. Glenn Brown's History of the United States Capitol"));
        Assert.False(Own("Views of nature : four centuries of watercolours from Winchester College", "Humboldt, Alexander von, 1769-1859. Views of nature, or, The sublime phenomena of creation"));
        Assert.False(Own("Matthew Darbyshire : an exhibition for modern living", "Mann, Matthew D. (Matthew Darbyshire), 1845-1921. A system of gynecology"));
        Assert.False(Own("Michael Cooper", "Michael Cooper's buyer's guide to New Zealand wines"));
        Assert.True(LinkedArtNet.Alignment.Authorities.LocWorks.IsOf("The history and treasures of Windsor Castle", "Hill, B. J. W. (Barrington Julian Warren). The history and treasures of Windsor Castle"));
        Assert.False(LinkedArtNet.Alignment.Authorities.LocWorks.IsOf("Gordon Craig : the story of his life", "Craig, Edward Gordon, 1872-1966. Edward Gordon Craig correspondence"));
        // the heading may be the string's person: the surname, and the string's first forename or initial among the heading's
        Assert.True(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("Hill, J W", "Hill, B. J. W. (Barrington Julian Warren)"));
        Assert.True(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("Newman, Lindsay", "Newman, L. M. (Lindsay Mary)"));
        Assert.True(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("Schumann-Bacia, Eva-Maria", "Schumann-Bacia, Eva, 1950-"));
        Assert.True(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("House, John", "House, John, 1945-2012"));
        Assert.False(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("Shepard, Minette", "Shepard, Ernest H. (Ernest Howard), 1879-1976"));
        Assert.False(LinkedArtNet.Alignment.Authorities.LocWorks.MayBe("Hill, J W", "Hayward Gallery"));
    }

    [PostgresFact]
    public async Task The_projects_search_finds_a_string_without_its_accents_and_by_its_name_turned_round()
    {
        var ds = "ss-" + Guid.NewGuid().ToString("N")[..6];
        var cordoba = "C" + (char)0xF3 + "rdoba";
        var lodz = "" + (char)0x141 + (char)0xF3 + "d" + (char)0x17A; // the last letter of the table, and one in its middle
        await pg.Store.CollectAsync(ds, "place", cordoba);
        await pg.Store.CollectAsync(ds, "place", lodz);
        await pg.Store.CollectAsync(ds, "persauthorfull", "Reiss, Stephen (introduction by)");
        await pg.Store.CollectAsync(ds, "persauthorfull", "Erni, Hans (essay by)");
        await pg.Store.CollectAsync(ds, "keywords", "Modernism (Art)");
        Assert.Contains(await pg.Store.SearchStringsAsync(ds, "Cordoba"), h => h.String.Raw == cordoba);
        Assert.Contains(await pg.Store.SearchStringsAsync(ds, cordoba), h => h.String.Raw == cordoba);
        Assert.Contains(await pg.Store.SearchStringsAsync(ds, "Lodz"), h => h.String.Raw == lodz);
        Assert.Contains(await pg.Store.SearchStringsAsync(ds, "Stephen Reiss"), h => h.String.Raw.StartsWith("Reiss, Stephen"));
        // a match at the start of a word before one inside a word
        var erni = await pg.Store.SearchStringsAsync(ds, "Erni");
        Assert.Equal("Erni, Hans (essay by)", erni[0].String.Raw);
        Assert.Contains(erni, h => h.String.Raw == "Modernism (Art)");
        Assert.Empty(await pg.Store.SearchStringsAsync(ds, "100%"));
    }

    [PostgresFact]
    public async Task A_project_is_removed_whole_and_its_neighbour_is_not_touched()
    {
        var gone = "rm-" + Guid.NewGuid().ToString("N")[..6];
        var kept = "rk-" + Guid.NewGuid().ToString("N")[..6];
        foreach (var ds in new[] { gone, kept })
        {
            var now = DateTimeOffset.UtcNow;
            await pg.Store.UpsertProjectAsync(new Project(ds, ds, null, "https://data.example.org/" + ds + "/", null, now, now));
            await pg.Store.CollectAsync(ds, "publisher", "Removal Press");
            await pg.Store.CollectAsync(ds, "place", "Removalton");
        }
        var look = await pg.Store.RemoveProjectAsync(gone, remove: false);
        Assert.False(look.Removed);
        Assert.Equal(2, look.Holds.Single(h => h.Table == "source_strings").Rows);
        Assert.NotNull(await pg.Store.FindSourceStringAsync(gone, "place", "Removalton"));
        var done = await pg.Store.RemoveProjectAsync(gone, remove: true);
        Assert.True(done.Removed);
        Assert.Null(await pg.Store.FindSourceStringAsync(gone, "place", "Removalton"));
        Assert.Null(await pg.Store.GetProjectAsync(gone));
        Assert.All((await pg.Store.RemoveProjectAsync(gone, remove: false)).Holds, h => Assert.Equal(0, h.Rows));
        Assert.NotNull(await pg.Store.FindSourceStringAsync(kept, "place", "Removalton"));
        Assert.NotNull(await pg.Store.GetProjectAsync(kept));
        Assert.True((await pg.Store.RemoveProjectAsync(kept, remove: true)).Removed);
    }

    [PostgresFact]
    public async Task An_entity_is_shown_the_kept_relations_that_touch_it_from_either_end()
    {
        var ds = "fr-" + Guid.NewGuid().ToString("N")[..6];
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var branch = await pg.Store.CollectAsync(ds, "publisher", "Finch, Able Inc.");
        var house = await pg.Store.CollectAsync(ds, "publisher", "Finch, Able & Co.");
        var houseAgain = await pg.Store.CollectAsync(ds, "corpauthor", "Finch Able and Company");
        var branchEntity = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Finch, Able Inc."), scheme);
        var houseEntity = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Finch, Able & Co."), scheme);
        await pg.Store.DecideAsync(branch.Id, branchEntity.Id, DecisionMethod.Human);
        await pg.Store.DecideAsync(house.Id, houseEntity.Id, DecisionMethod.Human);
        await pg.Store.DecideAsync(houseAgain.Id, houseEntity.Id, DecisionMethod.Human);
        string F(string raw) => string.Join(' ', Families.Fold(raw));
        // the relation is told of one spelling of the house; the entity holds it under another spelling of the same thing
        var rule = new FamilyRule("finch", [new FamilyThing("Finch, Able & Co.", [F("Finch, Able & Co."), F("Finch Able and Company")])], [F("Finch, Able Inc."), F("Finch, Able & Co."), F("Finch Able and Company")],
            Relations:
            [
                new FamilyRelation(F("Finch, Able Inc."), "part_of", F("Finch Able and Company"), "Finch Able and Company", "from 1920", "its New York office", "a model") { FromLabel = "Finch, Able Inc." },
                new FamilyRelation(F("Finch, Able & Co."), "renamed_to", null, "Able Press", "1985", "", "a model") { FromLabel = "Finch, Able & Co." },
            ]);
        var manifest = ProjectManifest.PmcDefault with { Families = [rule] };
        var ofBranch = await FamilyRelations.ForEntityAsync(pg.Store, ds, manifest, branchEntity, [branch]);
        var one = Assert.Single(ofBranch);
        Assert.True(one.Outgoing);
        Assert.Equal(houseEntity.Id, one.Other!.Id);                       // the other end found as an entity of the project
        Assert.StartsWith("is a branch", one.Says);
        var ofHouse = await FamilyRelations.ForEntityAsync(pg.Store, ds, manifest, houseEntity, [house, houseAgain]);
        Assert.Equal(2, ofHouse.Count);
        Assert.Contains(ofHouse, c => !c.Outgoing && c.Other!.Id == branchEntity.Id && c.Says.StartsWith("has as a branch"));   // read from the other end
        Assert.Contains(ofHouse, c => c.Outgoing && c.Other is null && c.OtherLabel == "Able Press");                             // a body the project has no entity of
        Assert.Empty(await FamilyRelations.ForEntityAsync(pg.Store, ds, ProjectManifest.PmcDefault, houseEntity, [house]));
        await pg.Store.RemoveProjectAsync(ds, remove: true);
    }

    [PostgresFact]
    public async Task What_was_kept_as_different_on_the_families_page_is_not_decided_together()
    {
        var ds = "ka-" + Guid.NewGuid().ToString("N")[..6];
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var tag = Guid.NewGuid().ToString("N")[..5];
        // one source's record, named for the old gallery; the project already has an entity of that name
        var (old, branch) = ($"Harrow{tag} Gallery", $"Harrow{tag} Gallery Northside");
        var gallery = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, old, [old, branch], Status: EntityStatus.Aligned), scheme);
        string F(string raw) => string.Join(' ', Families.Fold(raw));
        var kept = ProjectManifest.PmcDefault with { Families = [new FamilyRule("harrow" + tag, [new FamilyThing(old, [F(old), F("The " + old)])], [F(old), F("The " + old), F(branch)])] };
        var without = new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions());
        var with = new Reconciler(pg.Store, scheme, [], kept.ToOptions());
        var theBranch = await pg.Store.CollectAsync(ds, "publisher", branch);
        var theOld = await pg.Store.CollectAsync(ds, "publisher", "The " + old);
        // with nothing said, the branch's name is taken for the entity that lists it among its names
        Assert.Equal(Outcome.MatchedStore, (await without.EvaluateAsync(ds, theBranch)).Outcome);
        // said to be different: the branch stands apart and goes to the desk, the reason given; the gallery's own other spelling still matches
        var held = await with.EvaluateAsync(ds, theBranch);
        Assert.Equal(Outcome.Queued, held.Outcome);
        Assert.Contains("family", held.Note);
        Assert.Contains(held.Groups.SelectMany(g => g.Members), m => m.Reason.Contains("kept apart on the Families page"));
        Assert.Equal(Outcome.MatchedStore, (await with.EvaluateAsync(ds, theOld)).Outcome);
        Assert.Equal(gallery.Id, (await with.EvaluateAsync(ds, theOld)).StoreMatch!.Id);
        await pg.Store.RemoveProjectAsync(ds, remove: true);
    }
}
