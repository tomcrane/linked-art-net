using LinkedArtNet.Agents;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

public class NameMatcherTests
{
    [Fact]
    public void Keys_cover_folded_and_reordered_forms()
    {
        var keys = NameMatcher.Keys("Dürer, Albrecht");
        Assert.Contains("dürer, albrecht", keys);
        Assert.Contains("durer, albrecht", keys);
        Assert.Contains("albrecht dürer", keys);
        Assert.Contains("albrecht durer", keys);
        Assert.Contains("smith, john", NameMatcher.Keys("John Smith"));
        Assert.Contains("knight frank rutley", NameMatcher.Keys("Knight, Frank & Rutley"));
        Assert.Contains("thomas agnew sons", NameMatcher.Keys("Thos. Agnew & Sons Ltd"));
        Assert.Contains("langford", NameMatcher.Keys("Messrs Langford"));
        Assert.Equal(["tate gallery"], NameMatcher.Keys("Tate Gallery").Where(k => k == "tate gallery"));
        Assert.Empty(NameMatcher.Keys("  "));
    }

    [Theory]
    [InlineData("smith, john", "smith, john", 1.0)]
    [InlineData("dürer, albrecht", "durer, albrecht", 0.97)]
    [InlineData("smith, john", "john smith", 0.93)]
    [InlineData("smith, j.", "smith, john", 0.85)]
    [InlineData("smith, j. a.", "smith, john arthur", 0.85)]
    [InlineData("thos. agnew & sons ltd", "thomas agnew & sons", 0.95)]
    [InlineData("landmark trust (great britain)", "landmark trust", 0.85)] // the qualifier is a disambiguator: review, not acceptance
    [InlineData("smith, john (clergyman)", "smith, john (painter)", 0.85)]
    [InlineData("messrs. langford", "langford", 0.95)]
    [InlineData("knight, frank & rutley", "knight frank and rutley", 0.95)] // "&" and "and" compare equal in the canonical form
    [InlineData("smith, john", "smyth, john", 0.82)] // one letter off: edit similarity, below acceptance and above review
    [InlineData("tate gallery", "national gallery", 0.267)]
    [InlineData("rembrandt", "vermeer", 0.0)]
    [InlineData("w e h", "hurcomb, w e", 0.4)] // all initials on one side: nothing to anchor on (word overlap only), and no crash
    public void Scores_rank_exact_folded_reordered_initials_then_fuzzy(string a, string b, double expected) =>
        Assert.Equal(expected, NameMatcher.Score(a, b), 2);

    [Theory]
    [InlineData("Thos. Agnew & Sons Ltd", "thomas agnew sons")]
    [InlineData("Messrs Waterer & Sons", "waterer sons")]
    [InlineData("Marlborough Galerie AG", "marlborough galerie")]
    [InlineData("Pedro Sá", "pedro sá")] // a suffix that is also a surname is not stripped
    [InlineData("Jon Smith", "jon smith")] // a short form that is also a name is not expanded
    [InlineData("England & Co.", "england co")]
    [InlineData("Hazlitt, Gooden and Fox", "hazlitt gooden fox")]
    [InlineData("Lisson Gallery (New York, N.Y.)", "lisson gallery")]
    [InlineData("Christie's East (Firm)", "christies east")]
    [InlineData("(Firm)", "firm")]
    [InlineData("Ltd", "ltd")] // a name that is only a suffix is left alone
    public void Canonical_forms_expand_abbreviations_and_drop_firm_noise(string raw, string canonical) => Assert.Equal(canonical, NameForms.Canonical(StringKey.Normalise(raw)));

    [Theory]
    [InlineData("dürer", "durer")]
    [InlineData("straße", "strasse")]
    [InlineData("søren", "soren")]
    [InlineData("łódź", "lodz")]
    [InlineData("plain", "plain")]
    public void Folding_strips_diacritics(string key, string folded) => Assert.Equal(folded, StringKey.Fold(key));
}

public class NTriplesTests
{
    [Fact]
    public void Lines_parse_with_escapes_languages_datatypes_and_blank_nodes()
    {
        var text = """
            # a comment
            <http://a/s> <http://a/p> <http://a/o> .
            <http://a/s> <http://a/label> "Dürer, \"Albrecht\""@en .
            <http://a/s> <http://a/start> "1471"^^<http://www.w3.org/2001/XMLSchema#gYear> .
            _:b1 <http://a/p> "plain" .
            this line is broken
            <http://a/s> <http://a/p> <http://a/missing-dot>
            """;
        var triples = NTriples.ReadText(text).ToList();
        Assert.Equal(4, triples.Count);
        Assert.Equal(new Triple("http://a/s", "http://a/p", "http://a/o", false), triples[0]);
        Assert.Equal("Dürer, \"Albrecht\"", triples[1].Object);
        Assert.Equal("en", triples[1].Lang);
        Assert.True(triples[1].IsLiteral);
        Assert.Equal("http://www.w3.org/2001/XMLSchema#gYear", triples[2].Datatype);
        Assert.Equal("_:b1", triples[3].Subject);
    }

    [Fact]
    public void Report_csv_cells_cannot_run_as_formulas()
    {
        var s = new SourceString(1, "ds", "ctx", "=HYPERLINK(\"http://evil\")", "=hyperlink", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1);
        var reading = new StringReading(s, s.Raw, [], [EntityClass.Person], null, [], [], null);
        var line = ShadowRun.CsvLine(new ShadowItem(s, new Decision(1, 1, null, "imported", null, null, DateTimeOffset.UtcNow, null, null, true), null, new Evaluation(Outcome.Minted, reading, []), Verdict.OldLocal));
        Assert.Contains("\"'=HYPERLINK(\"\"http://evil\"\")\"", line);
    }

    [Fact]
    public void A_bad_escape_fails_its_line_and_not_the_load()
    {
        var triples = NTriples.ReadText("<http://a/s> <http://a/p> \"bad \\U0011FFFF\" .\n<http://a/s> <http://a/p> \"surrogate \\U0000D800\" .\n<http://a/s> <http://a/p> \"fine \\U0001F600\" .").ToList();
        Assert.Single(triples);
        Assert.Equal("fine \U0001F600", triples[0].Object);
    }

    [Fact]
    public void Getty_helpers_canonicalise_links_and_read_year_bounds()
    {
        Assert.Equal("http://www.wikidata.org/entity/Q5580", GettyVocabLoader.CanonicalSameAs("https://wikidata.org/wiki/Q5580"));
        Assert.Equal("http://id.loc.gov/authorities/names/n79118011", GettyVocabLoader.CanonicalSameAs("https://id.loc.gov/authorities/names/n79118011"));
        Assert.Equal("http://viaf.org/viaf/98031201", GettyVocabLoader.CanonicalSameAs("https://viaf.org/viaf/98031201")); // as the ULAN VIAF alignment file writes them
        var l = GettyVocabLoader.LifespanFromYears("1471", "1528")!;
        Assert.Equal(1471, l.BeginEarliest!.Value.Year);
        Assert.Equal(1528, l.EndLatest!.Value.Year);
        Assert.Equal("1471-1528", l.Text);
        var bce = GettyVocabLoader.LifespanFromYears("-500", null)!;
        Assert.True(bce.IsEmpty);
        Assert.Equal("-500", bce.Text);
        Assert.Null(GettyVocabLoader.LifespanFromYears(null, null));
    }
}

public class LocHeadingTests
{
    [Theory]
    [InlineData("185X", 1850, 1859)]
    [InlineData("18XX", 1800, 1899)]
    [InlineData("1471", 1471, 1471)]
    [InlineData("-0469", null, null)]
    [InlineData("19uu", 1900, 1999)]
    public void Edtf_years_read_as_ranges_and_bce_stays_text(string token, int? from, int? to)
    {
        var (f, t) = LocNamesLoader.ParseYear(token);
        Assert.Equal(from, f);
        Assert.Equal(to, t);
    }

    [Theory]
    [InlineData("Dürer, Albrecht, 1471-1528", "Dürer, Albrecht", "1471-1528", 1471, 1528)]
    [InlineData("Smith, John, 1900-", "Smith, John", "1900-", 1900, null)]
    [InlineData("Manson, John, -1812", "Manson, John", "-1812", null, 1812)]
    [InlineData("Grierson, Herbert John Clifford, Sir, 1866-1960", "Grierson, Herbert John Clifford, Sir", "1866-1960", 1866, 1960)]
    [InlineData("Lely, Peter, Sir, 1618-1680.", "Lely, Peter, Sir", "1618-1680.", 1618, 1680)]
    [InlineData("Unknown, Artist, approximately 1500-1560", "Unknown, Artist", "approximately 1500-1560", 1500, 1560)]
    [InlineData("Tate Gallery", "Tate Gallery", null, null, null)]
    [InlineData("Paixão, Geraldo Ferreira da", "Paixão, Geraldo Ferreira da", null, null, null)]
    public void Personal_headings_split_into_name_and_dates(string label, string name, string? dates, int? begin, int? end)
    {
        var (n, d, l) = LocNamesLoader.SplitHeading(label);
        Assert.Equal(name, n);
        Assert.Equal(dates, d);
        Assert.Equal(begin, l?.BeginEarliest?.Year);
        Assert.Equal(end, l?.EndLatest?.Year);
    }

    [Fact]
    public void Two_sources_one_body_each_join_in_a_context_that_reads_bodies_among_other_things()
    {
        // finding 78 (2026-10-23): "Galleria Spada (Rome, Italy)" in keywords, ULAN's and LoC's one record each, both bodies by their own
        // vocabularies; finding 40 asked for a body context, and keywords reads concepts first
        var rule = new ContextRule([EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place]);
        var reading = StringReading.Read(new SourceString(1, "ds", "keywords", "Galleria Spada (Rome, Italy)", StringKey.Normalise("Galleria Spada (Rome, Italy)"), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), rule, null);
        var ulan = new Candidate("u1", "ulan", "Galleria Spada", EntityClass.Group, null, [], "local", 1.0);
        var loc = new Candidate("l1", "loc", "Galleria Spada", EntityClass.Group, null, [], "local", 1.0);
        var scored = Reconciler.Score(reading, [ulan, loc], 120);
        Assert.Equal("u1", scored[1].JoinedTo); Assert.Contains("one record of the body", scored[1].Reason);
        // not when a record's class is unknown or another class is exact beside them: a concept of the name is the desk's
        Assert.Null(Reconciler.Score(reading, [ulan, loc with { Class = null }], 120)[1].JoinedTo);
        Assert.Null(Reconciler.Score(reading, [ulan, loc, new Candidate("a1", "aat", "Galleria Spada", EntityClass.Type, null, [], "local", 1.0)], 120)[1].JoinedTo);
    }

    [Fact]
    public void A_heading_the_home_vocabulary_holds_whole_beats_its_bare_form()
    {
        // finding 81 (2026-10-23): "Surrealism (Literature)" in keywords:head, LCSH holding both "Surrealism (Literature)" and "Surrealism";
        // the whole heading's record is the one, the bare heading is set aside, and AAT's exact term is carried to the whole heading
        var rule = ProjectManifest.PmcDefault.ToOptions().Contexts["keywords:head"];
        var reading = StringReading.Read(new SourceString(1, "ds", "keywords:head", "Surrealism (Literature)", StringKey.Normalise("Surrealism (Literature)"), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), rule, null);
        Assert.Equal("Surrealism (Literature)", reading.LabelOverride); Assert.Equal("lcsh", reading.Home);
        var bare = new Candidate("http://id.loc.gov/authorities/subjects/sh85130846", "lcsh", "Surrealism", EntityClass.Type, null, [], "local", 1.0);
        var whole = new Candidate("http://id.loc.gov/authorities/subjects/sh85130847", "lcsh", "Surrealism (Literature)", EntityClass.Type, null, [], "local", 0.85);
        var aat = new Candidate("http://vocab.getty.edu/aat/300021512", "aat", "Surrealist", EntityClass.Type, null, [], "local", 1.0);
        var scored = Reconciler.Score(reading, [bare, whole, aat], 120);
        Assert.True(scored[0].SetAside); Assert.Contains("holds the whole heading", scored[0].Reason);
        Assert.False(scored[1].SetAside); Assert.Equal(1.0, scored[1].Candidate.NameScore); Assert.Contains("the whole heading", scored[1].Reason);
        Assert.Equal(whole.Uri, scored[2].JoinedTo);
        var groups = Reconciler.Groups(scored);
        Assert.Equal(whole.Uri, groups[0].Best.Candidate.Uri); Assert.Equal(["aat", "lcsh"], groups[0].Sources.OrderBy(x => x, StringComparer.Ordinal));
        // with no whole-heading record there is nothing to set aside: two LCSH exact terms stay the desk's
        Assert.All(Reconciler.Score(reading, [bare, bare with { Uri = "sh2", Label = "Surrealism (Art)" }, aat], 120), m => Assert.False(m.SetAside));
    }

    [Fact]
    public void Working_dates_rule_namesakes_out_and_agree_when_the_same()
    {
        // finding 26 (2026-10-23): "Morgan, John, 1823-1886" is not LoC's "Morgan, John, active 1635"
        static Lifespan Life(int b, int e) => new(new DateTimeOffset(b, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(b, 12, 31, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(e, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(e, 12, 31, 0, 0, 0, TimeSpan.Zero), $"{b}-{e}");
        static Lifespan Active(int b, int e) => new(null, new DateTimeOffset(b, 12, 31, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(e, 1, 1, 0, 0, 0, TimeSpan.Zero), null, $"active {b}-{e}");
        Assert.True(Active(1635, 1635).IsWorking); Assert.False(Active(1635, 1635).IsDated); Assert.False(Life(1823, 1886).IsWorking);
        Assert.Equal(DateAgreement.Conflict, Life(1823, 1886).Compare(Active(1635, 1635), 120));
        Assert.Equal(DateAgreement.Conflict, Active(1635, 1635).Compare(Life(1823, 1886), 120));
        // "Royce, John, active 1773-1789" and the string "Royce, John, fl. 1775-1790" are the same working life
        Assert.Equal(DateAgreement.Agree, Active(1775, 1790).Compare(Active(1773, 1789), 120));
        // "Bolton, James, fl. 1775-1795" and LoC's "Bolton, James, active 1840-1876": a working life of 101 years is two people
        Assert.Equal(DateAgreement.Conflict, Active(1775, 1795).Compare(Active(1840, 1876), 120));
        // a lone record dated without conflict joins the record another source dates as the string does (finding 79): ULAN's "Bolton,
        // James" 1699-1799 beside LoC's "Bolton, James, active 1775-1795" for "Bolton, James, fl. 1775-1795"
        static StringReading Reading(string text, Lifespan l) => StringReading.Read(new SourceString(1, "ds", "persauthorfull", text, StringKey.Normalise(text), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), new ContextRule([EntityClass.Person]), null) with { Lifespan = l };
        var boltonReading = Reading("Bolton, James", Active(1775, 1795));
        var boltonLoc = new Candidate("l1", "loc", "Bolton, James, active 1775-1795", EntityClass.Person, Active(1775, 1795), [], "local", 1.0);
        var boltonUlan = new Candidate("u1", "ulan", "Bolton, James", EntityClass.Person, new Lifespan(new DateTimeOffset(1699, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1699, 12, 31, 0, 0, 0, TimeSpan.Zero), null, new DateTimeOffset(1799, 12, 31, 0, 0, 0, TimeSpan.Zero), "1699~-1799"), [], "local", 1.0);
        var boltonScored = Reconciler.Score(boltonReading, [boltonLoc, boltonUlan], 120);
        Assert.True(boltonScored[0].DatesAgree); Assert.Equal("l1", boltonScored[1].JoinedTo);
        // overlapping working dates that are not the same dates say nothing either way
        Assert.Equal(DateAgreement.Incomparable, Active(1775, 1795).Compare(Active(1790, 1830), 120));
        // a working span inside a lifetime says nothing either way; "Goldsmith, Oliver, 1730?" as alive in 1730 does not contradict 1728-1774
        Assert.Equal(DateAgreement.Incomparable, Active(1775, 1795).Compare(Life(1750, 1810), 120));
        Assert.Equal(DateAgreement.Incomparable, Active(1730, 1730).Compare(Life(1728, 1774), 120));
        // and one wholly after the person died, or before the person was born, is a conflict
        Assert.Equal(DateAgreement.Conflict, Active(1820, 1830).Compare(Life(1750, 1810), 120));
        Assert.Equal(DateAgreement.Conflict, Active(1700, 1710).Compare(Life(1750, 1810), 120));
    }

    [Fact]
    public void The_reading_takes_working_dates_from_the_parser()
    {
        // finding 26 (2026-10-23): "fl.", "active", "op" and a lone year were read by the parser and dropped by the reading
        var rule = new ContextRule([EntityClass.Person], "default");
        var parser = new AgentStringParser(AgentProfileCatalog.BuiltIn.Get("default"));
        static SourceString S(string raw) => new(1, "ds", "persauthorfull", raw, StringKey.Normalise(raw), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1);
        var bolton = StringReading.Read(S("Bolton, James, fl. 1775-1795"), rule, parser);
        Assert.Equal("Bolton, James", bolton.Text);
        Assert.True(bolton.Lifespan!.IsWorking); Assert.Equal(1775, bolton.Lifespan.BeginLatest!.Value.Year); Assert.Equal(1795, bolton.Lifespan.EndEarliest!.Value.Year);
        var summers = StringReading.Read(S("Summers, S, op 1739"), rule, parser);
        Assert.Equal("Summers, S", summers.Text);
        Assert.True(summers.Lifespan!.IsWorking); Assert.Equal(1739, summers.Lifespan.BeginLatest!.Value.Year); Assert.Equal(1739, summers.Lifespan.EndEarliest!.Value.Year);
        var goldsmith = StringReading.Read(S("Goldsmith, Oliver, 1730?"), rule, parser);
        Assert.Equal("Goldsmith, Oliver", goldsmith.Text);
        // a lone year is the birth year, widened when uncertain (finding 82): "1730?" is born 1726 to 1734, which meets LoC's 1728-1774
        Assert.False(goldsmith.Lifespan!.IsWorking); Assert.True(goldsmith.Lifespan.IsDated);
        Assert.Equal(1726, goldsmith.Lifespan.BeginEarliest!.Value.Year); Assert.Equal(1734, goldsmith.Lifespan.BeginLatest!.Value.Year); Assert.Null(goldsmith.Lifespan.EndLatest);
        Assert.Equal(DateAgreement.Agree, goldsmith.Lifespan.Compare(GettyVocabLoader.LifespanFromYears("1728", "1774")!, 120));
        var charlton = StringReading.Read(S("Charlton, Alan, 1948"), rule, parser);
        Assert.Equal(1948, charlton.Lifespan!.BeginEarliest!.Value.Year); Assert.Equal(1948, charlton.Lifespan.BeginLatest!.Value.Year);
        Assert.Equal(DateAgreement.Agree, charlton.Lifespan.Compare(GettyVocabLoader.LifespanFromYears("1948", null)!, 120));
        Assert.Equal("Royce, John", StringReading.Read(S("Royce, John, active 1773-1789"), rule, parser).Text);
        Assert.Equal("Hall", StringReading.Read(S("Hall, ?"), rule, null).Text); // finding 76: the cataloguer's "?" and its comma go together
        Assert.True(StringReading.Read(S("Royce, John, active 1773-1789"), rule, parser).Lifespan!.IsWorking);
        // a lifespan is still a lifespan
        var morgan = StringReading.Read(S("Morgan, John, 1823-1886"), rule, parser);
        Assert.False(morgan.Lifespan!.IsWorking); Assert.True(morgan.Lifespan.IsDated); Assert.Equal(1823, morgan.Lifespan.BeginEarliest!.Value.Year);
        // and the two conflict in the scorer: "Morgan, John, 1823-1886" against LoC's "Morgan, John, active 1635"
        var active1635 = new Candidate("loc1", "loc", "Morgan, John", EntityClass.Person, LocNamesLoader.SplitHeading("Morgan, John, active 1635").Lifespan, [], "local", 1.0);
        var scored = Reconciler.Score(morgan, [active1635], 120);
        Assert.True(scored[0].Veto); Assert.Contains("dates conflict", scored[0].Reason);
        // "Bolton, James, fl. 1775-1795" against LoC's "Bolton, James, active 1840-1876": vetoed; against "Bolton, James, active 1770-1790": dates agree
        var bolton1840 = new Candidate("loc2", "loc", "Bolton, James", EntityClass.Person, LocNamesLoader.SplitHeading("Bolton, James, active 1840-1876").Lifespan, [], "local", 1.0);
        var bolton1770 = new Candidate("loc3", "loc", "Bolton, James", EntityClass.Person, LocNamesLoader.SplitHeading("Bolton, James, active 1770-1790").Lifespan, [], "local", 1.0);
        var boltons = Reconciler.Score(bolton, [bolton1840, bolton1770], 120);
        Assert.True(boltons[0].Veto); Assert.False(boltons[1].Veto); Assert.True(boltons[1].DatesAgree);
    }

    [Fact]
    public void Active_dates_are_working_dates_and_rwo_dates_win()
    {
        // finding 26 (2026-10-23): "active 1640-1660" is born no later than 1640 and died no earlier than 1660, not a lifespan and not nothing
        var (n, d, l) = LocNamesLoader.SplitHeading("Smith, John, active 1640-1660");
        Assert.Equal("Smith, John", n);
        Assert.Equal("active 1640-1660", d);
        Assert.True(l!.IsWorking); Assert.False(l.IsDated);
        Assert.Null(l.BeginEarliest); Assert.Equal(1640, l.BeginLatest!.Value.Year); Assert.Equal(1660, l.EndEarliest!.Value.Year); Assert.Null(l.EndLatest);
        var oneYear = LocNamesLoader.SplitHeading("Morgan, John, active 1635").Lifespan!;
        Assert.True(oneYear.IsWorking); Assert.Equal(1635, oneYear.BeginLatest!.Value.Year); Assert.Equal(1635, oneYear.EndEarliest!.Value.Year);
        Assert.Equal(1640, LocNamesLoader.SplitHeading("Smith, John, fl. 1640-1660").Lifespan!.BeginLatest!.Value.Year);
        Assert.Equal(1640, LocNamesLoader.SplitHeading("Smith, John, flourished 1640-1660").Lifespan!.BeginLatest!.Value.Year);
        var rwo = LocNamesLoader.LifespanFrom("1471-05-21", "approximately 1528")!;
        Assert.Equal(1471, rwo.BeginEarliest!.Value.Year);
        Assert.Equal(1528, rwo.EndLatest!.Value.Year);
        var born185x = LocNamesLoader.LifespanFrom("185X", null)!;
        Assert.Equal(1850, born185x.BeginEarliest!.Value.Year);
        Assert.Equal(1859, born185x.BeginLatest!.Value.Year);
        var bce = LocNamesLoader.LifespanFrom("-0469", "-0399")!;
        Assert.True(bce.IsEmpty);
        Assert.Equal("-0469--0399", bce.Text);
        Assert.True(LocNamesLoader.UsableLink("http://viaf.org/viaf/12345"));
        Assert.True(LocNamesLoader.UsableLink("http://www.wikidata.org/entity/Q5580"));
        Assert.False(LocNamesLoader.UsableLink("http://viaf.org/viaf/sourceID/LC%7Cn79118011#skos:Concept"));
    }
}

public class GroupingTests
{
    private static StringReading Reading(string text, params EntityClass[] classes) =>
        new(new SourceString(1, "ds", "ctx", text, StringKey.Normalise(text), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), text, NameMatcher.Keys(text), classes, null, [], [], null);

    [Fact]
    public void Candidates_join_through_same_as_and_vetoes_drop_out()
    {
        var reading = Reading("Dürer, Albrecht", EntityClass.Person);
        var ulan = new Candidate("http://vocab.getty.edu/ulan/1", "ulan", "Dürer, Albrecht", EntityClass.Person, null, ["http://id.loc.gov/authorities/names/n1"], "local", 1.0);
        var loc = new Candidate("http://id.loc.gov/authorities/names/n1", "loc", "Dürer, Albrecht", EntityClass.Person, null, [], "local", 1.0);
        var otherGroup = new Candidate("http://vocab.getty.edu/ulan/2", "ulan", "Dürer, Albrecht", EntityClass.Group, null, [], "local", 1.0);
        var weak = new Candidate("http://viaf.org/viaf/9", "viaf", "Durer, Albert", EntityClass.Person, null, [], "remote", 0.9);
        var groups = Reconciler.Groups(Reconciler.Score(reading, [ulan, loc, otherGroup, weak], 120));
        Assert.Equal(3, groups.Count);
        Assert.Equal(["ulan", "loc"], groups[0].Sources);
        Assert.Equal(1.0, groups[0].Score);
        Assert.Contains("http://id.loc.gov/authorities/names/n1", groups[0].Uris);
        Assert.Equal(["viaf"], groups[1].Sources);
        Assert.True(groups[2].Vetoed); // the Group-typed candidate: its group is vetoed and ranks last

        // a vetoed member that the authorities link to a live one takes the live one down with it: the undated LoC record is the
        // same person as the ULAN record whose dates conflict
        var dated = reading with { Lifespan = new Lifespan(new DateTimeOffset(1800, 1, 1, 0, 0, 0, TimeSpan.Zero), null, null, null, "1800-") };
        var ulanDated = ulan with { Lifespan = GettyVocabLoader.LifespanFromYears("1471", "1528") };
        var linked = Reconciler.Groups(Reconciler.Score(dated, [ulanDated, loc], 120));
        Assert.True(Assert.Single(linked).Vetoed);
        // the store's own entity does not count as a source
        var storeEntity = new Candidate("https://data.example.org/x/person/abc", "store", "Dürer, Albrecht", EntityClass.Person, null, ["http://vocab.getty.edu/ulan/1"], "store", 1.0, "https://data.example.org/x/person/abc");
        Assert.Equal(["ulan", "loc"], Reconciler.Groups(Reconciler.Score(reading, [storeEntity, ulan, loc], 120))[0].Sources);
    }

    [Fact]
    public void Dates_lift_or_veto_and_nationality_lifts()
    {
        var born1471 = new Lifespan(new DateTimeOffset(1471, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1471, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1471-");
        var reading = Reading("Dürer, Albrecht", EntityClass.Person) with { Lifespan = born1471, Nationalities = ["http://vocab.getty.edu/aat/300111192"] };
        var agrees = new Candidate("u1", "ulan", "Dürer, Albrecht", EntityClass.Person, GettyVocabLoader.LifespanFromYears("1471", "1528"), [], "local", 0.9, Nationalities: ["http://vocab.getty.edu/aat/300111192"]);
        var conflicts = new Candidate("u2", "ulan", "Dürer, Albrecht", EntityClass.Person, GettyVocabLoader.LifespanFromYears("1700", "1760"), [], "local", 1.0);
        var silent = new Candidate("u3", "ulan", "Dürer, Albrecht", EntityClass.Person, null, [], "local", 0.9);
        var scored = Reconciler.Score(reading, [agrees, conflicts, silent], 120);
        Assert.Equal(0.98, scored[0].Score); // 0.9 + dates + nationality
        Assert.True(scored[0].DatesAgree);
        Assert.True(scored[1].Veto);
        Assert.Equal(0.9, scored[2].Score);
        Assert.False(scored[2].DatesAgree);
        // the owner's policy (2026-10-21): a source whose dated record agrees with the string's dates has its undated namesakes
        // vetoed (LoC's headings are unique: the undated "Doyle, Richard" beside "Doyle, Richard, 1824-1883" is another man);
        // another source's undated record, with no dated record of its own to agree, stays a rival; the store's entities are untouched
        Assert.True(scored[2].Veto); Assert.Contains("this undated one is a namesake", scored[2].Reason);
        // an open-ended string against a record whose end is only a window of possibility is not a lifetime too long (finding 52)
        var gilbert = reading with { Text = "Gilbert", Lifespan = new Lifespan(new DateTimeOffset(1943, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1943, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1943-") };
        var proesch = new Candidate("u7", "ulan", "Proesch, Gilbert", EntityClass.Person, new Lifespan(new DateTimeOffset(1943, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1943, 12, 31, 0, 0, 0, TimeSpan.Zero), null, new DateTimeOffset(2090, 12, 31, 0, 0, 0, TimeSpan.Zero), "1943-~2090"), [], "local", 1.0);
        var gilbertScored = Reconciler.Score(gilbert, [proesch], 120)[0];
        Assert.False(gilbertScored.Veto); Assert.True(gilbertScored.DatesAgree);
        Assert.Equal(DateAgreement.Conflict, gilbert.Lifespan!.Compare(new Lifespan(null, null, new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1900, 12, 31, 0, 0, 0, TimeSpan.Zero)), 120)); // died before born: still a conflict
        // a source's agreeing record makes its other records of the name namesakes, dated or not (finding 54): LoC's "-1950" beside its "1924-2014"
        var clarke = reading with { Text = "Clarke, Geoffrey", Lifespan = new Lifespan(new DateTimeOffset(1924, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1924, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1924-") };
        var clarkeLoc = new Candidate("l20", "loc", "Clarke, Geoffrey, 1924-2014", EntityClass.Person, GettyVocabLoader.LifespanFromYears("1924", "2014"), [], "local", 1.0);
        var clarkeOther = new Candidate("l21", "loc", "Clarke, Geoffrey, -1950", EntityClass.Person, new Lifespan(null, null, new DateTimeOffset(1950, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1950, 12, 31, 0, 0, 0, TimeSpan.Zero), "-1950"), [], "local", 1.0);
        var clarkeScored = Reconciler.Score(clarke, [clarkeLoc, clarkeOther], 120);
        Assert.True(clarkeScored[0].DatesAgree); Assert.True(clarkeScored[1].Veto); Assert.Contains("this other one is a namesake", clarkeScored[1].Reason);
        // and a record dated only by a window of possibility is undated for finding 14 (finding 55): ULAN's "Chandra, Mohini" 1955~-~2035 joins LoC's dated record
        var chandra = reading with { Text = "Chandra, Mohini", Lifespan = new Lifespan(new DateTimeOffset(1964, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1964, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1964-") };
        var chandraLoc = new Candidate("l22", "loc", "Chandra, Mohini, 1964-", EntityClass.Person, new Lifespan(new DateTimeOffset(1964, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1964, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1964-"), [], "local", 1.0);
        var chandraUlan = new Candidate("u8", "ulan", "Chandra, Mohini", EntityClass.Person, new Lifespan(new DateTimeOffset(1955, 1, 1, 0, 0, 0, TimeSpan.Zero), null, null, new DateTimeOffset(2035, 12, 31, 0, 0, 0, TimeSpan.Zero), "1955~-~2035"), [], "local", 1.0);
        var chandraScored = Reconciler.Score(chandra, [chandraLoc, chandraUlan], 120);
        Assert.Equal("l22", chandraScored[1].JoinedTo);
        // a heading read as a person with a lifespan vetoes a body of the name whose dates do not agree (finding 64): ULAN's firm "Thomas, Thomas"
        var thomasReading = reading with { Text = "Thomas, Thomas", Lifespan = GettyVocabLoader.LifespanFromYears("1817", "1888") };
        var thomasFirm = Reconciler.Score(thomasReading with { Classes = [EntityClass.Person, EntityClass.Type, EntityClass.Group, EntityClass.Place] }, [new Candidate("u9", "ulan", "Thomas, Thomas", EntityClass.Group, null, [], "local", 1.0)], 120)[0];
        Assert.True(thomasFirm.Veto); Assert.Contains("names a person, not a body", thomasFirm.Reason);
        // two sources' one record each of a dated name, neither at odds with the dates and neither tight, join (finding 72)
        var carwitham = reading with { Text = "Carwitham, John", Lifespan = new Lifespan(new DateTimeOffset(1695, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1705, 12, 31, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1755, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1765, 12, 31, 0, 0, 0, TimeSpan.Zero), "c 1700- c1760") };
        var carwithamUlan = new Candidate("u10", "ulan", "Carwitham, John", EntityClass.Person, new Lifespan(new DateTimeOffset(1683, 1, 1, 0, 0, 0, TimeSpan.Zero), null, null, new DateTimeOffset(1783, 12, 31, 0, 0, 0, TimeSpan.Zero), "1683~-~1783"), [], "local", 1.0);
        var carwithamLoc = new Candidate("l23", "loc", "Carwitham, J. (John)", EntityClass.Person, null, [], "local", 1.0);
        var carwithamScored = Reconciler.Score(carwitham, [carwithamUlan, carwithamLoc], 120);
        Assert.Equal("u10", carwithamScored[1].JoinedTo); Assert.Contains("neither at odds with the dates", carwithamScored[1].Reason);
        Assert.All(Reconciler.Score(carwitham, [carwithamUlan, carwithamLoc, carwithamLoc with { Uri = "l24" }], 120), m => Assert.Null(m.JoinedTo)); // two LoC records: the desk
        var locUndated = new Candidate("l9", "loc", "Dürer, Albrecht", EntityClass.Person, null, [], "local", 1.0);
        Assert.False(Reconciler.Score(reading, [agrees, locUndated], 120)[1].Veto);
        // a record exact only through a variant ("Morgan, John Lester" with the variant "Morgan, John") is not the source's record of the
        // name: not joined as the one LoC record ULAN dates (finding 74), nor as finding 72's one record
        // the fuller form expanded: "Carwitham, J. (John)" is "Carwitham, John" (finding 78); "Robertson, G. H. (George Harcourt)" still "Robertson, G H"
        Assert.Equal(0.97, NameMatcher.Score("Carwitham, John", ["Carwitham, J. (John)"]));
        Assert.Equal(0.97, NameMatcher.Score("Robertson, G H", ["Robertson, G. H. (George Harcourt)"]));
        Assert.Equal(0.97, NameMatcher.Score("Robertson, George Harcourt", ["Robertson, G. H. (George Harcourt)"]));
        Assert.True(NameMatcher.Abbreviates("Horlor, George W", ["Horlor, George William"]));
        Assert.True(NameMatcher.Abbreviates("Carwitham, John", ["Carwitham, J. (John)"]));
        Assert.False(NameMatcher.Abbreviates("Morgan, John", ["Morgan, John Lester"]));
        Assert.False(NameMatcher.Abbreviates("Kirby, John", ["Kirby, John C."]));
        var byVariant = locUndated with { Uri = "l9v", Label = "Dürer, Albrecht Lester", ByVariant = true };
        Assert.Null(Reconciler.Score(reading, [agrees, byVariant], 120)[1].JoinedTo);
        Assert.Null(Reconciler.Score(carwitham, [carwithamUlan, carwithamLoc with { ByVariant = true }], 120)[1].JoinedTo);
        // and when it is its source's only exact record of the name, it is the person the other source dates: the two vote (the
        // owner's policy, 2026-10-21, finding 14); beside a second LoC record of the name it is not, and nor is a record of another class
        var lone = Reconciler.Score(reading, [agrees, locUndated], 120);
        Assert.Equal("u1", lone[1].JoinedTo); Assert.Contains("loc's one record of the name, which ulan dates", lone[1].Reason);
        Assert.Equal(["loc", "ulan"], Reconciler.Groups(lone)[0].Sources.OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(Reconciler.Score(reading, [agrees, locUndated, locUndated with { Uri = "l10" }], 120).Skip(1), m => Assert.Null(m.JoinedTo));
        Assert.Null(Reconciler.Score(reading with { Classes = [EntityClass.Person, EntityClass.Group] }, [agrees, locUndated with { Class = EntityClass.Group }], 120)[1].JoinedTo);
        // two sources that each date one record of the name as the string does date the same person, linked or not (finding 16)
        var locDated = new Candidate("l11", "loc", "Dürer, Albrecht, 1471-1528", EntityClass.Person, GettyVocabLoader.LifespanFromYears("1471", "1528"), [], "local", 1.0);
        var both = Reconciler.Score(reading, [agrees, locDated], 120);
        Assert.Equal("u1", both[1].JoinedTo); Assert.Contains("dated as ulan's record is", both[1].Reason);
        Assert.Equal(["loc", "ulan"], Reconciler.Groups(both)[0].Sources.OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(Reconciler.Score(reading, [agrees, locDated, locDated with { Uri = "l12" }], 120).Skip(1), m => Assert.Null(m.JoinedTo)); // two agreeing LoC records: the desk
        var ownUndated = new Candidate("e9", "store", "Dürer, Albrecht", EntityClass.Person, null, [], "store", 1.0, "e9");
        Assert.False(Reconciler.Score(reading, [agrees, ownUndated], 120)[1].Veto);
        // dates on different sides are not comparable: no lift, no veto, and no single-source acceptance
        var diedOnly = new Candidate("u4", "loc", "Dürer, Albrecht", EntityClass.Person, new Lifespan(null, null, new DateTimeOffset(1520, 1, 1, 0, 0, 0, TimeSpan.Zero), null, "-1520"), [], "local", 1.0);
        var incomparable = Reconciler.Score(reading, [diedOnly], 120)[0];
        Assert.False(incomparable.Veto);
        Assert.False(incomparable.DatesAgree);
        Assert.Equal(1.0, incomparable.Score);
        Assert.Contains("not comparable", incomparable.Reason);
        var diedBefore = new Candidate("u5", "loc", "Dürer, Albrecht", EntityClass.Person, new Lifespan(null, null, new DateTimeOffset(1400, 1, 1, 0, 0, 0, TimeSpan.Zero), null, "-1400"), [], "local", 1.0);
        Assert.True(Reconciler.Score(reading, [diedBefore], 120)[0].Veto); // died before the string's birth
    }

    [Theory]
    [InlineData("Hammersmith, London", "Hammersmith", "London")]
    [InlineData("Piltown, County Kilkenny", "Piltown", "County Kilkenny")]
    [InlineData("Fountains Hall (Yorkshire)", "Fountains Hall", "Yorkshire")]
    [InlineData("Kedleston Hall (Derbyshire), England", "Kedleston Hall", "England, Derbyshire")]
    [InlineData("Moggerhanger", "Moggerhanger", null)]
    [InlineData("Mainz/Rhein", "Mainz/Rhein", null)]
    public void A_qualified_place_splits_into_name_and_qualifier(string raw, string name, string? qualifier)
    {
        var (n, q) = Qualified.Split(raw);
        Assert.Equal(name, n); Assert.Equal(qualifier, q);
    }

    [Fact]
    public void A_qualifier_places_a_candidate_by_its_parent_string_and_vetoes_the_namesakes_it_does_not_place()
    {
        Assert.True(Qualified.Agrees("Bradford", "Heaton, Bradford, West Yorkshire, England, United Kingdom, Europe, World"));
        Assert.True(Qualified.Agrees("Isle of Wight", "Shorwell, Isle of Wight, England, United Kingdom, Europe, World")); // "of" is noise, "wight" places it
        Assert.True(Qualified.Agrees("S. Australia", "Kent Town, South Australia, Australia, Oceania, World"));
        Assert.False(Qualified.Agrees("Bradford", "Heaton, Newcastle upon Tyne, England, United Kingdom, Europe, World"));
        // the cataloguers' abbreviations are read as the names they stand for, and a name of several words is one word
        Assert.True(Qualified.Agrees("N.J.", "Princeton, Mercer, New Jersey, United States, North and Central America, World"));
        Assert.False(Qualified.Agrees("N.J.", "Princeton, Gibson, Indiana, United States, North and Central America, World"));
        Assert.False(Qualified.Agrees("N.Y.", "Secaucus, Hudson, New Jersey, United States, North and Central America, World"));
        Assert.False(Qualified.Agrees("Jersey", "Secaucus, Hudson, New Jersey, United States, North and Central America, World")); // the Channel Island is not the state
        // finding 117: the postal codes, where a qualifier stands and capitalised, against LoC's forms and TGN's names
        Assert.True(Qualified.Agrees("CT", "Conn."));
        Assert.True(Qualified.Agrees("CT", "Hamden, New Haven, Connecticut, United States, North and Central America, World"));
        Assert.True(Qualified.Agrees("Hamden, CT", "Hamden (Conn.)"));
        Assert.True(Qualified.Agrees("MA", "Cambridge, Middlesex, Massachusetts, United States, North and Central America, World"));
        Assert.True(Qualified.Agrees("Ca", "Stanford, Santa Clara, California, United States, North and Central America, World"));
        Assert.True(Qualified.Agrees("DC", "Washington, District of Columbia, United States, North and Central America, World"));
        Assert.True(Qualified.Agrees("Vic", "Melbourne, Victoria, Australia, Oceania, World"));
        Assert.False(Qualified.Agrees("CT", "Hamden, Delaware, Ohio, United States, North and Central America, World"));
        Assert.Null(Qualified.Agrees("ca", "California, United States")); // not capitalised, not a code: and two letters alone are no word
        Assert.False(Qualified.Agrees("Co Dublin", "Blackrock, Cork, Ireland, Europe, World")); // "Co" before a word is the county, not Colorado
        Assert.Equal("Hamden, connecticut", Qualified.ExpandPostal("Hamden, CT"));
        Assert.Equal("La Paz", Qualified.ExpandPostal("La Paz"));
        Assert.Equal("Perth, western australia", Qualified.ExpandPostal("Perth, WA, Australia").Replace(", Australia", ""));
        Assert.True(Qualified.Agrees("N.W.T.", "Tulita, Northwest Territories, Canada, North and Central America, World"));
        Assert.Equal(["kent", "southaustralia"], Qualified.Tokens("Kent Town (S. Aust.)").Order()); // "town" is noise
        Assert.True(Qualified.Agrees("S. Australia", "Kent Town, South Australia, Australia, Oceania, World")); // the cataloguers' half-abbreviation
        Assert.Null(Qualified.Agrees("W.", "Princeton, New Jersey, United States, North and Central America, World")); // an initial places nothing
        // LoC's type after " : " is not a place: "Hammersmith (London, England : Parish)" is placed by London and England
        Assert.Equal("London, England", Qualified.PlacementOf(null, ["Hammersmith (London, England : Parish)"]));
        Assert.True(Qualified.Contains("Hammersmith and Fulham, London, Greater London, England, United Kingdom, Europe, World", Qualified.Tokens(Qualified.PlacementOf(null, ["Hammersmith (London, England : Parish)"]))));
        Assert.Equal(("Cornwall", "England"), Qualified.SplitParenthetical("Cornwall (England : County)"));
        Assert.Equal(("National Gallery of Canada", "Ottawa, Canada"), Qualified.SplitParenthetical("National Gallery of Canada (Ottawa, Canada)"));
        Assert.Equal(("Art, Modern", (string?)null), Qualified.SplitParenthetical("Art, Modern")); // commas are left alone
        Assert.Null(Qualified.Agrees("Bradford", null));
        // one side's words all among the other's; a word on each side the other lacks is another place (finding 22)
        Assert.True(Qualified.Agrees("Bradford, Yorkshire", "Heaton, Bradford, West Yorkshire, England, United Kingdom, Europe, World")); // "west yorkshire" is one word, "yorkshire" another; Bradford places it
        Assert.True(Qualified.Agrees("Bradford, Yorkshire", "Bradford")); // the project's coarser entity
        Assert.False(Qualified.Agrees("Lambeth, England", "Prestwich, England; Church"));
        Assert.False(Qualified.Agrees("Lambeth, England", "Tewkesbury, England"));
        Assert.False(Qualified.Agrees("Turkey and Greece", "Ilía, Region of Western Greece, Greece, Europe, World"));
        Assert.True(Qualified.Agrees("Turkey and Greece", "Turkey and Greece"));
        Assert.True(Qualified.Agrees("London, England", "Hammersmith and Fulham, London, Greater London, England, United Kingdom, Europe, World"));
        Assert.True(Qualified.Agrees("Buckinghamshire?", "Cuddington, Buckinghamshire, England, United Kingdom, Europe, World")); // the cataloguer's doubt is no word (finding 59)
        Assert.True(Qualified.Agrees("Yorkshire", "Heaton, Bradford, West Yorkshire, England, United Kingdom, Europe, World")); // a compound region holds its base (finding 67)
        Assert.False(Qualified.Agrees("York", "Albany, New York, United States, North and Central America, World")); // but York is not New York
        // a qualifier's TGN ancestors widen agreement and never narrow it (finding 56 corrected): "Wales" agrees with "Raglan, Wales" as written
        var raglan = Reading("Raglan Castle", EntityClass.Place) with { Qualifier = "Wales", QualifierAncestors = "United Kingdom, Europe, World" };
        var raglanLcsh = new Candidate("http://id.loc.gov/authorities/subjects/sh86002072", "lcsh", "Raglan Castle (Raglan, Wales)", EntityClass.Type, null, [], "local", 0.85, Placement: "Raglan, Wales; Raglan, Monmouthshire");
        Assert.True(Reconciler.Score(raglan, [raglanLcsh], 120)[0].QualifierAgrees);
        // a qualifier TGN knows names a real place, and a record elsewhere is vetoed, placed rival or none (finding 66)
        var herefordshire = Reading("Hampton Court", EntityClass.Place) with { Qualifier = "Herefordshire", QualifierAncestors = "England, United Kingdom, Europe, World" };
        var jamaica = Reconciler.Score(herefordshire, [new Candidate("t40", "tgn", "Hampton Court", EntityClass.Place, null, [], "local", 1.0, Placement: "Saint Thomas, Surrey, Jamaica, North and Central America, World")], 120)[0];
        Assert.True(jamaica.Veto); Assert.Contains("names a known place and this is elsewhere", jamaica.Reason);
        // and a string placed in a known place is not a person (finding 69): LoC's Captain Newcastle through his variant
        var captain = Reconciler.Score(Reading("Newcastle", EntityClass.Place, EntityClass.Person) with { Qualifier = "Bridgend, Wales", QualifierAncestors = "Wales, United Kingdom, Europe, World" }, [new Candidate("l42", "loc", "Captain Newcastle, approximately 1701-1756", EntityClass.Person, null, [], "local", 1.0)], 120)[0];
        Assert.True(captain.Veto); Assert.Contains("is not a person", captain.Reason);
        // nor an idea (finding 103, run u4ykeu): AAT's Hallstatt culture is not "Hallstatt (Austria)", nor is the project's concept aligned to it;
        // LoC's placed heading is, and so may be a project concept with nothing behind it (a keywords placeholder)
        var hallstatt = Reading("Hallstatt", EntityClass.Type, EntityClass.Place) with { Qualifier = "Austria", QualifierAncestors = "Österreich, Europe, World" };
        var culture = Reconciler.Score(hallstatt, [new Candidate("http://vocab.getty.edu/aat/300019368", "aat", "Hallstatt (Bronze Age culture or period)", EntityClass.Type, null, [], "local", 1.0)], 120)[0];
        Assert.True(culture.Veto); Assert.Contains("is not an idea", culture.Reason);
        Assert.True(Reconciler.Score(hallstatt, [new Candidate("https://data.example.org/concept/c1", "store", "Hallstatt (Bronze Age culture or period)", EntityClass.Type, null, ["http://vocab.getty.edu/aat/300019368"], "store", 1.0, EntityId: "https://data.example.org/concept/c1")], 120)[0].Veto);
        Assert.False(Reconciler.Score(hallstatt, [new Candidate("l43", "loc", "Hallstatt (Austria)", EntityClass.Place, null, [], "local", 1.0, Placement: "Austria")], 120)[0].Veto);
        Assert.False(Reconciler.Score(hallstatt, [new Candidate("https://data.example.org/concept/c2", "store", "Hallstatt (Austria)", EntityClass.Type, null, [], "store", 1.0, EntityId: "https://data.example.org/concept/c2")], 120)[0].Veto);
        var bridgend = Reading("Newcastle", EntityClass.Place) with { Qualifier = "Bridgend, Wales" }; // a town's name resolves to nothing, so nothing is vetoed on its account
        Assert.False(Reconciler.Score(bridgend, [new Candidate("t41", "tgn", "Newcastle", EntityClass.Place, null, [], "local", 1.0, Placement: "Shropshire, England, United Kingdom, Europe, World")], 120)[0].Veto);
        var fountains = Reading("Fountains Hall", EntityClass.Place) with { Qualifier = "Yorkshire", QualifierAncestors = "England, United Kingdom, Europe, World" };
        Assert.True(Reconciler.Score(fountains, [new Candidate("l30", "lcsh", "Fountains Hall (England)", EntityClass.Type, null, [], "local", 0.85, Placement: "England")], 120)[0].QualifierAgrees); // and still widen
        // a qualifier the home place resolved names a place at home: a whole chain holding the qualifier's word outside the home country is a
        // namesake abroad (finding 98, 2026-10-26, run k22erz: "Marble Hill (Middlesex)" was placed in TGN's Marble Hill in Middlesex County,
        // Massachusetts, on the word alone); a chain at home agrees, and a heading's parenthetical is not a chain and agrees as before
        var marble = Reading("Marble Hill", EntityClass.Place) with { Qualifier = "Middlesex", QualifierAncestors = "England, United Kingdom, Europe, World" };
        var massachusettsRecord = new Candidate("t2491915", "tgn", "Marble Hill", EntityClass.Place, null, [], "local", 1.0, Placement: "Middlesex, Massachusetts, United States, North and Central America, World");
        var massachusetts = Reconciler.Score(marble, [massachusettsRecord], 120, homePlace: "United Kingdom")[0];
        Assert.True(massachusetts.Veto); Assert.False(massachusetts.QualifierAgrees); Assert.Contains("is a namesake abroad", massachusetts.Reason);
        var twickenham = Reconciler.Score(marble, [new Candidate("t1", "tgn", "Marble Hill", EntityClass.Place, null, [], "local", 1.0, Placement: "Twickenham, Middlesex, England, United Kingdom, Europe, World")], 120, homePlace: "United Kingdom")[0];
        Assert.False(twickenham.Veto); Assert.True(twickenham.QualifierAgrees);
        var marbleHeading = Reconciler.Score(marble, [new Candidate("l31", "loc", "Marble Hill (Middlesex)", EntityClass.Place, null, [], "local", 1.0, Placement: "Middlesex")], 120, homePlace: "United Kingdom")[0];
        Assert.False(marbleHeading.Veto); Assert.True(marbleHeading.QualifierAgrees);
        // a project without a home place cannot tell the Marble Hills apart and vetoes nothing on this ground
        Assert.False(Reconciler.Score(marble, [massachusettsRecord], 120)[0].Veto);
        // and a resolution that is not the home place's is a guess, which never vetoes a chain agreeing as written (run u4ykeu, the same day: the
        // first form of the rule read "Georgia" as the nation TGN ranks first and vetoed Decatur in the American state, and some forty with it)
        var decatur = Reading("Decatur", EntityClass.Place) with { Qualifier = "Georgia", QualifierAncestors = "Georgia, Asia, World" };
        var inGeorgia = Reconciler.Score(decatur, [new Candidate("t2", "tgn", "Decatur", EntityClass.Place, null, [], "local", 1.0, Placement: "DeKalb, Georgia, United States, North and Central America, World")], 120, homePlace: "United Kingdom")[0];
        Assert.False(inGeorgia.Veto); Assert.True(inGeorgia.QualifierAgrees);
        // a heading's type word and a record's level (the TGN level preference)
        Assert.Equal("County", Qualified.TypeOf(["Cornwall (England : County)"]));
        Assert.Equal("City", Qualified.TypeOf(["New York (N.Y.)", "New York (N.Y. : City)"]));
        Assert.Null(Qualified.TypeOf(["Hammersmith (London, England)"]));
        Assert.Equal(5, Qualified.LevelOf("nations")); Assert.Equal(4, Qualified.LevelOf("regions (administrative divisions)")); Assert.Equal(3, Qualified.LevelOf("counties"));
        Assert.Equal(3, Qualified.LevelOf("former administrative divisions")); // TGN's type for Dumfries the old county
        Assert.Equal(2, Qualified.LevelOf("inhabited places")); Assert.Equal(3, Qualified.LevelOf("County")); Assert.Equal(2, Qualified.LevelOf("City")); Assert.Equal(2, Qualified.LevelOf("county seats")); Assert.Null(Qualified.LevelOf("rivers")); Assert.Null(Qualified.LevelOf(null));
        // punctuation or spacing alone does not make two names (finding 34)
        Assert.Equal(0.97, NameMatcher.Score("Watson, J.N.P.", ["Watson, J. N. P."])); Assert.Equal(0.97, NameMatcher.Score("Christianson, C Paul", ["Christianson, C. Paul"]));
        Assert.True(NameMatcher.Score("Thos. Agnew", ["Thomas Agnew"]) < 0.97); // an abbreviation is more than punctuation
        // a body's name is exact without its legal suffix, courtesy prefix or LoC type qualifier (findings 37 and 39); abbreviations still count
        Assert.True(NameMatcher.SameBody("Rowman and Littlefield", ["Rowman and Littlefield, Inc."]));
        Assert.True(NameMatcher.SameBody("E & H Lumley", ["E. & H. Lumley (Firm)"])); Assert.True(NameMatcher.SameBody("Messrs E & H Lumley", ["E & H Lumley"]));
        Assert.True(NameMatcher.SameBody("Remondini", ["Remondini (Firm)"]));
        Assert.False(NameMatcher.SameBody("Tate Gallery", ["Tate Gallery (London, England)"])); // a place qualifier is not a type
        Assert.False(NameMatcher.SameBody("Garland", ["Garland (Destroyer)"])); Assert.False(NameMatcher.SameBody("King's College", ["King's College (University of Cambridge)"])); // nor a vessel or an institution
        Assert.True(NameMatcher.SameBody("Hutchinson", ["Hutchinson (Firm)"])); Assert.True(NameMatcher.SameBody("Fine Art Society", ["Fine Art Society (Gallery)"]));
        Assert.False(NameMatcher.SameBody("Thos. Agnew & Sons", ["Thomas Agnew & Sons"]));
        Assert.False(NameMatcher.SameBody("John Lane, The Bodley Head Limited", ["Bodley Head (Firm)"]));
        // "St." and "Saint" are one word (finding 25)
        Assert.Equal(0.97, NameMatcher.Score("St. Mary", ["Saint Mary"])); Assert.Equal(0.97, NameMatcher.Score("Mt. Pleasant", ["Mount Pleasant"]));
        Assert.Equal(0.97, NameMatcher.Score("Jope, E M", ["Jope, E. M. (Edward Martyn)"])); // a fuller form dropped, then punctuation alone (finding 57)
        Assert.Equal(0.93, NameMatcher.Score("Adams & Dart", ["Adams, Dart"])); // a firm of two names is not a person of two names (finding 73)
        Assert.Equal("Bradford, England", Qualified.PlacementOf(null, ["Heaton (Bradford, England)"])); // a LoC heading's parenthetical stands in for a parent string

        var reading = Reading("Heaton", EntityClass.Place) with { Qualifier = "Bradford" };
        var bradford = new Candidate("t1", "tgn", "Heaton", EntityClass.Place, null, [], "local", 1.0, Placement: "Heaton, Bradford, West Yorkshire, England, United Kingdom, Europe, World");
        var newcastle = new Candidate("t2", "tgn", "Heaton", EntityClass.Place, null, [], "local", 1.0, Placement: "Heaton, Newcastle upon Tyne, England, United Kingdom, Europe, World");
        var unknown = new Candidate("t3", "tgn", "Heaton", EntityClass.Place, null, [], "local", 1.0);
        var scored = Reconciler.Score(reading, [bradford, newcastle, unknown], 120);
        Assert.True(scored[0].QualifierAgrees); Assert.False(scored[0].Veto); Assert.Equal(1.0, scored[0].Score);
        Assert.False(scored[1].QualifierAgrees); Assert.True(scored[1].Veto); Assert.Contains("places another", scored[1].Reason);
        Assert.Null(scored[2].QualifierAgrees); Assert.False(scored[2].Veto);
        // with nothing placed, namesakes stay rivals
        var open = Reconciler.Score(reading with { Qualifier = "W." }, [bradford, newcastle], 120);
        Assert.All(open, m => Assert.False(m.Veto));
    }

    [Fact]
    public void Among_equals_a_record_that_bears_the_name_stands_before_one_that_lists_it_as_a_variant()
    {
        // finding 122: "Donnington" and TGN's Donington, Lincolnshire, which lists the spelling among its variants
        var reading = Reading("Donnington", EntityClass.Place);
        var variant = new Candidate("t1", "tgn", "Donington", EntityClass.Place, null, [], "local", 1.0, Placement: "Lincolnshire, England, United Kingdom, Europe, World", ByVariant: true);
        var shropshire = new Candidate("t2", "tgn", "Donnington", EntityClass.Place, null, [], "local", 1.0, Placement: "Telford and Wrekin, England, United Kingdom, Europe, World");
        var berkshire = new Candidate("t3", "tgn", "Donnington", EntityClass.Place, null, [], "local", 1.0, Placement: "West Berkshire, England, United Kingdom, Europe, World");
        var groups = Reconciler.Groups(Reconciler.Score(reading, [variant, shropshire, berkshire], 120));
        Assert.Equal(["t2", "t3", "t1"], groups.Select(g => g.Best.Candidate.Uri));
        Assert.Equal(groups[0].Score, groups[2].Score); // an order among equals: nothing is scored down
    }

    [Fact]
    public void A_chain_broader_than_the_qualifier_gives_way_to_one_that_names_it()
    {
        // finding 124: "Madison, Wisconsin" and TGN's Madison River, placed in the United States and no nearer
        var reading = Reading("Madison", EntityClass.Place) with { Qualifier = "Wisconsin", QualifierAncestors = "United States, North and Central America, World" };
        var city = new Candidate("t1", "tgn", "Madison", EntityClass.Place, null, [], "local", 1.0, Placement: "Dane, Wisconsin, United States, North and Central America, World");
        var river = new Candidate("t2", "tgn", "Madison River", EntityClass.Place, null, [], "local", 1.0, Placement: "United States, North and Central America, World", ByVariant: true);
        var scored = Reconciler.Score(reading, [city, river], 120);
        Assert.True(scored[0].QualifierAgrees); Assert.False(scored[0].Veto);
        Assert.True(scored[1].Veto); Assert.Contains("broader than the qualifier", scored[1].Reason);
        // alone, the broader record stands: TGN puts Swindon straight under England
        var swindon = Reading("Swindon", EntityClass.Place) with { Qualifier = "Wiltshire", QualifierAncestors = "England, United Kingdom, Europe, World" };
        var unitary = new Candidate("t3", "tgn", "Swindon", EntityClass.Place, null, [], "local", 1.0, Placement: "England, United Kingdom, Europe, World");
        Assert.False(Reconciler.Score(swindon, [unitary], 120)[0].Veto);
        // a heading's parenthetical that names the qualifier is not a chain to set a broader chain against: "Glasgow (Strathclyde)"
        var glasgow = Reading("Glasgow", EntityClass.Place) with { Qualifier = "Strathclyde", QualifierAncestors = "Scotland, United Kingdom, Europe, World" };
        var town = new Candidate("t4", "tgn", "Glasgow", EntityClass.Place, null, [], "local", 1.0, Placement: "Scotland, United Kingdom, Europe, World");
        var heading = new Candidate("l1", "loc", "Glasgow (Scotland)", EntityClass.Place, null, [], "local", 1.0, Placement: "Scotland; Strathclyde");
        var both = Reconciler.Score(glasgow, [town, heading], 120);
        Assert.DoesNotContain(both, m => m.Reason.Contains("broader than the qualifier"));
    }

    [Fact]
    public void A_qualifier_that_is_a_nearby_town_places_the_one_candidate_beside_it()
    {
        // finding 120: "Barnsley, Cirencester" among six Barnsleys; the scorer is told which candidate lies near the town
        var reading = Reading("Barnsley", EntityClass.Place) with { Qualifier = "Cirencester" };
        var cotswold = new Candidate("t1", "tgn", "Barnsley", EntityClass.Place, null, [], "local", 1.0, Placement: "Gloucestershire, England, United Kingdom, Europe, World");
        var yorkshire = new Candidate("t2", "tgn", "Barnsley", EntityClass.Place, null, [], "local", 1.0, Placement: "Barnsley, England, United Kingdom, Europe, World");
        var plain = Reconciler.Score(reading, [cotswold, yorkshire], 120);
        Assert.All(plain, m => Assert.NotEqual(true, m.QualifierAgrees));
        var near = Reconciler.Score(reading, [cotswold, yorkshire], 120, near: ("t1", "near Cirencester: 6.9 km from TGN's Cirencester"));
        Assert.True(near[0].QualifierAgrees); Assert.Contains("near Cirencester: 6.9 km", near[0].Reason);
        Assert.NotEqual(true, near[1].QualifierAgrees);
        Assert.True(near[1].Veto); // the namesake the qualifier does not place, as with any placed candidate
        // the records of the same place come with it: LoC's heading and the project's entity labelled from it, placed in the nearby
        // candidate's county, join its group, and the namesake's heading does not (run kg6v85 minted a second Donington without this)
        var loc = new Candidate("l1", "loc", "Barnsley (Gloucestershire, England)", EntityClass.Place, null, [], "local", 0.85, Placement: "Gloucestershire, England");
        var ours = new Candidate("e1", "store", "Barnsley (Gloucestershire, England)", EntityClass.Place, null, ["l1"], "store", 0.85, "e1", Placement: "Gloucestershire, England");
        var other = new Candidate("l2", "loc", "Barnsley (South Yorkshire, England)", EntityClass.Place, null, [], "local", 0.85, Placement: "South Yorkshire, England");
        var known = Reading("Barnsley", EntityClass.Place) with { Qualifier = "Cirencester", QualifierAncestors = "Gloucestershire, England, United Kingdom, Europe, World" };
        var all = Reconciler.Score(reading, [cotswold, yorkshire, loc, ours, other], 120, near: ("t1", "near Cirencester: 6.9 km from TGN's Cirencester"));
        Assert.False(all[2].Veto); Assert.False(all[3].Veto); Assert.True(all[4].Veto);
        Assert.True(all[2].QualifierAgrees); Assert.Contains("where the record near Cirencester", all[2].Reason);
        // the county is what carries a record along: a heading that says only "England" is not placed by it, one of several placements is
        // enough, and a village named in the heading is no bar (run b4qbn6: "Saint Ives (England : Park)", "Paxton House (Paxton,
        // Scottish Borders, Scotland)")
        var vague = new Candidate("l5", "lcsh", "Barnsley (England : Park)", EntityClass.Place, null, [], "local", 0.85, Placement: "England");
        var several = new Candidate("l6", "loc", "Barnsley (Gloucestershire, England)", EntityClass.Place, null, [], "local", 0.85, Placement: "Bibury, Gloucestershire, England; Gloucestershire");
        var more = Reconciler.Score(reading, [cotswold, vague, several], 120, near: ("t1", "near Cirencester: 6.9 km from TGN's Cirencester"));
        Assert.NotEqual(true, more[1].QualifierAgrees); Assert.True(more[2].QualifierAgrees);
        Assert.Equal(["e1", "l1", "t1"], Reconciler.Groups(all)[0].Members.Select(m => m.Candidate.Uri).OrderBy(x => x, StringComparer.Ordinal));
        _ = known;
        Assert.InRange(LinkedArtNet.Alignment.Authorities.Coordinates.Kilometres((51.5167, 6.9167), (51.45, 7.0167)), 9, 11); // Bottrop to Essen
        // a town of the name at home is the one meant: "New Haven, London" is not the New Haven in Ohio beside the London there
        AuthorityRecord Town(string uri, string parents) => new(uri, "tgn", "London", [], "Place", null, [], $$"""{"lat":1,"long":1,"parentString":"{{parents}}"}""", DateTimeOffset.UtcNow, null);
        var londons = new List<(AuthorityRecord Record, (double Lat, double Long)? At)> { (Town("u1", "Madison, Ohio, United States, North and Central America, World"), (39.9, -83.4)), (Town("u2", "Greater London, England, United Kingdom, Europe, World"), (51.5, -0.1)) };
        Assert.Equal(["u2"], Reconciler.AtHome(londons, "United Kingdom").Select(t => t.Record.Uri));
        Assert.Equal(2, Reconciler.AtHome(londons, null).Count);
        Assert.Equal(2, Reconciler.AtHome(londons, "Ireland").Count); // none at home: all of them, as for "Oysterhaven, Kinsale"
    }

    [Fact]
    public void Two_records_of_one_source_placed_through_one_holder_are_two_things_and_one_stays()
    {
        // finding 121: LoC's city and its town of one name, both placed through TGN's one Poughkeepsie, and the project's two entities
        var reading = Reading("Poughkeepsie", EntityClass.Place) with { Qualifier = "New York" };
        var tgn = new Candidate("t1", "tgn", "Poughkeepsie", EntityClass.Place, null, [], "local", 1.0, Placement: "Dutchess, New York, United States, North and Central America, World");
        var city = new Candidate("l1", "loc", "Poughkeepsie (N.Y.)", EntityClass.Place, null, [], "local", 0.85, Placement: "N.Y.");
        var town = new Candidate("l2", "loc", "Poughkeepsie (N.Y. : Town)", EntityClass.Place, null, [], "local", 0.85, Placement: "N.Y.", PlaceType: "Town");
        var ourCity = new Candidate("e1", "store", "Poughkeepsie (N.Y.)", EntityClass.Place, null, ["l1"], "store", 0.85, "e1", Placement: "N.Y.");
        var ourTown = new Candidate("e2", "store", "Poughkeepsie (N.Y. : Town)", EntityClass.Place, null, ["l2"], "store", 0.85, "e2", Placement: "N.Y.");
        var scored = Reconciler.Score(reading, [tgn, city, town, ourCity, ourTown], 120);
        Assert.Equal("t1", scored[1].JoinedTo);
        Assert.Null(scored[2].JoinedTo); Assert.True(scored[2].SetAside); Assert.Contains("holds this apart from its Poughkeepsie (N.Y.)", scored[2].Reason);
        Assert.Equal("t1", scored[3].JoinedTo);
        Assert.Null(scored[4].JoinedTo); Assert.Contains("not this group's", scored[4].Reason);
        Assert.Equal(["e1", "l1", "t1"], Reconciler.Groups(scored)[0].Members.Select(m => m.Candidate.Uri).OrderBy(x => x, StringComparer.Ordinal));
        // another place altogether, placed through the same holder: the one whose own name is the string's stays
        var downton = Reading("Downton", EntityClass.Place) with { Qualifier = "Wiltshire" };
        var tgnDownton = new Candidate("t2", "tgn", "Downton", EntityClass.Place, null, [], "local", 1.0, Placement: "Wiltshire, England, United Kingdom, Europe, World");
        var locDownton = new Candidate("l3", "loc", "Downton (Wiltshire, England)", EntityClass.Place, null, [], "local", 0.85, Placement: "Wiltshire, England");
        var onTheRock = new Candidate("l4", "loc", "Downton on the Rock (England)", EntityClass.Place, null, [], "local", 0.85, Placement: "England");
        var two = Reconciler.Score(downton, [tgnDownton, locDownton, onTheRock], 120);
        // since 2026-12-13 a heading whose own name is neither the string's nor the holder's is not placed through it at all, so it is
        // not joined and has nothing to be set aside from (it was joined and then set aside)
        Assert.Equal("t2", two[1].JoinedTo); Assert.Null(two[2].JoinedTo); Assert.False(two[2].SetAside);
        // a typed heading alone is the place at its level, as before
        var alone = Reconciler.Score(reading, [tgn, town], 120);
        Assert.False(alone[1].SetAside);
    }

    [Fact]
    public void Working_dates_that_begin_before_the_candidate_was_twelve_are_a_conflict()
    {
        static DateTimeOffset Jan(int y) => new(y, 1, 1, 0, 0, 0, TimeSpan.Zero);
        static DateTimeOffset Dec(int y) => new(y, 12, 31, 0, 0, 0, TimeSpan.Zero);
        static Lifespan Life(int b, int e) => new(Jan(b), Dec(b), Jan(e), Dec(e), $"{b}-{e}");
        static Lifespan Op(int b, int e) => new(null, Dec(b), Jan(e), null, $"op {b}-{e}");
        // "Browne, Joseph, op 1765-1783" and LoC's Joseph Browne, 1758-1835: at work at seven (counted 2026-12-14)
        Assert.Equal("at work in 1765, at 7", Reconciler.WorkBeforeTwelve(Op(1765, 1783), Life(1758, 1835)));
        Assert.Equal("at work in 1855, at 2", Reconciler.WorkBeforeTwelve(Op(1855, 1875), Life(1853, 1930)));
        Assert.Null(Reconciler.WorkBeforeTwelve(Op(1798, 1827), Life(1768, 1842)));
        // a list of artists recording the working years as a life is the same person; and a birth given only about is not held to
        Assert.Null(Reconciler.WorkBeforeTwelve(Op(1818, 1854), Life(1818, 1854))); Assert.Null(Reconciler.WorkBeforeTwelve(Op(1775, 1775), Life(1772, 1775)));
        Assert.Null(Reconciler.WorkBeforeTwelve(Op(1765, 1783), new Lifespan(Jan(1753), Dec(1763), Jan(1835), Dec(1835), "ca. 1758-1835")));
        var reading = Reading("Browne, Joseph", EntityClass.Person) with { Lifespan = Op(1765, 1783) };
        var scored = Reconciler.Score(reading, [new Candidate("l1", "loc", "Browne, Joseph, 1758-1835", EntityClass.Person, Life(1758, 1835), [], "local", 1.0)], 120)[0];
        Assert.True(scored.Veto); Assert.Contains("dates conflict (op 1765-1783 vs 1758-1835): at work in 1765, at 7", scored.Reason);
        Assert.False(Reconciler.Score(reading with { Lifespan = Op(1790, 1820) }, [new Candidate("l1", "loc", "Browne, Joseph, 1758-1835", EntityClass.Person, Life(1758, 1835), [], "local", 1.0)], 120)[0].Veto);
    }

    [Fact]
    public void A_place_labelled_with_its_own_name_again_in_brackets_is_the_bare_name()
    {
        // "München" (the second usability run, 2026-12-13): the gazetteer's city is "München (Kreisfreie Stadt München)", with no bare form
        Assert.Equal("München", LocalIndexSource.NameAgainInBrackets("München (Kreisfreie Stadt München)"));
        Assert.Equal("Los Angeles", LocalIndexSource.NameAgainInBrackets("Los Angeles (Los Angeles county)"));
        // brackets that tell places apart are left to: a kind, a period, somewhere else, a longer word that only begins with the name
        Assert.Null(LocalIndexSource.NameAgainInBrackets("China (historical)")); Assert.Null(LocalIndexSource.NameAgainInBrackets("Florence (near)"));
        Assert.Null(LocalIndexSource.NameAgainInBrackets("Göttingen (Niedersachsen)")); Assert.Null(LocalIndexSource.NameAgainInBrackets("Munich (Germany)"));
        Assert.Null(LocalIndexSource.NameAgainInBrackets("Bath (Bathurst)")); Assert.Null(LocalIndexSource.NameAgainInBrackets("München"));
        static AuthorityRecord Tgn(string uri, string label) => new(uri, "tgn", label, [], "Place", null, [], null, DateTimeOffset.UtcNow, null);
        var reading = Reading("München", EntityClass.Place);
        Assert.Equal(1.0, LocalIndexSource.ToCandidate(Tgn("t1", "München (Kreisfreie Stadt München)"), reading, "local").NameScore);
        Assert.Equal(0.85, LocalIndexSource.ToCandidate(Tgn("t2", "München (historical)"), reading, "local").NameScore);
    }

    [Fact]
    public void A_sources_one_record_of_a_name_is_not_joined_to_anothers_dated_one_where_its_own_account_is_at_odds()
    {
        // the second usability run (2026-12-13) at "Flynn, Tom": the project's entity held LoC's writer on art, born 1956, with ULAN's
        // one record of the name, "American designer, contemporary". Counted 2026-12-14: 139 strings decided by vote on this join
        static DateTimeOffset Jan(int y) => new(y, 1, 1, 0, 0, 0, TimeSpan.Zero);
        static DateTimeOffset Dec(int y) => new(y, 12, 31, 0, 0, 0, TimeSpan.Zero);
        static Lifespan Life(int b, int? e) => new(Jan(b), Dec(b), e is { } x ? Jan(x) : null, e is { } z ? Dec(z) : null, $"{b}-{e}");
        static Lifespan Active(int b, int e) => new(null, Dec(b), Jan(e), null, $"active {b}-{e}");
        static Lifespan Window(int b, int e) => new(Jan(b), null, null, Dec(e), $"{b}~-~{e}");
        static StringReading Written(string raw, string name, Lifespan l) =>
            new(new SourceString(1, "ds", "ctx", raw, StringKey.Normalise(raw), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), name, NameMatcher.Keys(name), [EntityClass.Person], l, [], [], null);
        static Candidate Loc(string name, Lifespan l) => new("l1", "loc", name, EntityClass.Person, l, [], "local", 1.0);
        static Candidate Ulan(string name, Lifespan? l, int? born = null) => new("u1", "ulan", name, EntityClass.Person, l, [], "local", 1.0, BornAbout: born);
        static ScoredCandidate Lone(StringReading r, Candidate dated, Candidate lone) => Reconciler.Score(r, [dated, lone], 120)[1];

        // no date of its own, and the string names a writer: shown beside the dated record, not joined to it
        var flynn = Loc("Flynn, Tom, 1956-", Life(1956, null));
        var designer = Ulan("Flynn, Tom", Window(1850, 2080));
        var author = Lone(Written("Flynn, Tom [1956-] (author)", "Flynn, Tom", Life(1956, null)), flynn, designer);
        Assert.Null(author.JoinedTo); Assert.False(author.Veto); Assert.True(author.SetAside); // shown, and not a rival of the dated record
        Assert.Contains("ulan's one record of the name, not joined to loc's dated one: its source gives it only a span of years it may have lived in, no date to check, and the string names an \"author\"", author.Reason);
        Assert.Null(Lone(Written("Bell, John [1755-1816] (bookseller)", "Bell, John", Life(1755, 1816)), Loc("Bell, John, 1755-1816", Life(1755, 1816)), Ulan("Bell, John", Window(1700, 1900))).JoinedTo);
        // the same record under a subject heading, or beside a maker's role, is joined as before
        Assert.Equal("l1", Lone(Written("Flynn, Tom, 1956-", "Flynn, Tom", Life(1956, null)), flynn, designer).JoinedTo);
        Assert.Equal("l1", Lone(Written("Flynn, Tom [1956-] (illustrator)", "Flynn, Tom", Life(1956, null)), flynn, designer).JoinedTo);

        // the other way round is as it was: the string's dates agree with the dated record of an artist, and a library's one undated
        // heading of the name is that artist's, in whatever role the string is written
        var asAuthor = Reconciler.Score(Written("Flynn, Tom [1956-] (author)", "Flynn, Tom", Life(1956, null)),
            [new Candidate("u2", "ulan", "Flynn, Tom", EntityClass.Person, Life(1956, null), [], "local", 1.0), new Candidate("l2", "loc", "Flynn, Tom", EntityClass.Person, null, [], "local", 1.0)], 120)[1];
        Assert.Equal("u2", asAuthor.JoinedTo); Assert.Contains("loc's one record of the name, which ulan dates", asAuthor.Reason);

        // its working dates at odds with the life the string states: at work at three, at two
        var smith = Lone(Written("Smith, Edward, 1820-1893", "Smith, Edward", Life(1820, 1893)), Loc("Smith, Edward, 1820-1893", Life(1820, 1893)), Ulan("Smith, Edward", Active(1823, 1851)));
        Assert.Null(smith.JoinedTo); Assert.Contains("it was at work in 1823, when the person the string dates was 3 years old", smith.Reason);
        Assert.Null(Lone(Written("Wilson, Edward, 1872-1912", "Wilson, Edward", Life(1872, 1912)), Loc("Wilson, Edward, 1872-1912", Life(1872, 1912)), Ulan("Wilson, Edward", Active(1874, 1874))).JoinedTo);
        // (work begun after the death is a conflict of dates, ruled out before the join is tried)
        Assert.True(Lone(Written("Barker, Robert, 1739-1806", "Barker, Robert", Life(1739, 1806)), Loc("Barker, Robert, 1739-1806", Life(1739, 1806)), Ulan("Barker, Robert", Active(1850, 1870))).Veto);
        // working dates inside the life are joined; and a birth the string gives only about ("c1680") is not held against "active ca. 1680"
        Assert.Equal("l1", Lone(Written("Buttersworth, Thomas, 1768-1842", "Buttersworth, Thomas", Life(1768, 1842)), Loc("Buttersworth, Thomas, 1768-1842", Life(1768, 1842)), Ulan("Buttersworth, Thomas", Active(1798, 1827))).JoinedTo);
        // nor is a quarter of a century named whole, which is a period and not the years of a person's work
        Assert.Equal("l1", Lone(Written("Chandra, Mohini, 1964-", "Chandra, Mohini", Life(1964, null)), Loc("Chandra, Mohini, 1964-", Life(1964, null)), Ulan("Chandra, Mohini", Active(1975, 1999))).JoinedTo);
        // (and as a date to check it is none: beside a writer's role it is not joined)
        Assert.Null(Lone(Written("Campbell, David [1957-] (author)", "Campbell, David", Life(1957, null)), Loc("Campbell, David, 1957-", Life(1957, null)), Ulan("Campbell, David", Active(1975, 1999))).JoinedTo);
        var about1680 = new Lifespan(Jan(1675), Dec(1685), Jan(1740), Dec(1740), "c1680-1740");
        Assert.Equal("l1", Lone(Written("Chambers, Ephraim, c1680-1740", "Chambers, Ephraim", about1680), Loc("Chambers, Ephraim, approximately 1680-1740", about1680), Ulan("Chambers, Ephraim", Active(1680, 1680))).JoinedTo);

        // the birth its description states, where its date fields give only a window: "British politician, born ca. 1649"
        Assert.Equal(1649, Lifespan.BornIn("British politician, born ca. 1649")); Assert.Equal(1937, Lifespan.BornIn("English painter, sculptor, and printmaker, born 1937"));
        Assert.Null(Lifespan.BornIn("Irish painter, 1739-1806")); Assert.Null(Lifespan.BornIn(null));
        var son = Written("Blathwayt, William, 1688-1742", "Blathwayt, William", Life(1688, 1742));
        var father = Lone(son, Loc("Blathwayt, William, 1688-1742", Life(1688, 1742)), Ulan("Blathwayt, William", Window(1639, 1749), born: 1649));
        Assert.Null(father.JoinedTo); Assert.Contains("it was born about 1649 by its own account, the person the string dates in 1688", father.Reason);
        Assert.Equal("l1", Lone(son, Loc("Blathwayt, William, 1688-1742", Life(1688, 1742)), Ulan("Blathwayt, William", Window(1639, 1749), born: 1690)).JoinedTo);
    }

    [Fact]
    public void A_heading_that_answers_by_a_variant_alone_is_not_placed_through_a_place_of_the_strings_name()
    {
        // the owner's desk, 2026-12-13, at "Southampton": LoC's Hampshire carries the old "County of Southampton" and was joined to
        // TGN's Southampton the unitary authority, the card offering "Same as Hampshire"
        var reading = Reading("Southampton", EntityClass.Place);
        var town = new Candidate("t1", "tgn", "Southampton", EntityClass.Place, null, [], "local", 1.0, Placement: "Southampton, England, United Kingdom, Europe, World", PlaceType: "inhabited places");
        var authority = new Candidate("t2", "tgn", "Southampton", EntityClass.Place, null, [], "local", 1.0, Placement: "England, United Kingdom, Europe, World", PlaceType: "unitary authorities", Labels: ["City of Southampton"]);
        var loc = new Candidate("l1", "loc", "Southampton (England)", EntityClass.Place, null, [], "local", 0.85, Placement: "England");
        var hampshire = new Candidate("l2", "loc", "Hampshire (England)", EntityClass.Place, null, [], "local", 0.85, Placement: "England", ByVariant: true);
        var scored = Reconciler.Score(reading, [town, authority, loc, hampshire], 120);
        Assert.Null(scored[3].JoinedTo);
        Assert.DoesNotContain("placed through", scored[3].Reason);
        // one place in two spellings still joins: the holder's other name is the heading's own
        var antwerp = Reading("Antwerpen", EntityClass.Place);
        var tgnAntwerp = new Candidate("t3", "tgn", "Antwerpen", EntityClass.Place, null, [], "local", 1.0, Placement: "Antwerpen, Flanders, Belgium, Europe, World", Labels: ["Antwerp", "Anvers"]);
        var locAntwerp = new Candidate("l3", "loc", "Antwerp (Belgium)", EntityClass.Place, null, [], "local", 0.85, Placement: "Belgium", ByVariant: true);
        Assert.Equal("t3", Reconciler.Score(antwerp, [tgnAntwerp, locAntwerp], 120)[1].JoinedTo);
    }

    [Fact]
    public void A_record_of_another_class_placed_in_a_place_is_not_that_place()
    {
        // finding 118: "Coventry (England)" grouped two dioceses with the city; the merge on the desk would have given the city their identifiers
        var reading = Reading("Coventry", EntityClass.Place) with { Qualifier = "England", Classes = [EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place] };
        var tgn = new Candidate("t1", "tgn", "Coventry", EntityClass.Place, null, [], "local", 1.0, Placement: "Coventry, West Midlands, England, United Kingdom, Europe, World");
        var loc = new Candidate("l1", "loc", "Coventry (England)", EntityClass.Place, null, [], "local", 1.0, Placement: "England");
        var diocese = new Candidate("l2", "loc", "Church of England. Diocese of Coventry", EntityClass.Group, null, [], "local", 0.85, Placement: "England");
        var catholic = new Candidate("l3", "loc", "Catholic Church. Diocese of Coventry and Lichfield (England)", EntityClass.Group, null, [], "local", 0.85, Placement: "England");
        var parish = new Candidate("l4", "loc", "Coventry (England : Parish)", EntityClass.Group, null, [], "local", 1.0, Placement: "England");
        var scored = Reconciler.Score(reading, [tgn, loc, diocese, catholic, parish], 120);
        Assert.Equal("t1", scored[1].JoinedTo);
        Assert.Null(scored[2].JoinedTo); Assert.Null(scored[3].JoinedTo); Assert.Null(scored[4].JoinedTo);
        Assert.Equal(["l1", "t1"], Reconciler.Groups(scored)[0].Members.Select(m => m.Candidate.Uri).OrderBy(x => x, StringComparer.Ordinal));
        // a building LoC holds as a body and TGN as a place is one thing: the record's own name is the string's
        var castle = Reading("Balmoral Castle", EntityClass.Place) with { Qualifier = "Aberdeenshire", Classes = [EntityClass.Type, EntityClass.Person, EntityClass.Group, EntityClass.Place] };
        var tgnCastle = new Candidate("t2", "tgn", "Balmoral Castle", EntityClass.Place, null, [], "local", 1.0, Placement: "Aberdeenshire, Scotland, United Kingdom, Europe, World");
        var lcshCastle = new Candidate("s1", "lcsh", "Balmoral Castle (Scotland)", EntityClass.Group, null, [], "local", 0.85, Placement: "Scotland");
        Assert.Equal("t2", Reconciler.Score(castle, [tgnCastle, lcshCastle], 120)[1].JoinedTo);
    }

    [Fact]
    public void A_coarser_placement_inside_the_placed_one_is_the_same_place_and_joins_its_group()
    {
        var reading = Reading("Princes Risborough", EntityClass.Place) with { Qualifier = "Buckinghamshire" };
        var tgn = new Candidate("t1", "tgn", "Princes Risborough", EntityClass.Place, null, [], "local", 1.0, Placement: "Buckinghamshire, England, United Kingdom, Europe, World");
        var loc = new Candidate("l1", "loc", "Princes Risborough (England)", EntityClass.Place, null, [], "local", 0.85, Placement: "England");
        var store = new Candidate("e1", "store", "Princes Risborough (England)", EntityClass.Place, null, ["l1"], "store", 0.85, "e1", Placement: "England");
        var maine = new Candidate("l2", "loc", "Princes Risborough (Me.)", EntityClass.Place, null, [], "local", 0.85, Placement: "Me.");
        var indiana = new Candidate("t2", "tgn", "Princes Risborough", EntityClass.Place, null, [], "local", 1.0, Placement: "Gibson, Indiana, United States, North and Central America, World");
        var scored = Reconciler.Score(reading, [tgn, loc, store, maine, indiana], 120);
        Assert.Equal("t1", scored[1].JoinedTo); Assert.False(scored[1].Veto); Assert.Contains("placed through tgn", scored[1].Reason);
        Assert.Equal("t1", scored[2].JoinedTo); Assert.False(scored[2].Veto);
        Assert.Null(scored[3].JoinedTo); Assert.True(scored[3].Veto); // "Me." is Maine: a namesake the qualifier does not place
        Assert.True(scored[4].Veto); // a namesake the qualifier does not place
        var groups = Reconciler.Groups(scored);
        Assert.Equal(["loc", "tgn"], groups[0].Sources.OrderBy(x => x, StringComparer.Ordinal)); // two sources now agree: a vote, and the LoC id travels with the TGN one
        // without a qualifier on the string, a record that says where it is still joins the one other-source record that holds it:
        // LoC's "Abbeyleix (Ireland)" at 0.85 is TGN's Abbeyleix in Laois, Ireland, and the two sources agree
        var bare = Reading("Abbeyleix", EntityClass.Place);
        var abbeyleix = new Candidate("t3", "tgn", "Abbeyleix", EntityClass.Place, null, [], "local", 1.0, Placement: "Laois, Ireland, Europe, World");
        var locAbbeyleix = new Candidate("l3", "loc", "Abbeyleix (Ireland)", EntityClass.Place, null, [], "local", 0.85, Placement: "Ireland");
        var joined = Reconciler.Score(bare, [abbeyleix, locAbbeyleix], 120);
        Assert.Equal("t3", joined[1].JoinedTo); Assert.False(joined[1].Veto);
        Assert.Equal(["loc", "tgn"], Reconciler.Groups(joined)[0].Sources.OrderBy(x => x, StringComparer.Ordinal));
        // inside two namesakes of another source it joins neither, and a record of another class is not a place to hold
        var second = abbeyleix with { Uri = "t4", Placement = "Offaly, Ireland, Europe, World" };
        Assert.Null(Reconciler.Score(bare, [abbeyleix, second, locAbbeyleix], 120)[2].JoinedTo);
        var clergyman = new Candidate("l4", "loc", "Abbeyleix, John (Clergyman)", EntityClass.Person, null, [], "local", 0.85, Placement: "Clergyman");
        Assert.Null(Reconciler.Score(bare with { Classes = [EntityClass.Place, EntityClass.Person] }, [abbeyleix, clergyman], 120)[1].JoinedTo);
        // the project's one entity of the name with no placement of its own joins the placed group ("Adelaide" for "Adelaide, South Australia")
        var adelaide = Reading("Adelaide", EntityClass.Place) with { Qualifier = "South Australia" };
        var tgnAdelaide = new Candidate("t5", "tgn", "Adelaide", EntityClass.Place, null, [], "local", 1.0, Placement: "Adelaide, South Australia, Australia, Oceania, World");
        var own = new Candidate("e2", "store", "Adelaide", EntityClass.Place, null, [], "store", 1.0, "e2");
        var reused = Reconciler.Score(adelaide, [tgnAdelaide, own], 120);
        Assert.Equal("t5", reused[1].JoinedTo); Assert.Contains("the project's one Adelaide", reused[1].Reason);
        // finding 119: not when the entity's Wikidata item gives another record of a source than the placed group holds ("Madison", the
        // borough in New Jersey by its item, beside a string placed in Wisconsin); an item that gives the group's own record, or
        // nothing in the group's sources, is no bar
        var madison = Reading("Madison", EntityClass.Place) with { Qualifier = "Wisconsin" };
        var tgnMadison = new Candidate("http://vocab.getty.edu/tgn/7013966", "tgn", "Madison", EntityClass.Place, null, [], "local", 1.0, Placement: "Dane, Wisconsin, United States, North and Central America, World");
        var locMadison = new Candidate("http://id.loc.gov/authorities/names/n79081547", "loc", "Madison (Wis.)", EntityClass.Place, null, [], "local", 1.0, Placement: "Wis.");
        Candidate Ours(params string[] gives) => new("e3", "store", "Madison", EntityClass.Place, null, ["http://www.wikidata.org/entity/Q938359"], "store", 1.0, "e3", Gives: gives);
        var jersey = Reconciler.Score(madison, [tgnMadison, locMadison, Ours("http://viaf.org/viaf/123122796", "http://id.loc.gov/authorities/names/n50027836")], 120);
        Assert.Null(jersey[2].JoinedTo); Assert.Contains("aligned elsewhere", jersey[2].Reason); Assert.Contains("loc's n50027836", jersey[2].Reason);
        Assert.NotNull(Reconciler.Score(madison, [tgnMadison, locMadison, Ours("http://id.loc.gov/authorities/names/n79081547")], 120)[2].JoinedTo);
        Assert.NotNull(Reconciler.Score(madison, [tgnMadison, locMadison, Ours("http://viaf.org/viaf/123122796")], 120)[2].JoinedTo);
        Assert.Equal("t5", Reconciler.Groups(reused)[0].Best.Candidate.Uri); Assert.Equal(2, Reconciler.Groups(reused)[0].Members.Count);
        // two of the project's own, or two placed records, and neither is chosen for it
        Assert.All(Reconciler.Score(adelaide, [tgnAdelaide, own, own with { Uri = "e3", EntityId = "e3" }], 120).Skip(1), m => Assert.Null(m.JoinedTo));
        Assert.Null(Reconciler.Score(adelaide, [tgnAdelaide, tgnAdelaide with { Uri = "t6" }, own], 120)[2].JoinedTo);
        Assert.Contains("l1", groups[0].Uris); Assert.Contains("e1", groups[0].Uris);
        // inside two placed records of one source with the same parent string (a city and its district), with no level to go by, the
        // coarser record is placed through the one whose own name it is (finding 49); two of the same name are placed through neither
        var district = new Candidate("t3", "tgn", "Landkreis Princes Risborough", EntityClass.Place, null, [], "local", 1.0, Placement: tgn.Placement);
        var byName = Reconciler.Score(reading, [tgn, district, loc], 120);
        Assert.Equal("t1", byName[2].JoinedTo); Assert.Contains("whose own name it is among 2", byName[2].Reason);
        var ambiguous = Reconciler.Score(reading, [tgn, tgn with { Uri = "t3" }, loc], 120);
        Assert.Null(ambiguous[2].JoinedTo); Assert.False(ambiguous[2].Veto);
        Assert.Equal(3, Reconciler.Groups(ambiguous).Count);
    }

    [Fact]
    public void A_home_vocabulary_carries_another_vocabulary_s_exact_term_as_an_equivalent()
    {
        var reading = Reading("Juvenile literature", EntityClass.Type) with { Home = "lcsh" };
        var lcsh = new Candidate("http://id.loc.gov/authorities/subjects/sh85071184", "lcsh", "Juvenile literature", EntityClass.Type, null, [], "local", 1.0);
        var aat = new Candidate("http://vocab.getty.edu/aat/300263209", "aat", "children's literature", EntityClass.Type, null, [], "local", 1.0); // an exact variant label
        var near = new Candidate("http://vocab.getty.edu/aat/300000001", "aat", "Juvenile fiction", EntityClass.Type, null, [], "local", 0.8);
        var scored = Reconciler.Score(reading, [lcsh, aat, near], 120);
        Assert.Equal(lcsh.Uri, scored[1].JoinedTo); Assert.Contains("carried by lcsh", scored[1].Reason);
        Assert.Null(scored[2].JoinedTo); // not exact: a rival still, below the margin
        var groups = Reconciler.Groups(scored);
        Assert.Equal(["aat", "lcsh"], groups[0].Sources.OrderBy(x => x, StringComparer.Ordinal)); // two sources: a vote, with the AAT id as an equivalent
        // two exact home records are rivals for the desk, and carry nothing
        var twice = Reconciler.Score(reading, [lcsh, lcsh with { Uri = "http://id.loc.gov/authorities/subjects/sh2" }, aat], 120);
        Assert.All(twice, m => Assert.Null(m.JoinedTo));
        // without a home vocabulary the exact terms stay rival groups
        Assert.Equal(2, Reconciler.Groups(Reconciler.Score(reading with { Home = null }, [lcsh, aat], 120)).Count);
        // only a record of the home record's own class is carried: ULAN's George Dance matches "Dance" exactly through a
        // variant but is a person, not LCSH's topic, and stays a rival (the string goes to the desk, not to a person entity)
        var dance = Reading("Dance", EntityClass.Type, EntityClass.Person) with { Home = "lcsh" };
        var topic = new Candidate("http://id.loc.gov/authorities/subjects/sh85035886", "lcsh", "Dance", EntityClass.Type, null, [], "local", 1.0);
        var george = new Candidate("http://vocab.getty.edu/ulan/500030341", "ulan", "Dance, George, the younger", EntityClass.Person, null, [], "local", 1.0);
        var mixed = Reconciler.Score(dance, [topic, george], 120);
        Assert.Null(mixed[1].JoinedTo);
        Assert.Equal(2, Reconciler.Groups(mixed).Count);
        // a vocabulary with several exact terms of the name carries none of them, and they are set aside: the home record stands
        var collections = Reading("Private collections", EntityClass.Type) with { Home = "lcsh" };
        var lcshPc = new Candidate("http://id.loc.gov/authorities/subjects/sh2002006524", "lcsh", "Private collections", EntityClass.Type, null, [], "local", 1.0);
        var repositories = new Candidate("http://vocab.getty.edu/aat/300443967", "aat", "private collections (repositories)", EntityClass.Type, null, [], "local", 1.0);
        var groupings = new Candidate("http://vocab.getty.edu/aat/300146236", "aat", "private collections (object groupings)", EntityClass.Type, null, [], "local", 1.0);
        var several = Reconciler.Score(collections, [lcshPc, repositories, groupings], 120);
        Assert.False(several[0].SetAside);
        Assert.True(several[1].SetAside); Assert.False(several[1].Veto); Assert.Contains("aat has 2 exact terms of the name, none carried", several[1].Reason);
        Assert.True(several[2].SetAside);
        var decided = Reconciler.Groups(several);
        Assert.Equal(lcshPc.Uri, decided[0].Best.Candidate.Uri); Assert.Equal(["lcsh"], decided[0].Sources); Assert.False(decided[0].Vetoed);
        // a term the home record's links say is the same thing is in the group already and is left alone
        var linked = Reconciler.Score(collections, [lcshPc with { SameAs = [repositories.Uri] }, repositories, groupings], 120);
        Assert.False(linked[1].SetAside); Assert.Null(linked[1].JoinedTo); Assert.True(linked[2].SetAside);
        Assert.Equal(lcshPc.Uri, Reconciler.Groups(linked)[0].Best.Candidate.Uri); Assert.False(Reconciler.Groups(linked)[0].Vetoed);
    }

    [Fact]
    public void A_lower_case_part_is_a_hyphenated_heading_keyed_with_the_separator()
    {
        var rule = ProjectManifest.PmcDefault.ToOptions().Contexts["keywords"];
        static SourceString Keyword(string raw) => new(1, "ds", "keywords", raw, StringKey.Normalise(raw), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1);
        var rejoined = StringReading.Read(Keyword("Stage--setting and scenery"), rule, null);
        Assert.Null(rejoined.Parts); Assert.Equal("Stage-setting and scenery", rejoined.Text); // one heading, looked up whole
        var mixed = StringReading.Read(Keyword("Theaters--Stage--setting and scenery--Great Britain"), rule, null);
        Assert.Equal(["Theaters", "Stage-setting and scenery", "Great Britain"], mixed.Parts); Assert.Equal("Theaters--Stage-setting and scenery--Great Britain", mixed.Text);
        var plain = StringReading.Read(Keyword("Art, Modern--20th century"), rule, null);
        Assert.Equal(["Art, Modern", "20th century"], plain.Parts); Assert.Equal("Art, Modern--20th century", plain.Text); // a digit is not lower case
        // a part that is only a prefix was split from its word at the hyphen
        Assert.Null(StringReading.Read(Keyword("Pre--Raphaelitism"), rule, null).Parts);
        Assert.Equal("Pre-Raphaelitism", StringReading.Read(Keyword("Pre--Raphaelitism"), rule, null).Text);
        Assert.Equal(["Pre-Raphaelites", "Exhibitions"], StringReading.Read(Keyword("Pre--Raphaelites--Exhibitions"), rule, null).Parts);
        // a heading's parenthetical is read as its qualifier in a context that is not qualified, commas left alone, the whole heading kept as the label
        var headRule = ProjectManifest.PmcDefault.ToOptions().Contexts["keywords:head"];
        var cornwall = StringReading.Read(Keyword("Cornwall (England : County)"), headRule, null);
        Assert.Equal("Cornwall", cornwall.Text); Assert.Equal("England", cornwall.Qualifier); Assert.Equal("Cornwall (England : County)", cornwall.Label); Assert.False(cornwall.IsQualified);
        var modern = StringReading.Read(Keyword("Art, Modern"), headRule, null);
        Assert.Null(modern.Qualifier); Assert.Equal("Art, Modern", modern.Label);
    }

    [Fact]
    public void A_parenthetical_after_initials_is_the_fuller_form_of_the_name()
    {
        Assert.Equal(0.97, NameMatcher.Score("Oppé, A. P.", ["Oppé, A. P. (Adolf Paul)"])); // MARC 100 $q: the same name
        Assert.Equal(0.85, NameMatcher.Score("Smith, John", ["Smith, John (Clergyman)"])); // a qualifier after a full name: review territory
    }

    [Fact]
    public void A_context_s_collections_choose_among_a_vocabulary_s_namesakes()
    {
        // LCSH holds "Catalogs" three times (checked against id.loc.gov, 2026-10-20): the topic heading, a topical subdivision and a form subdivision
        static Candidate Lcsh(string id, string label, params string[] collections) => new($"http://id.loc.gov/authorities/subjects/{id}", "lcsh", label, EntityClass.Type, null, [], "local", 1.0, Collections: collections);
        var heading = Lcsh("sh85020898", "Catalogs", "LCSHAuthorizedHeadings", "LCSH_General", "SubdivideGeographically");
        var topical = Lcsh("sh2005003411", "Catalogs", "Subdivisions", "TopicSubdivisions", "LCSH_General");
        var form = Lcsh("sh99001246", "Catalogs", "Subdivisions", "GenreFormSubdivisions", "LCSH_General");
        var aat = new Candidate("http://vocab.getty.edu/aat/300026059", "aat", "catalogs (documents)", EntityClass.Type, null, [], "local", 1.0); // no collections: left alone
        var sub = Reading("Catalogs", EntityClass.Type) with { Home = "lcsh", Collections = ["GenreFormSubdivisions", "Subdivisions"] };
        var scored = Reconciler.Score(sub, [heading, topical, form, aat], 120);
        Assert.True(scored[0].SetAside); Assert.False(scored[0].Veto); Assert.Contains("GenreFormSubdivisions record of the name is the one wanted here", scored[0].Reason);
        Assert.True(scored[1].SetAside); // in Subdivisions, but the form subdivision is wanted first
        Assert.False(scored[2].SetAside);
        Assert.Equal(form.Uri, scored[3].JoinedTo); // one exact home record left: the home rule carries AAT's term
        Assert.Equal(form.Uri, Reconciler.Groups(scored)[0].Best.Candidate.Uri);
        // the heads want the heading
        var head = Reading("Catalogs", EntityClass.Type) with { Home = "lcsh", Collections = ["LCSHAuthorizedHeadings"] };
        var heads = Reconciler.Score(head, [heading, topical, form], 120);
        Assert.False(heads[0].SetAside); Assert.True(heads[1].SetAside); Assert.True(heads[2].SetAside);
        // a lone record stands whatever its collection, and without a wanted collection all three are rivals
        Assert.False(Reconciler.Score(head, [form], 120)[0].SetAside);
        Assert.All(Reconciler.Score(sub with { Collections = null }, [heading, topical, form], 120), m => Assert.False(m.SetAside));
        // a record set aside by preference does not poison the group another vocabulary's links put it in: AAT's "twentieth century
        // (dates CE)" is exactMatch to LCSH's topic "Twentieth century" (checked at vocab.getty.edu, 2026-10-21), which is set aside for
        // the subdivision "20th century"; the group of the three still stands, with two sources
        var sub20 = Reading("20th century", EntityClass.Period) with { Home = "lcsh", Collections = ["Subdivisions"] };
        var subdivision = new Candidate("http://id.loc.gov/authorities/subjects/sh2002012476", "lcsh", "20th century", EntityClass.Period, null, [], "local", 1.0, Collections: ["Subdivisions", "TemporalSubdivisions"]);
        var topic20 = new Candidate("http://id.loc.gov/authorities/subjects/sh85139020", "lcsh", "Twentieth century", EntityClass.Period, null, [], "local", 1.0, Collections: ["LCSHAuthorizedHeadings"]);
        var aat20 = new Candidate("http://vocab.getty.edu/aat/300404514", "aat", "twentieth century (dates CE)", EntityClass.Period, null, [topic20.Uri], "local", 1.0);
        var century = Reconciler.Groups(Reconciler.Score(sub20, [subdivision, topic20, aat20], 120));
        Assert.False(century[0].Vetoed); Assert.Equal(3, century[0].Members.Count);
        Assert.Equal(["aat", "lcsh"], century[0].Sources.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(subdivision.Uri, century[0].Best.Candidate.Uri);
        // the collections reach a candidate from the record's data
        var record = new AuthorityRecord(form.Uri, "lcsh", "Catalogs", ["Catalogs"], "Type", null, [], "{\"collections\":[\"GenreFormSubdivisions\",\"Subdivisions\"]}", DateTimeOffset.UtcNow, "test");
        Assert.Equal(["GenreFormSubdivisions", "Subdivisions"], LocalIndexSource.ToCandidate(record, sub, "local").Collections);
    }

    [Fact]
    public void A_loc_subdivision_id_is_the_heading_it_was_made_from()
    {
        var reading = Reading("Massachusetts", EntityClass.Place);
        var record = new AuthorityRecord("http://id.loc.gov/authorities/names/n79007084-781", "loc", "Massachusetts", ["Massachusetts"], "Place", null, [], null, DateTimeOffset.UtcNow, "test");
        Assert.Contains("http://id.loc.gov/authorities/names/n79007084", LocalIndexSource.ToCandidate(record, reading, "local").SameAs);
        var plain = record with { Uri = "http://id.loc.gov/authorities/names/n79007084" };
        Assert.Empty(LocalIndexSource.ToCandidate(plain, reading, "local").SameAs);
    }
}

[Collection("postgres")]
public class ReconcilerStoreTests(PostgresFixture pg)
{
    private static string Dataset() => "ds-" + IdMinter.Generate(6);

    // A sliver of ULAN in the shapes the Getty N-Triples use (checked against vocab.getty.edu 2026-10-18).
    private const string AatSample = """
        <http://vocab.getty.edu/aat/300026059> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#Concept> .
        <http://vocab.getty.edu/aat/300026059> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/aat/term/1000026059-en> .
        <http://vocab.getty.edu/aat/300026059> <http://www.w3.org/2008/05/skos-xl#altLabel> <http://vocab.getty.edu/aat/term/1000026060-en> .
        <http://vocab.getty.edu/aat/300026059> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/aat/term/1000026059-en> .
        <http://vocab.getty.edu/aat/term/1000026059-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "catalogs (documents)"@en .
        <http://vocab.getty.edu/aat/term/1000026060-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "catalogues (documents)"@en-GB .
        <http://vocab.getty.edu/aat/300026059> <http://www.w3.org/2008/05/skos-xl#altLabel> <http://vocab.getty.edu/aat/term/1000026061-nl> .
        <http://vocab.getty.edu/aat/term/1000026061-nl> <http://www.w3.org/2008/05/skos-xl#literalForm> "catalogi"@nl .
        <http://vocab.getty.edu/aat/300404514> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#Concept> .
        <http://vocab.getty.edu/aat/300404514> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/aat/term/1000644183-en> .
        <http://vocab.getty.edu/aat/300404514> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/aat/term/1000644183-en> .
        <http://vocab.getty.edu/aat/term/1000644183-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "twentieth century (dates CE)"@en .
        <http://vocab.getty.edu/aat/300404514> <http://vocab.getty.edu/ontology#parentString> "<dates by century or millennium>, dates (spans of time), <dates and dating systems>, multidisciplinary concepts, Associated Concepts (hierarchy name), Associated Concepts Facet" .
        """;

    private const string UlanSample = """
        <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
        <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500065078-en> .
        <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/2008/05/skos-xl#altLabel> <http://vocab.getty.edu/ulan/term/1500065079-en> .
        <http://vocab.getty.edu/ulan/500115493> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500065078-en> .
        <http://vocab.getty.edu/ulan/term/1500065078-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Dürer, Albrecht"@en .
        <http://vocab.getty.edu/ulan/term/1500065079-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Albrecht Dürer"@en .
        <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/2004/02/skos/core#exactMatch> <http://id.loc.gov/authorities/names/n79118011> .
        <http://vocab.getty.edu/ulan/500115493> <http://www.w3.org/2004/02/skos/core#exactMatch> <https://wikidata.org/wiki/Q5580> .
        <http://vocab.getty.edu/ulan/500115493> <http://xmlns.com/foaf/0.1/focus> <http://vocab.getty.edu/ulan/500115493-agent> .
        <http://vocab.getty.edu/ulan/500115493> <http://vocab.getty.edu/ontology#agentTypePreferred> <http://vocab.getty.edu/aat/300025103> .
        <http://vocab.getty.edu/ulan/500115493-agent> <http://vocab.getty.edu/ontology#biographyPreferred> <http://vocab.getty.edu/ulan/bio/4000168516> .
        <http://vocab.getty.edu/ulan/500115493-agent> <http://vocab.getty.edu/ontology#nationalityPreferred> <http://vocab.getty.edu/aat/300111192> .
        <http://vocab.getty.edu/ulan/bio/4000168516> <http://vocab.getty.edu/ontology#estStart> "1471"^^<http://www.w3.org/2001/XMLSchema#gYear> .
        <http://vocab.getty.edu/ulan/bio/4000168516> <http://vocab.getty.edu/ontology#estEnd> "1528"^^<http://www.w3.org/2001/XMLSchema#gYear> .
        <http://vocab.getty.edu/ulan/bio/4000168516> <http://schema.org/description> "German printmaker and painter, 1471-1528" .
        <http://vocab.getty.edu/ulan/500301641> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#GroupConcept> .
        <http://vocab.getty.edu/ulan/500301641> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500101-en> .
        <http://vocab.getty.edu/ulan/500301641> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500101-en> .
        <http://vocab.getty.edu/ulan/term/1500101-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Tate Gallery"@en .
        <http://vocab.getty.edu/ulan/500000001> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
        <http://vocab.getty.edu/ulan/500000001> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500000001-en> .
        <http://vocab.getty.edu/ulan/500000001> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500000001-en> .
        <http://vocab.getty.edu/ulan/term/1500000001-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Smith, John"@en .
        <http://vocab.getty.edu/ulan/500000002> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
        <http://vocab.getty.edu/ulan/500000002> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500000002-en> .
        <http://vocab.getty.edu/ulan/500000002> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500000002-en> .
        <http://vocab.getty.edu/ulan/term/1500000002-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Smith, John"@en .
        <http://vocab.getty.edu/ulan/300000000> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#Facet> .
        <http://vocab.getty.edu/ulan/300000000> <http://vocab.getty.edu/ontology#parentString> "ignored" .
        """;

    [PostgresFact]
    public async Task Getty_triples_load_as_authority_records_with_labels_dates_links_and_nationality()
    {
        var result = await new GettyVocabLoader(pg.Store).LoadAsync(NTriples.ReadText(UlanSample), GettyVocabulary.Ulan, "test-sample");
        Assert.Equal(4, result.Records);
        var durer = (await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500115493"))!;
        Assert.Equal("ulan", durer.Source);
        Assert.Equal("Dürer, Albrecht", durer.Label);
        Assert.Equal("Person", durer.Type);
        Assert.Contains("Albrecht Dürer", durer.Labels);
        Assert.Equal(1471, durer.Lifespan!.BeginEarliest!.Value.Year);
        Assert.Equal(1528, durer.Lifespan.EndLatest!.Value.Year);
        Assert.Equal(["http://id.loc.gov/authorities/names/n79118011", "http://www.wikidata.org/entity/Q5580"], durer.SameAs.OrderBy(x => x));
        Assert.Contains("300111192", durer.DataJson);
        Assert.Contains("German printmaker", durer.DataJson);
        Assert.Equal("test-sample", durer.SourceVersion);
        Assert.Equal("Group", (await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500301641"))!.Type);
        Assert.Null(await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/300000000"));
        // found by the folded key and by the inverted order
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "ulan", "Person"));
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["albrecht durer"], "ulan"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500301417", "ulan", "Thomas Agnew & Sons", ["Agnew's"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(NameMatcher.Keys("Thos. Agnew & Sons Ltd"), "ulan", "Group"));
        // an AAT term is indexed without its parenthetical qualifier too, so a bare "catalogs" is exact on "catalogs (documents)"
        // every language's terms unless the loader is told which: the Dutch term is a label
        Assert.Equal(2, (await new GettyVocabLoader(pg.Store).LoadAsync(NTriples.ReadText(AatSample), GettyVocabulary.Aat, "test-sample")).Records);
        Assert.Contains("catalogi", (await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/aat/300026059"))!.Labels);
        // told English, it keeps "en" and "en-GB" and drops the Dutch (a catalogue in English matched other languages' words at full score)
        Assert.Equal(2, (await new GettyVocabLoader(pg.Store) { Languages = ["en"] }.LoadAsync(NTriples.ReadText(AatSample), GettyVocabulary.Aat, "test-sample")).Records);
        // a span of time is a Period, as LCSH's chronological subdivisions are, so the home rule can carry it for "20th century"
        var century = (await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/aat/300404514"))!;
        Assert.Equal("Period", century.Type); Assert.Contains("twentieth century", century.Labels);
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["twentieth century"], "aat", "Period"));
        var catalogs = (await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/aat/300026059"))!;
        Assert.Equal("catalogs (documents)", catalogs.Label);
        Assert.Equal(["catalogs", "catalogs (documents)", "catalogues", "catalogues (documents)"], catalogs.Labels.Order(StringComparer.Ordinal));
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["catalogs"], "aat", "Type"));
        Assert.Equal(1.0, NameMatcher.Score("Catalogs", catalogs.Labels));
        Assert.Null(GettyVocabLoader.BareTerm("diaries")); Assert.Equal("twentieth century", GettyVocabLoader.BareTerm("twentieth century (dates CE)"));
        // a reload without a record retires it; a stale key is recomputed by reindexing
        await using (var cmd = pg.DataSource.CreateCommand("update authority_records set normalised_labels = '{stale}' where uri = 'http://vocab.getty.edu/ulan/500115493'")) await cmd.ExecuteNonQueryAsync();
        Assert.Empty(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "ulan", "Person"));
        var reindexed = await pg.Store.ReindexLabelsAsync("ulan");
        Assert.Equal(1, reindexed.AuthorityRecords); // only the stale row is rewritten; current rows are left alone
        Assert.Equal(0, (await pg.Store.ReindexLabelsAsync("loc")).AuthorityRecords); // another source: nothing to do
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "ulan", "Person"));
        var smaller = UlanSample[..UlanSample.IndexOf("<http://vocab.getty.edu/ulan/500301641>", StringComparison.Ordinal)]; // Dürer only
        await Task.Delay(50);
        // the second load takes the large-batch path, which rebuilds the label indexes around the insert
        pg.Store.RebuildIndexesAbove = 1;
        try { await new GettyVocabLoader(pg.Store).LoadAsync(NTriples.ReadText(smaller), GettyVocabulary.Ulan, "test-sample-2"); }
        finally { pg.Store.RebuildIndexesAbove = 500_000; }
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "ulan", "Person")); // the rebuilt index answers
        Assert.Contains(await pg.Store.AuthoritySourcesAsync(), src => src.Source == "ulan" && src.Records >= 1);
        // a lookup across sources is a union over the loaded sources; an unknown source finds nothing
        Assert.NotEmpty(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"]));
        Assert.Empty(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "viaf")); // not loaded: answered without a query
        await Assert.ThrowsAsync<ArgumentException>(() => pg.Store.FindAuthoritiesByLabelsAsync(["x"], "bad source"));
        Assert.NotNull(await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500115493"));
        Assert.Null(await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500301641")); // retired: not in the new dump
        Assert.Null(await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500301417")); // the hand-added Agnew's went with it
        Assert.Single(await pg.Store.FindAuthoritiesBySameAsAsync("http://www.wikidata.org/entity/Q5580"), a => a.Source == "ulan"); // the LoC sample links to the same Wikidata item
    }

    [Fact]
    public void Getty_bounds_are_tight_only_when_the_biography_states_the_year()
    {
        var durer = GettyVocabLoader.LifespanFromYears("1471", "1528", "German printmaker and painter, 1471-1528")!;
        Assert.True(durer.IsDated);
        Assert.Equal("1471-1528", durer.Text);
        var window = GettyVocabLoader.LifespanFromYears("1850", "2080", "American painter, active 20th century")!; // ULAN's window of possibility
        Assert.False(window.IsDated);
        Assert.Equal(1850, window.BeginEarliest!.Value.Year); Assert.Null(window.BeginLatest); Assert.Null(window.EndEarliest); Assert.Equal(2080, window.EndLatest!.Value.Year);
        Assert.Equal("1850~-~2080", window.Text);
        var living = GettyVocabLoader.LifespanFromYears("1950", "2050", "British sculptor, born 1950")!;
        Assert.True(Lifespan.Tight(living.BeginEarliest, living.BeginLatest)); Assert.Null(living.EndEarliest); // birth stated, end an outer bound
        Assert.Null(GettyVocabLoader.LifespanFromYears("1", "2090", "Italian painter")); // ULAN's "no dates"
        // a window agrees with nothing, but can still conflict
        var dated = new Lifespan(new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1900, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1900-");
        Assert.Equal(DateAgreement.Incomparable, dated.Compare(window));
        Assert.Equal(DateAgreement.Conflict, new Lifespan(new DateTimeOffset(1700, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1700, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1700-").Compare(window)); // born before the window opens
        Assert.Equal(DateAgreement.Conflict, dated.Compare(living)); // born 1900 is not born 1950
        Assert.Equal(DateAgreement.Agree, new Lifespan(new DateTimeOffset(1950, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1950, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1950-").Compare(living));
        Assert.Equal("Group", GettyVocabLoader.ClassFor("Person", "http://vocab.getty.edu/aat/300386361")); // a corporate body typed as a person
        Assert.Equal("Person", GettyVocabLoader.ClassFor("Person", "http://vocab.getty.edu/aat/300025103")); // an artist stays a person
        Assert.Equal("Place", GettyVocabLoader.ClassFor("Place", null));
    }

    // A sliver of the LC Name Authority File in the MADS/RDF shapes (checked against a 2024 export on 2026-10-18).
    private const string LocSample = """
        <http://id.loc.gov/authorities/names/n79118011> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Authority> .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#PersonalName> .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "D\u00FCrer, Albrecht, 1471-1528" .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasVariant> _:v1 .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasSource> _:c1 .
        _:c1 <http://www.loc.gov/mads/rdf/v1#citationSource> "His Underweysung der Messung, 1525:" .
        _:c1 <http://www.loc.gov/mads/rdf/v1#citationNote> "t.p. (Albrecht D\u00FCrer)" .
        _:c1 <http://www.loc.gov/mads/rdf/v1#citationStatus> "found" .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasSource> _:c2 .
        _:c2 <http://www.loc.gov/mads/rdf/v1#citationSource> "Panofsky, E. The life and art of Albrecht D\u00FCrer, 1955" .
        _:v1 <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#PersonalName> .
        _:v1 <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Variant> .
        _:v1 <http://www.loc.gov/mads/rdf/v1#variantLabel> "Durero, Alberto, 1471-1528" .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasExactExternalAuthority> <http://viaf.org/viaf/54146219> .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasExactExternalAuthority> <http://viaf.org/viaf/sourceID/LC%7Cn79118011#skos:Concept> .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#hasCloseExternalAuthority> <http://www.wikidata.org/entity/Q5580> .
        <http://id.loc.gov/authorities/names/n79118011> <http://www.loc.gov/mads/rdf/v1#identifiesRWO> <http://id.loc.gov/rwo/agents/n79118011> .
        <http://id.loc.gov/rwo/agents/n79118011> <http://www.loc.gov/mads/rdf/v1#birthDate> "1471-05-21" .
        <http://id.loc.gov/rwo/agents/n79118011> <http://www.loc.gov/mads/rdf/v1#deathDate> "1528-04-06" .
        <http://id.loc.gov/rwo/agents/n79118011> <http://www.loc.gov/mads/rdf/v1#occupation> <http://id.loc.gov/authorities/subjects/sh85104291> .
        <http://id.loc.gov/authorities/names/n50063091> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#CorporateName> .
        <http://id.loc.gov/authorities/names/n50063091> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Tate Gallery" .
        <http://id.loc.gov/authorities/names/n79021164> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Geographic> .
        <http://id.loc.gov/authorities/names/n79021164> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Siena (Italy)" .
        <http://id.loc.gov/authorities/names/n79021164-781> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Geographic> .
        <http://id.loc.gov/authorities/names/n79021164-781> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Siena (Italy)" .
        <http://id.loc.gov/authorities/names/n80000000> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Title> .
        <http://id.loc.gov/authorities/names/n80000000> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Some anonymous work" .
        """;

    [PostgresFact]
    public async Task Loc_names_load_with_headings_split_variants_dates_and_usable_links()
    {
        var result = await new LocNamesLoader(pg.Store).LoadAsync(NTriples.ReadText(LocSample), "test-sample");
        Assert.Equal(3, result.Records); // the title heading is left out, and so is the "-781" subdivision form of Siena (finding 23)
        Assert.Null(await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/names/n79021164-781"));
        var durer = (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/names/n79118011"))!;
        Assert.Equal("loc", durer.Source);
        Assert.Equal("Person", durer.Type);
        Assert.Equal("Dürer, Albrecht, 1471-1528", durer.Label);
        Assert.Contains("Dürer, Albrecht", durer.Labels);
        Assert.Contains("Durero, Alberto", durer.Labels);
        Assert.Equal(1471, durer.Lifespan!.BeginEarliest!.Value.Year);
        Assert.Equal(1528, durer.Lifespan.EndLatest!.Value.Year);
        Assert.Equal(["http://viaf.org/viaf/54146219", "http://www.wikidata.org/entity/Q5580"], durer.SameAs.OrderBy(x => x));
        Assert.Contains("sh85104291", durer.DataJson);
        // its source citations come with it, a source and its note one text, and read as a pull's "found in" would
        var cited = SourcePull.Read(durer)!;
        Assert.Equal(["His Underweysung der Messung, 1525: t.p. (Albrecht Dürer)", "Panofsky, E. The life and art of Albrecht Dürer, 1955"], cited.Facts.Select(f => f.Value));
        Assert.All(cited.Facts, f => Assert.Equal("Found in", f.Key));
        Assert.Equal("Group", (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/names/n50063091"))!.Type);
        Assert.Equal("Place", (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/names/n79021164"))!.Type);
        Assert.Null(await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/names/n80000000"));
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["durer, albrecht"], "loc", "Person"));
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["siena"], "loc", "Place")); // the qualifier drops out of the comparison key
    }

    // A sliver of the LC Subject Headings file in its MADS/RDF shapes (read from the 2026 export on 2026-10-19): a topic, a
    // subdivision, the complex heading made of the two with its component list, and a geographic heading with a broader one.
    private const string LcshSample = """
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Topic> .
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Authority> .
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Angiotensin II"@en .
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.loc.gov/mads/rdf/v1#isMemberOfMADSCollection> <http://id.loc.gov/authorities/subjects/collection_LCSHAuthorizedHeadings> .
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.loc.gov/mads/rdf/v1#isMemberOfMADSCollection> <http://id.loc.gov/authorities/subjects/collection_LCSH_General> .
        <http://id.loc.gov/authorities/subjects/sh00000074> <http://www.loc.gov/mads/rdf/v1#hasVariant> _:v1 .
        _:v1 <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Topic> .
        _:v1 <http://www.loc.gov/mads/rdf/v1#variantLabel> "Angiotensin 2"@en .
        <http://id.loc.gov/authorities/subjects/sh99002348> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Topic> .
        <http://id.loc.gov/authorities/subjects/sh99002348> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Antagonists"@en .
        <http://id.loc.gov/authorities/subjects/sh00000071> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#ComplexSubject> .
        <http://id.loc.gov/authorities/subjects/sh00000071> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Angiotensin II--Antagonists"@en .
        <http://id.loc.gov/authorities/subjects/sh00000071> <http://www.loc.gov/mads/rdf/v1#componentList> _:l1 .
        _:l1 <http://www.w3.org/1999/02/22-rdf-syntax-ns#first> <http://id.loc.gov/authorities/subjects/sh00000074> .
        _:l1 <http://www.w3.org/1999/02/22-rdf-syntax-ns#rest> _:l2 .
        _:l2 <http://www.w3.org/1999/02/22-rdf-syntax-ns#first> <http://id.loc.gov/authorities/subjects/sh99002348> .
        _:l2 <http://www.w3.org/1999/02/22-rdf-syntax-ns#rest> <http://www.w3.org/1999/02/22-rdf-syntax-ns#nil> .
        <http://id.loc.gov/authorities/subjects/sh85056664> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://www.loc.gov/mads/rdf/v1#Geographic> .
        <http://id.loc.gov/authorities/subjects/sh85056664> <http://www.loc.gov/mads/rdf/v1#authoritativeLabel> "Great Britain"@en .
        <http://id.loc.gov/authorities/subjects/sh85056664> <http://www.loc.gov/mads/rdf/v1#hasBroaderAuthority> <http://id.loc.gov/authorities/subjects/sh85045631> .
        <http://id.loc.gov/authorities/subjects/sh85056664> <http://www.w3.org/2004/02/skos/core#closeMatch> <http://vocab.getty.edu/tgn/7002445> .
        """;

    [PostgresFact]
    public async Task Lcsh_subjects_load_as_types_places_and_complex_headings_with_components()
    {
        var result = await new LocNamesLoader(pg.Store).LoadAsync(NTriples.ReadText(LcshSample), LocFile.Subjects, "test-sample");
        Assert.Equal(4, result.Records);
        var topic = (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/subjects/sh00000074"))!;
        Assert.Equal("lcsh", topic.Source);
        Assert.Equal("Type", topic.Type);
        Assert.Contains("Angiotensin 2", topic.Labels);
        Assert.Null(topic.Lifespan);
        Assert.Contains("\"collections\": [\"LCSHAuthorizedHeadings\", \"LCSH_General\"]", topic.DataJson); // the memberships by short name, sorted
        var complex = (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/subjects/sh00000071"))!;
        Assert.Equal("Angiotensin II--Antagonists", complex.Label);
        Assert.Contains("\"components\": [\"http://id.loc.gov/authorities/subjects/sh00000074\", \"http://id.loc.gov/authorities/subjects/sh99002348\"]", complex.DataJson); // jsonb spacing
        Assert.Contains("\"madsClass\": \"ComplexSubject\"", complex.DataJson);
        var gb = (await pg.Store.GetAuthorityAsync("http://id.loc.gov/authorities/subjects/sh85056664"))!;
        Assert.Equal("Place", gb.Type);
        Assert.Contains("sh85045631", gb.DataJson);
        Assert.Contains("http://vocab.getty.edu/tgn/7002445", gb.SameAs);
        Assert.Single(await pg.Store.FindAuthoritiesByLabelsAsync(["angiotensin ii"], "lcsh", "Type")); // its own index and source row
        Assert.Contains(await pg.Store.AuthoritySourcesAsync(), s => s.Source == "lcsh" && s.Records == 4);
    }

    [PostgresFact]
    public async Task A_compound_heading_is_held_whole_or_decided_as_its_parts()
    {
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var now = DateTimeOffset.UtcNow;
        static AuthorityRecord Lcsh(string id, string label, string type) => new($"http://id.loc.gov/authorities/subjects/{id}", "lcsh", label, [label], type, null, [], null, DateTimeOffset.UtcNow, "test");
        await pg.Store.PutAuthorityAsync(Lcsh("sh85096661", "Painting", "Type"));
        await pg.Store.PutAuthorityAsync(Lcsh("sh85018869", "Canada", "Place"));
        await pg.Store.PutAuthorityAsync(Lcsh("sh2001000001", "Art, Modern--20th century", "Type")); // a precoordinated heading LCSH holds whole
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/aat/300033618", "aat", "painting (visual works)", ["painting (visual works)", "Painting"], "Type", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/tgn/7005685", "tgn", "Canada", ["Canada"], "Place", null, [], "{\"parentString\":\"North and Central America, World\"}", now, "test"));
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "lcsh"), new LocalIndexSource(pg.Store, "aat"), new LocalIndexSource(pg.Store, "tgn")], ProjectManifest.PmcDefault.ToOptions());
        // a dated heading that is a concept whole ("World War, 1939-1945") is not a person with a lifespan (finding 80): LCSH's heading is
        // found by the whole string and the parser's reading is dropped; a dated name heading with no such record keeps its lifespan
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/subjects/sh85148273", "lcsh", "World War, 1939-1945", ["World War, 1939-1945", "Second World War"], "Type", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/aat/300247280", "aat", "world wars", ["world wars", "world war"], "Type", null, [], null, DateTimeOffset.UtcNow, "test"));
        var worldWar = await pg.Store.CollectAsync(ds, "keywords", "World War, 1939-1945");
        var worldWarEvaluation = await reconciler.EvaluateAsync(ds, worldWar);
        Assert.Null(worldWarEvaluation.Reading.Lifespan); Assert.Equal("World War, 1939-1945", worldWarEvaluation.Reading.Text);
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, worldWar));
        Assert.Contains((await pg.Store.ResolveAsync(ds, "keywords", "World War, 1939-1945"))!.Equivalents, q => q.Uri.EndsWith("sh85148273"));
        Assert.NotNull((await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "keywords", "Tuke, Henry Scott, 1858-1929"))).Reading.Lifespan);

        // the head context reads a dated name heading through the MARC profile and leaves a topical head alone
        var tuke = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Tuke, Henry Scott, 1858-1929"));
        Assert.Equal(EntityClass.Person, tuke.Classes[0]); Assert.Equal("Tuke, Henry Scott", tuke.Text); Assert.True(tuke.HasLifespan);
        var modern = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Art, Modern"));
        Assert.Equal(EntityClass.Type, modern.Classes[0]); Assert.Null(modern.Agent);
        // and, with the parser kept for dated strings only, an undated heading's parenthetical is still read as its qualifier (finding 13)
        var cornwall = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Cornwall (England : County)"));
        Assert.Equal("Cornwall", cornwall.Text); Assert.Equal("England", cornwall.Qualifier); Assert.Equal("Cornwall (England : County)", cornwall.Label);
        var oppe = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Oppé, A. P. (Adolf Paul), 1878-1957"));
        Assert.NotNull(oppe.Agent); Assert.Null(oppe.Qualifier); // a dated name goes through the parser, and its fuller form is not a qualifier
        // a split heading still names the record whose label is the whole heading (finding 19), and a qualified heading the string's
        // qualifier places is exact on its name (finding 20); one the qualifier does not place stays a lookalike
        var grandTours = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Grand tours (Education)"));
        var wholeHeading = Reconciler.Score(grandTours, [new Candidate("http://id.loc.gov/authorities/subjects/sh00002558", "lcsh", "Grand tours (Education)", EntityClass.Type, null, [], "local", 0.85, Placement: "Education")], 120)[0];
        Assert.Equal(1.0, wholeHeading.Candidate.NameScore); Assert.Equal(1.0, wholeHeading.Score); Assert.Contains("the whole heading", wholeHeading.Reason);
        var carltonHouse = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Carlton House (London)"));
        var carlton = Reconciler.Score(carltonHouse, [
            new Candidate("http://id.loc.gov/authorities/subjects/sh2008009002", "lcsh", "Carlton House (London, England)", EntityClass.Place, null, [], "local", 0.85, Placement: "London, England"),
            new Candidate("http://id.loc.gov/authorities/names/nr92026602", "loc", "Carlton House (New York, N.Y.)", EntityClass.Place, null, [], "local", 0.85, Placement: "New York, N.Y.")], 120);
        Assert.Equal(0.97, carlton[0].Candidate.NameScore); Assert.Equal(1.0, carlton[0].Score); Assert.Contains("the name exact once its parenthetical", carlton[0].Reason);
        Assert.Equal(0.85, carlton[1].Candidate.NameScore); Assert.True(carlton[1].Veto); // the qualifier places another candidate
        // another vocabulary's inexact record of the name beside the home vocabulary's one exact record is a lookalike, set aside, so
        // the home record is an exact-single (finding 21, the owner's policy); a store entity of ours is left as a rival
        var porcelain = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Porcelain"));
        var porcelainScored = Reconciler.Score(porcelain, [
            new Candidate("http://id.loc.gov/authorities/subjects/sh85104937", "lcsh", "Porcelain", EntityClass.Type, null, [], "local", 1.0),
            new Candidate("http://id.loc.gov/authorities/names/no2012015900", "loc", "Porcelain (Musical group)", EntityClass.Group, null, [], "local", 0.85),
            new Candidate("https://data.example.org/x/concept/abcd2345", "store", "Porcelain (Musical group)", EntityClass.Type, null, [], "store", 0.85, EntityId: "https://data.example.org/x/concept/abcd2345")], 120);
        Assert.True(porcelainScored[1].SetAside); Assert.Contains("lcsh Porcelain decides: not the exact name", porcelainScored[1].Reason);
        Assert.False(porcelainScored[2].SetAside);
        // the home vocabulary's own inexact heading is set aside too ("Drugs" beside "Medicine", through a variant)
        var medicine = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Medicine"));
        var medicineScored = Reconciler.Score(medicine, [
            new Candidate("http://id.loc.gov/authorities/subjects/sh85083064", "lcsh", "Medicine", EntityClass.Type, null, [], "local", 1.0),
            new Candidate("http://id.loc.gov/authorities/subjects/sh85039719", "lcsh", "Drugs", EntityClass.Type, null, [], "local", 0.85)], 120);
        Assert.True(medicineScored[1].SetAside);
        // another source's exact record of another class is set aside by the home's one exact record (finding 41): LoC's firm beside LCSH's topic
        var hutchinson = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Hutchinson"));
        var hutchinsonScored = Reconciler.Score(hutchinson, [
            new Candidate("http://id.loc.gov/authorities/subjects/sh00000001", "lcsh", "Hutchinson", EntityClass.Type, null, [], "local", 1.0),
            new Candidate("http://id.loc.gov/authorities/names/n86010548", "loc", "Hutchinson (Firm)", EntityClass.Group, null, [], "local", 0.97)], 120);
        Assert.True(hutchinsonScored[1].SetAside); Assert.Contains("a group of the name, not the type", hutchinsonScored[1].Reason);
        // an LCSH heading's parenthetical places it whatever its class (finding 47): LCSH's "Leeds Castle (England)", a topic, meets TGN's castle in Kent
        var leedsCastle = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords", "Leeds Castle (Kent)"));
        Assert.Equal("Kent", leedsCastle.Qualifier);
        Assert.Equal("England", LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/subjects/sh97002657", "lcsh", "Leeds Castle (England)", ["Leeds Castle (England)"], "Type", null, [], null, DateTimeOffset.UtcNow, "test"), leedsCastle, "local").Placement);
        // a record matched only through an acronym variant is a lookalike (finding 28): "SCOTS" for a cleanup team, against "Scots"
        var scots = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Scots"));
        var team = new AuthorityRecord("http://id.loc.gov/authorities/names/no2016167587", "loc", "Shoreline Cleanup Oversight Team", ["Shoreline Cleanup Oversight Team", "S.C.O.T. (Shoreline Cleanup Oversight Team)", "SCOTs"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"); // LoC's own labels, 2026-10-22
        Assert.Equal(0.85, LocalIndexSource.ToCandidate(team, scots, "local").NameScore);
        // a body's placement, checked against the string's qualifier, is only a LoC heading's "City, Country" parenthetical: ULAN's facet and
        // LoC's type qualifier are not places and veto nothing (finding 30); a dated heading names no place (finding 31)
        var fineArt = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Fine Art Society (London)"));
        Assert.Equal("London", fineArt.Qualifier);
        Assert.Null(LocalIndexSource.ToCandidate(new AuthorityRecord("http://vocab.getty.edu/ulan/500301768", "ulan", "Fine Art Society", ["Fine Art Society"], "Group", null, [], "{\"parentString\":\"Corporate Bodies\"}", DateTimeOffset.UtcNow, "test"), fineArt, "local").Placement);
        Assert.Null(LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/names/n50029325", "loc", "Fine Art Society (Gallery)", ["Fine Art Society (Gallery)"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"), fineArt, "local").Placement);
        Assert.Equal("London, England", LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/names/n50029326", "loc", "Tate Gallery (London, England)", ["Tate Gallery (London, England)"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"), fineArt, "local").Placement);
        var gilbert = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Gilbert, 1943-"));
        Assert.True(gilbert.HasLifespan);
        var river = Reconciler.Score(gilbert, [new Candidate("http://vocab.getty.edu/tgn/1096952", "tgn", "Gilbert River", EntityClass.Place, null, [], "local", 1.0, Placement: "Queensland, Australia, Oceania, World")], 120)[0];
        Assert.True(river.Veto); Assert.Contains("a dated heading names a person or body", river.Reason);
        // a body's record is exact for the firm's name without its suffix or type qualifier (findings 37, 39); a person's record is not
        var rowman = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Rowman and Littlefield"));
        Assert.Equal(0.97, LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/names/n50068390", "loc", "Rowman and Littlefield, Inc.", ["Rowman and Littlefield, Inc."], "Group", null, [], null, DateTimeOffset.UtcNow, "test"), rowman, "local").NameScore);
        var clarkArt = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Clark Art Ltd"));
        Assert.True(LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/names/n94033176", "loc", "Clark, Art", ["Clark, Art"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"), clarkArt, "local").NameScore < 0.97);
        // a body's LoC parenthetical that is not a type of body places it (finding 58): the Hunterian is in Glasgow
        var hunterian = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "Hunterian Art Gallery (Glasgow)"));
        var hunterianLoc = LocalIndexSource.ToCandidate(new AuthorityRecord("http://id.loc.gov/authorities/names/n85277383", "loc", "Hunterian Art Gallery (University of Glasgow)", ["Hunterian Art Gallery (University of Glasgow)"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"), hunterian, "local");
        Assert.Equal("University of Glasgow", hunterianLoc.Placement);
        var hunterianScored = Reconciler.Score(hunterian, [hunterianLoc], 120)[0];
        Assert.True(hunterianScored.QualifierAgrees); Assert.Equal(0.97, hunterianScored.Candidate.NameScore); // placed, and exact on its name (finding 20)
        // a ULAN label's own place parenthetical places the body when the string has a qualifier (finding 70): Hampton Court the palace is not in Herefordshire
        var hamptonCourt = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords", "Hampton Court (Herefordshire)"));
        var palace = LocalIndexSource.ToCandidate(new AuthorityRecord("http://vocab.getty.edu/ulan/500221967", "ulan", "Hampton Court (Richmond upon Thames, London, England)", ["Hampton Court (Richmond upon Thames, London, England)"], "Group", null, [], "{\"parentString\":\"Corporate Bodies\"}", DateTimeOffset.UtcNow, "test"), hamptonCourt, "local");
        Assert.Equal("Richmond upon Thames, London, England", palace.Placement);
        var riba = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:head", "RIBA"));
        var institute = new AuthorityRecord("http://id.loc.gov/authorities/names/n79063909", "loc", "Royal Institute of British Architects", ["Royal Institute of British Architects", "RIBA"], "Group", null, [], null, DateTimeOffset.UtcNow, "test");
        Assert.Equal(1.0, LocalIndexSource.ToCandidate(institute, riba, "local").NameScore); // the string is the acronym itself
        Assert.Equal(1, Reconciler.Groups(porcelainScored.Take(2).ToList()).Count(g => g.Members.Any(m => !m.SetAside)));
        // a bare common noun in a subject field names the idea: AAT's "peers (aristocrats)" against TGN's hamlets alone (finding 63, the
        // owner's policy); a nation of the name is another matter
        var peers = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:sub", "Peers"));
        var peersScored = Reconciler.Score(peers, [
            new Candidate("http://vocab.getty.edu/aat/300457669", "aat", "peers (aristocrats)", EntityClass.Type, null, [], "local", 1.0),
            new Candidate("http://vocab.getty.edu/tgn/1013266", "tgn", "Peers", EntityClass.Place, null, [], "local", 1.0, Placement: "Alberta, Canada, North and Central America, World", PlaceType: "inhabited places"),
            new Candidate("http://vocab.getty.edu/tgn/2060065", "tgn", "Peers", EntityClass.Place, null, [], "local", 1.0, Placement: "Missouri, United States, North and Central America, World", PlaceType: "inhabited places"),
            new Candidate("http://id.loc.gov/authorities/names/no2006042451", "loc", "Peers (Musical group)", EntityClass.Group, null, [], "local", 0.85)], 120); // a lookalike of another source does not stop the rule
        Assert.False(peersScored[0].SetAside); Assert.True(peersScored[1].SetAside); Assert.True(peersScored[2].SetAside); Assert.Contains("a place of the name, not the idea", peersScored[1].Reason);
        Assert.Equal(1, Reconciler.Groups(peersScored).Count(g => g.Members.Any(m => !m.SetAside) && g.Score >= 0.9));
        var turkey = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords:sub", "Turkey"));
        var turkeyScored = Reconciler.Score(turkey, [
            new Candidate("http://vocab.getty.edu/aat/300250423", "aat", "turkeys (birds)", EntityClass.Type, null, [], "local", 1.0),
            new Candidate("http://vocab.getty.edu/tgn/1000144", "tgn", "Turkey", EntityClass.Place, null, [], "local", 1.0, Placement: "Asia, World", PlaceType: "nations")], 120);
        Assert.False(turkeyScored[1].SetAside);
        // for a concept, a rival below acceptance score is a lookalike (finding 48, the owner's policy): AAT's exact "Decorated Style"
        // beside LCSH's "Architecture, Gothic--Decorated style" at 0.85 is an exact-single
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/aat/300020799", "aat", "Decorated Style", ["Decorated Style", "Decorated style"], "Type", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(Lcsh("sh95003278", "Architecture, Gothic--Decorated style", "Type") with { Labels = ["Architecture, Gothic--Decorated style", "Decorated style (Gothic architecture)"] });
        var decorated = await pg.Store.CollectAsync(ds, "keywords:sub", "Decorated style");
        var decoratedEvaluation = await reconciler.EvaluateAsync(ds, decorated);
        Assert.Equal(Outcome.Accepted, decoratedEvaluation.Outcome); Assert.Equal(DecisionMethod.ExactSingle, decoratedEvaluation.AcceptedMethod);
        Assert.True(decoratedEvaluation.Groups.Count >= 2, EvaluationText.Narrate(decoratedEvaluation, candidates: true)); // the lookalike was there
        // a body outvoted when the qualifier places the winner (finding 60, the owner's policy): TGN's National Maritime Museum in
        // Greenwich with LoC's heading placed through it, against ULAN's three unplaced records of the museum
        var bodies = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "tgn"), new LocalIndexSource(pg.Store, "loc"), new LocalIndexSource(pg.Store, "ulan")], ProjectManifest.PmcDefault.ToOptions());
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/tgn/1100813", "tgn", "National Maritime Museum", ["National Maritime Museum"], "Place", null, [], "{\"parentString\":\"Greenwich, Greenwich, London, Greater London, England, United Kingdom, Europe, World\"}", now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n80126325", "loc", "National Maritime Museum (Great Britain)", ["National Maritime Museum (Great Britain)", "National Maritime Museum (London, England)"], "Group", null, [], null, now, "test"));
        foreach (var id in new[] { "500262910", "500307460", "500309238" })
            await pg.Store.PutAuthorityAsync(new AuthorityRecord($"http://vocab.getty.edu/ulan/{id}", "ulan", "National Maritime Museum", ["National Maritime Museum"], "Group", null, [], "{\"parentString\":\"Corporate Bodies\"}", now, "test"));
        var maritime = await pg.Store.CollectAsync(ds, "keywords:head", "National Maritime Museum (London)");
        var maritimeEvaluation = await bodies.EvaluateAsync(ds, maritime);
        Assert.Equal(Outcome.Accepted, maritimeEvaluation.Outcome); Assert.Equal(DecisionMethod.Vote, maritimeEvaluation.AcceptedMethod);
        Assert.Contains(maritimeEvaluation.Groups.SelectMany(g => g.Members), m => m.Reason.Contains("outvoted by a group of 2 sources"));
        Assert.Contains(maritimeEvaluation.Accepted!.Uris, u => u.EndsWith("1100813")); Assert.Contains(maritimeEvaluation.Accepted.Uris, u => u.EndsWith("n80126325"));
        // and so LCSH's one placed heading carries the string as a single
        await pg.Store.PutAuthorityAsync(Lcsh("sh85078154", "Loire River (France)", "Place"));
        var loire = await pg.Store.CollectAsync(ds, "keywords:head", "Loire River (France)");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, loire));
        Assert.Equal(DecisionMethod.Single, (await pg.Store.DecisionForAsync(loire.Id))!.Method);

        var reuss = reconciler.Read(await pg.Store.CollectAsync(ds, "keywords", "Reuss, Albert, 1889-1975")); // a dated name heading whole, read through the MARC profile (finding 46)
        Assert.True(reuss.HasLifespan); Assert.Equal("Reuss, Albert", reuss.Text); Assert.Equal(EntityClass.Person, reuss.Classes[0]);
        var heading = await pg.Store.CollectAsync(ds, "keywords", "Painting--Canada", "{\"legacyUnreconciled\":\"unrec_abcd2345\"}");
        var e = await reconciler.ReconcileOneDetailedAsync(ds, heading);
        Assert.Equal(Outcome.Decomposed, e.Outcome);
        var decision = (await pg.Store.DecisionForAsync(heading.Id))!;
        Assert.Equal(DecisionMethod.Composite, decision.Method);
        // the verbose narration: the heading, then its parts indented, with the candidates when asked
        var narrated = EvaluationText.Narrate(e, candidates: true);
        Assert.StartsWith("[keywords] Painting--Canada -> composite (2 parts, 2 new)", narrated);
        Assert.Contains("  [keywords:head] Painting -> accepted", narrated);
        Assert.Contains("  [keywords:sub] Canada -> accepted", narrated);
        Assert.Contains("     1.00 tgn    Canada  <http://vocab.getty.edu/tgn/7005685>  name 1.00", narrated);
        var prefixed = EvaluationText.Narrate(e, prefix: "7/46299 "); // the tool's progress prefix, on the string's line only; parts indented under it
        Assert.StartsWith("7/46299 [keywords] Painting--Canada", prefixed);
        Assert.Contains("          [keywords:head] Painting ->", prefixed);
        Assert.Equal(scheme.Uri(EntityClass.Type, "unrec_abcd2345"), decision.EntityId); // the heading's concept keeps the identifier LUX holds (the owner's decision 2026-10-21)
        var concept = (await pg.Store.GetEntityAsync(decision.EntityId!))!;
        Assert.Equal(EntityClass.Type, concept.Class); Assert.Equal("Painting--Canada", concept.Label);
        var parts = await pg.Store.PartsAsync(heading.Id);
        Assert.Equal(["keywords:head", "keywords:sub"], parts.Select(p => p.Context).ToArray());
        Assert.Equal(["Painting", "Canada"], parts.Select(p => p.Raw).ToArray());
        // the head: LCSH is the home vocabulary, AAT's exact term travels with it as an equivalent
        var painting = (await pg.Store.ResolveAsync(ds, "keywords:head", "Painting"))!;
        Assert.Equal(DecisionMethod.Vote, (await pg.Store.DecisionForAsync(parts[0].Id))!.Method);
        Assert.Equal(["http://id.loc.gov/authorities/subjects/sh85096661", "http://vocab.getty.edu/aat/300033618"], painting.Equivalents.Select(q => q.Uri).OrderBy(x => x, StringComparer.Ordinal));
        // the subdivision: a place, LCSH's geographic heading carrying TGN's
        var canada = (await pg.Store.ResolveAsync(ds, "keywords:sub", "Canada"))!;
        Assert.Equal(EntityClass.Place, canada.Class);
        Assert.Contains(canada.Equivalents, q => q.Uri.EndsWith("7005685"));
        // a heading LCSH holds whole is accepted whole, not decomposed
        var whole = await pg.Store.CollectAsync(ds, "keywords", "Art, Modern--20th century");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, whole));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(whole.Id))!.Method);
        Assert.Empty(await pg.Store.PartsAsync(whole.Id));
        // a second heading sharing the head reconciles only its new subdivision, and the run report counts compounds apart from lists
        var again = await reconciler.ReconcileOneDetailedAsync(ds, await pg.Store.CollectAsync(ds, "keywords", "Painting--Exhibitions"));
        Assert.Equal(Outcome.Decomposed, again.Outcome);
        Assert.Single(again.Parts!);
        Assert.Equal(Outcome.Minted, again.Parts![0].Outcome);
        Assert.Equal(0, (await reconciler.RunAsync(ds)).Compounds);
        // a part string that already exists as a row (it outlived an undo) and follows its parent in the undecided list is decided
        // once, by the parent, and passed over when the run reaches it: not decided a second time and counted twice
        var sculptures = await pg.Store.CollectAsync(ds, "keywords", "Sculpture--Canada");
        var sculpture = await pg.Store.CollectAsync(ds, "keywords:head", "Sculpture", count: false);
        var report = await reconciler.RunAsync(ds);
        Assert.Equal(1, report.Compounds); Assert.Equal(1, report.Parts); Assert.Equal(1, report.DecidedEarlier); Assert.Equal(2, report.Considered);
        Assert.Equal(DecisionMethod.Composite, (await pg.Store.DecisionForAsync(sculptures.Id))!.Method);
        Assert.Equal(DecisionMethod.Minted, (await pg.Store.DecisionForAsync(sculpture.Id))!.Method);
        Assert.Null(await pg.Store.RevertDecisionAsync(sculpture.Id)); // one decision only: nothing superseded stands behind it
        Assert.Equal(DecisionMethod.Minted, (await pg.Store.DecisionForAsync(sculpture.Id))!.Method);   // and it is left standing: a string is never without a decision
        // another vocabulary's two exact terms, set aside by the home rule, are not namesakes: the one LCSH record is an exact-single
        await pg.Store.PutAuthorityAsync(Lcsh("sh00005674", "Evaluation", "Type"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/aat/300027474", "aat", "appraisals (financial records)", ["appraisals (financial records)", "evaluation"], "Type", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/aat/300379340", "aat", "evaluation (assessment)", ["evaluation (assessment)", "evaluation"], "Type", null, [], null, now, "test"));
        var evaluation = await pg.Store.CollectAsync(ds, "keywords:sub", "Evaluation");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, evaluation));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(evaluation.Id))!.Method);
    }

    [PostgresFact]
    public async Task A_list_string_is_decided_as_its_parts()
    {
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        static AuthorityRecord Tgn(string id, string label, string parent) => new($"http://vocab.getty.edu/tgn/{id}", "tgn", label, [label], "Place", null, [], $"{{\"parentString\":\"{parent}\"}}", DateTimeOffset.UtcNow, "test");
        await pg.Store.PutAuthorityAsync(Tgn("7011781", "Hammersmith", "London, Greater London, England, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000005", "Lampeter", "Ceredigion, Wales, United Kingdom, Europe, World"));
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "tgn")], ProjectManifest.PmcDefault.ToOptions());

        var list = await pg.Store.CollectAsync(ds, "place", "Hammersmith, London; Lampeter");
        var e = await reconciler.ReconcileOneDetailedAsync(ds, list);
        Assert.Equal(Outcome.Decomposed, e.Outcome);
        Assert.Equal(DecisionMethod.List, (await pg.Store.DecisionForAsync(list.Id))!.Method);
        var parts = await pg.Store.PartsAsync(list.Id);
        Assert.Equal(["Hammersmith, London", "Lampeter"], parts.Select(p => p.Raw).ToArray());
        Assert.Equal(2, e.Parts!.Count);
        Assert.Equal(Outcome.Accepted, e.Parts[0].Outcome); // placed by its qualifier, one source
        Assert.Equal(Outcome.Accepted, e.Parts[1].Outcome); // a one-word place is whole: the exact-single policy's two-word rule is for people and bodies
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(parts[1].Id))!.Method);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Lampeter"))!.Equivalents, q => q.Uri.EndsWith("7000005"));
        // a second list naming Lampeter shares the part string, already decided, and reconciles only the new one
        var again = await reconciler.ReconcileOneDetailedAsync(ds, await pg.Store.CollectAsync(ds, "place", "Lampeter; Moggerhanger"));
        Assert.Equal(Outcome.Decomposed, again.Outcome);
        Assert.Single(again.Parts!);
        Assert.Equal(Outcome.Minted, again.Parts![0].Outcome);
        Assert.Equal(2, (await pg.Store.ParentsAsync(parts[1].Id)).Count);
        Assert.Equal(1, (await pg.Store.CollectAsync(ds, "place", "Lampeter", ct: default, count: false)).Occurrences); // parts are not occurrences
        // a run counts the list and its new parts
        var report = await reconciler.RunAsync(ds);
        Assert.Equal(0, report.Lists); // both lists were decided above
        Assert.Equal(Verdict.Decomposed, ShadowRun.Judge(null, e));
    }

    [PostgresFact]
    public async Task Qualified_places_are_placed_by_tgn_parent_strings()
    {
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        static AuthorityRecord Tgn(string id, string label, string parent, string? placeType = null) => new($"http://vocab.getty.edu/tgn/{id}", "tgn", label, [label], "Place", null, [],
            placeType is null ? $"{{\"parentString\":\"{parent}\"}}" : $"{{\"parentString\":\"{parent}\",\"placeType\":\"http://vocab.getty.edu/aat/{placeType}\"}}", DateTimeOffset.UtcNow, "test");
        await pg.Store.PutAuthorityAsync(Tgn("7011781", "Hammersmith", "London, Greater London, England, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000001", "Heaton", "Bradford, West Yorkshire, England, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000002", "Heaton", "Newcastle upon Tyne, Tyne and Wear, England, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000003", "Princeton", "Mercer, New Jersey, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000004", "Princeton", "Gibson, Indiana, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn("1030371", "Princes Risborough", "Buckinghamshire, England, United Kingdom, Europe, World"));
        const string risboroughLoc = "http://id.loc.gov/authorities/names/n82118681";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(risboroughLoc, "loc", "Princes Risborough (England)", ["Princes Risborough (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        // a place the earlier system identified by its LoC heading, as the imported PMC places are
        var legacy = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "Princes Risborough (England)", ["Princes Risborough (England)", "Princes Risborough"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(legacy.Id, new Equivalent(risboroughLoc, "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "tgn"), new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());

        var hammersmith = await pg.Store.CollectAsync(ds, "place", "Hammersmith, London");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, hammersmith)); // one source, name exact, qualifier placed
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Hammersmith, London"))!.Equivalents, q => q.Uri.EndsWith("7011781"));
        Assert.Equal(DecisionMethod.Single, (await pg.Store.DecisionForAsync(hammersmith.Id))!.Method); // carried by the qualifier alone: recorded as such
        // the coarser LoC placement is the same village: the legacy entity is matched and gains the TGN id, and two sources make it a vote
        var risborough = await pg.Store.CollectAsync(ds, "place", "Princes Risborough, Buckinghamshire");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, risborough));
        var resolved = (await pg.Store.ResolveAsync(ds, "place", "Princes Risborough, Buckinghamshire"))!;
        Assert.Equal(legacy.Id, resolved.Id);
        Assert.Contains(resolved.Equivalents, q => q.Uri.EndsWith("1030371"));
        Assert.Equal(DecisionMethod.Vote, (await pg.Store.DecisionForAsync(risborough.Id))!.Method);
        // the TGN level preference: the qualifier "N.Y." places TGN's county (Manhattan) and TGN's city alike, both in New York, and
        // LoC's "New York (N.Y.)" sits inside both; the heading has no type word, so it is the inhabited place, and the city's two
        // sources outvote the county
        static AuthorityRecord Aat(string id, string label) => new($"http://vocab.getty.edu/aat/{id}", "aat", label, [label], "Type", null, [], null, DateTimeOffset.UtcNow, "test");
        await pg.Store.PutAuthorityAsync(Aat("300008347", "inhabited places")); await pg.Store.PutAuthorityAsync(Aat("300000776", "states")); await pg.Store.PutAuthorityAsync(Aat("300000771", "counties")); await pg.Store.PutAuthorityAsync(Aat("300128207", "nations"));
        await pg.Store.PutAuthorityAsync(Tgn("7007567", "New York", "New York, United States, North and Central America, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("1002715", "New York", "New York, United States, North and Central America, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79007751", "loc", "New York (N.Y.)", ["New York (N.Y.)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        // and the project's one bare "New York", aligned with a VIAF id only, joins the city, the one of the two anchors the heading joined
        var bareNewYork = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "New York", ["New York"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(bareNewYork.Id, new Equivalent("http://viaf.org/viaf/123456789", "viaf", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var newYork = await pg.Store.CollectAsync(ds, "place", "New York, N.Y.");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, newYork));
        var newYorkEvidence = (await pg.Store.DecisionForAsync(newYork.Id))!.EvidenceJson!;
        Assert.Contains("the inhabited place among 2", newYorkEvidence); Assert.Contains("the one of 2 a heading joined", newYorkEvidence);
        var newYorkEntity = (await pg.Store.ResolveAsync(ds, "place", "New York, N.Y."))!;
        Assert.Equal(bareNewYork.Id, newYorkEntity.Id); Assert.Contains(newYorkEntity.Equivalents, q => q.Uri.EndsWith("1002715"));
        // a type word names the level: "Cornwall (England : County)" is the county, not the hamlet, both in England
        await pg.Store.PutAuthorityAsync(Tgn("7008116", "Cornwall", "England, United Kingdom, Europe, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("1014693", "Cornwall", "Devon, England, United Kingdom, Europe, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n80106711", "loc", "Cornwall (England : County)", ["Cornwall (England : County)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        // the project's own entity labelled from the heading is placed through TGN's county and joined to it; it and the county are one
        // holder for LoC's heading, not two, so the heading joins them by its level
        var cornwallLegacy = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "Cornwall (England : County)", ["Cornwall (England : County)", "Cornwall"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(cornwallLegacy.Id, new Equivalent("http://viaf.org/viaf/987654321", "viaf", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        // and Ontario's Cornwall with its own LoC heading placed through makes a second two-source group: a tie, which the project's own
        // aligned entity breaks (finding 35, the owner's policy)
        await pg.Store.PutAuthorityAsync(Tgn("2016737", "Cornwall", "Ontario, Canada, North and Central America, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n81086426", "loc", "Cornwall (Ont.)", ["Cornwall (Ont.)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var cornwall = await pg.Store.CollectAsync(ds, "place", "Cornwall");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, cornwall));
        var cornwallEvidence = (await pg.Store.DecisionForAsync(cornwall.Id))!.EvidenceJson!;
        Assert.Contains("the county or district among", cornwallEvidence); Assert.Contains("the project's own aligned entity breaks the tie", cornwallEvidence);
        var cornwallEntity = (await pg.Store.ResolveAsync(ds, "place", "Cornwall"))!;
        Assert.Equal(cornwallLegacy.Id, cornwallEntity.Id); Assert.Contains(cornwallEntity.Equivalents, q => q.Uri.EndsWith("7008116")); Assert.Contains(cornwallEntity.Equivalents, q => q.Uri.EndsWith("n80106711"));
        // an unqualified LoC heading is the nation among TGN namesakes of differing level
        await pg.Store.PutAuthorityAsync(Tgn("1000111", "Zhongguo", "Asia, World", "300128207") with { Labels = ["Zhongguo", "China"] });
        await pg.Store.PutAuthorityAsync(Tgn("1017189", "China", "Nuevo León, Mexico, North and Central America, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79091151", "loc", "China", ["China"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal("Norfolk", reconciler.Read(await pg.Store.CollectAsync(ds, "place", "Norfolk?")).Text); // the cataloguer's doubt is not part of the name (finding 36)
        // at acceptance score a two-source group outranks one source's higher-scoring record (finding 50): TGN's Waihou through its variant
        // "Thames River" at 1.00, against TGN's Thames with LoC's heading placed through at 0.97
        await pg.Store.PutAuthorityAsync(Tgn("1131576", "Waihou", "Waikato, New Zealand, Oceania, World", "300008707") with { Labels = ["Waihou", "Thames River"] });
        await pg.Store.PutAuthorityAsync(Tgn("7011913", "Thames", "England, United Kingdom, Europe, World", "300008707") with { Labels = ["Thames", "Thames, River"] });
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n80000901", "loc", "Thames River (England)", ["Thames River (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var thames = await pg.Store.CollectAsync(ds, "place", "Thames River");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, thames));
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Thames River"))!.Equivalents, q => q.Uri.EndsWith("7011913"));
        // no holder at the heading's level: the holder whose own name the heading is (finding 49): "Cumbria (England)" among TGN's Cumbria
        // and Westmorland, both counties, the latter answering through a variant
        await pg.Store.PutAuthorityAsync(Tgn("7008117", "Cumbria", "England, United Kingdom, Europe, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("5000223", "Westmorland", "England, United Kingdom, Europe, World", "300000771") with { Labels = ["Westmorland", "Cumbria"] });
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n50000578", "loc", "Cumbria (England)", ["Cumbria (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var cumbria = await pg.Store.CollectAsync(ds, "place", "Cumbria");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, cumbria));
        Assert.Contains("whose own name it is among 2", (await pg.Store.DecisionForAsync(cumbria.Id))!.EvidenceJson);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Cumbria"))!.Equivalents, q => q.Uri.EndsWith("7008117"));
        // a qualifier's ancestors from TGN (finding 56): "Yorkshire" is a county in England and TGN has one such, so LoC's coarser
        // "Fountains Hall (England)" is placed by "Fountains Hall (Yorkshire)"; a town's name brings nothing
        await pg.Store.PutAuthorityAsync(Tgn("7008171", "Yorkshire", "England, United Kingdom, Europe, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("2073379", "Yorkshire", "Cattaraugus, New York, United States, North and Central America, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n2005005459", "loc", "Fountains Hall (England)", ["Fountains Hall (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        // a county name TGN knows in several countries ("Essex") resolves by the project's home place (finding 71; the PMC manifest says
        // United Kingdom), so "Audley End (Essex)" is placed by LoC's coarser "(England)"
        await pg.Store.PutAuthorityAsync(Tgn("7008124", "Essex", "England, United Kingdom, Europe, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("2001906", "Essex", "Massachusetts, United States, North and Central America, World", "300000771"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n95001920", "loc", "Audley End (England)", ["Audley End (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var audley = await pg.Store.CollectAsync(ds, "place", "Audley End (Essex)");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, audley));
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Audley End (Essex)"))!.Equivalents, q => q.Uri.EndsWith("n95001920"));
        // the qualifier may be TGN's variant of the county ("Devonshire" for "Devon") and may come after a town ("Exmouth, Devonshire"):
        // the segments are tried in turn and the preferred name leads the ancestors, so LoC's "(Arlington, Devon, England)" and "(England)"
        // both agree (finding 77, 2026-10-23: decision 16's count query, 25 LCSH and 13 LoC headings of this shape)
        await pg.Store.PutAuthorityAsync(Tgn("7008111", "Devon", "England, United Kingdom, Europe, World", "300000771") with { Labels = ["Devon", "Devonshire"] });
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n2008000001", "loc", "Arlington Court (Arlington, Devon, England)", ["Arlington Court (Arlington, Devon, England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n2008000002", "loc", "Buckland Abbey (England)", ["Buckland Abbey (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var arlington = await pg.Store.CollectAsync(ds, "place", "Arlington Court (Arlington, Devonshire)");
        Assert.Equal("Devon, England, United Kingdom, Europe, World", (await reconciler.EvaluateAsync(ds, arlington)).Reading.QualifierAncestors);
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, arlington));
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Arlington Court (Arlington, Devonshire)"))!.Equivalents, q => q.Uri.EndsWith("n2008000001"));
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "place", "Buckland Abbey (Devonshire)")));
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Buckland Abbey (Devonshire)"))!.Equivalents, q => q.Uri.EndsWith("n2008000002"));
        var fountains = await pg.Store.CollectAsync(ds, "place", "Fountains Hall (Yorkshire)");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, fountains));
        Assert.Equal(DecisionMethod.Single, (await pg.Store.DecisionForAsync(fountains.Id))!.Method);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Fountains Hall (Yorkshire)"))!.Equivalents, q => q.Uri.EndsWith("n2005005459"));
        // the cataloguer's doubt and brackets are not the name or the qualifier (finding 59)
        Assert.Equal("Buckinghamshire", reconciler.Read(await pg.Store.CollectAsync(ds, "place", "Cuddington, Buckinghamshire?")).Qualifier);
        Assert.Equal("Warwick", reconciler.Read(await pg.Store.CollectAsync(ds, "place", "[Warwick]")).Text);
        // two inhabited places of the name under "(England)": the one that gives its name to the division above it (finding 61)
        await pg.Store.PutAuthorityAsync(Tgn("7011393", "Portsmouth", "Portsmouth, England, United Kingdom, Europe, World", "300008347"));
        await pg.Store.PutAuthorityAsync(Tgn("7026526", "Portsmouth", "England, United Kingdom, Europe, World", "300000771"));
        await pg.Store.PutAuthorityAsync(Tgn("7459578", "Portsmouth", "Calderdale, West Yorkshire, England, United Kingdom, Europe, World", "300008347"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79043947", "loc", "Portsmouth (England)", ["Portsmouth (England)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var portsmouth = await pg.Store.CollectAsync(ds, "place", "Portsmouth (England)");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, portsmouth));
        Assert.Contains("names the division above it", (await pg.Store.DecisionForAsync(portsmouth.Id))!.EvidenceJson);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Portsmouth (England)"))!.Equivalents, q => q.Uri.EndsWith("7011393"));
        var china = await pg.Store.CollectAsync(ds, "place", "China");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, china));
        Assert.Contains("an unqualified heading: the nation among 2", (await pg.Store.DecisionForAsync(china.Id))!.EvidenceJson);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "China"))!.Equivalents, q => q.Uri.EndsWith("1000111"));
        var heaton = await pg.Store.CollectAsync(ds, "place", "Heaton, Bradford");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, heaton)); // the Newcastle namesake is vetoed by the qualifier
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Heaton, Bradford"))!.Equivalents, q => q.Uri.EndsWith("7000001"));
        var princeton = await pg.Store.CollectAsync(ds, "place", "Princeton, N.J.");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, princeton)); // "N.J." is New Jersey: the Indiana namesake is vetoed
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Princeton, N.J."))!.Equivalents, q => q.Uri.EndsWith("7000003"));
        // outvoted rivals (the owner's policy): a bare "Aberdeen" meets three TGN namesakes, and LoC's one "Aberdeen (Scotland)" joins the
        // Scottish one by placement; for a place the two-source group beats the single-source rivals, which the evidence marks outvoted
        await pg.Store.PutAuthorityAsync(Tgn("7000010", "Aberdeen", "Aberdeen City, Scotland, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000011", "Aberdeen", "Grays Harbor, Washington, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(Tgn("7000012", "Aberdeen", "Brown, South Dakota, United States, North and Central America, World"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79000010", "loc", "Aberdeen (Scotland)", ["Aberdeen (Scotland)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        var aberdeen = await pg.Store.CollectAsync(ds, "place", "Aberdeen");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, aberdeen));
        var aberdeenDecision = (await pg.Store.DecisionForAsync(aberdeen.Id))!;
        Assert.Equal(DecisionMethod.Vote, aberdeenDecision.Method); Assert.Contains("outvoted by a group of 2 sources", aberdeenDecision.EvidenceJson);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Aberdeen"))!.Equivalents, q => q.Uri.EndsWith("7000010"));
        // not over one of the project's own aligned entities of the name: two aligned Dundees in the store (so neither answers silently),
        // one of them identified with TGN's Dundee in New York; the Scottish two-source group does not outvote it, and the desk decides
        var dundeeNy = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "Dundee", ["Dundee"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(dundeeNy.Id, new Equivalent("http://vocab.getty.edu/tgn/7000014", "tgn", DecisionMethod.Human, 1, DateTimeOffset.UtcNow));
        await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "Dundee", ["Dundee"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.PutAuthorityAsync(Tgn("7000013", "Dundee", "Dundee City, Scotland, United Kingdom, Europe, World"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79000013", "loc", "Dundee (Scotland)", ["Dundee (Scotland)"], "Place", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(Tgn("7000014", "Dundee", "Yates, New York, United States, North and Central America, World"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "place", "Dundee")));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "place", "Heaton"))); // no qualifier, two namesakes: the aligned Bradford entity does not answer silently
        Assert.Equal("Heaton, Bradford", (await pg.Store.ResolveAsync(ds, "place", "Heaton, Bradford"))!.Label);
        Assert.Equal(Outcome.MatchedStore, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "place", "Heaton, Bradford, Yorkshire"))); // the same place again, by its qualifier
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "place", "Heaton, Newcastle"))); // the other one, past the aligned Bradford entity
        Assert.Contains((await pg.Store.ResolveAsync(ds, "place", "Heaton, Newcastle"))!.Equivalents, q => q.Uri.EndsWith("7000002"));
        // a minted qualified place keeps its qualifier in the label, so it does not become a bare name that captures namesakes
        var minted = await pg.Store.CollectAsync(ds, "place", "Moggerhanger, Bedfordshire");
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, minted));
        Assert.Equal("Moggerhanger, Bedfordshire", (await pg.Store.ResolveAsync(ds, "place", "Moggerhanger, Bedfordshire"))!.Label);
        // a string the earlier pipeline gave an unreconciled identifier (kept by the import in its parsed JSON) is minted under that
        // identifier, so the record LUX already holds is updated by the re-export (the owner's decision 2026-10-21); the same
        // placeholder on a second string reuses the entity, and a malformed one is ignored
        var placeholder = await pg.Store.CollectAsync(ds, "place", "Wyck Rissington, Gloucestershire", "{\"legacyUnreconciled\":\"unrec_zzzz9999\"}");
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, placeholder));
        Assert.Equal(scheme.Uri(EntityClass.Place, "unrec_zzzz9999"), (await pg.Store.ResolveAsync(ds, "place", "Wyck Rissington, Gloucestershire"))!.Id);
        var placeholderAgain = await pg.Store.CollectAsync(ds, "place", "Wyck Rissington, Glos.", "{\"legacyUnreconciled\":\"unrec_zzzz9999\"}");
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, placeholderAgain));
        Assert.Equal(scheme.Uri(EntityClass.Place, "unrec_zzzz9999"), (await pg.Store.ResolveAsync(ds, "place", "Wyck Rissington, Glos."))!.Id);
        Assert.Null(Reconciler.LegacyIdentifier(placeholder with { ParsedJson = "{\"legacyUnreconciled\":\"a/b c\"}" }));
        // a legacy identifier that names an aligned entity (the earlier pipeline's tentative mapping) is not reused for a minted string (finding 29)
        var tentative = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "Rissington Parva", ["Rissington Parva"], Status: EntityStatus.Aligned, Id: scheme.Uri(EntityClass.Place, "abcd3456")), scheme); // the old pipeline's guess, under another name
        await pg.Store.AddEquivalentAsync(tentative.Id, new Equivalent("http://vocab.getty.edu/tgn/7000099", "tgn", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var guessed = await pg.Store.CollectAsync(ds, "place", "Little Rissington, Glos.", "{\"legacyUnreconciled\":\"abcd3456\"}");
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, guessed));
        Assert.NotEqual(tentative.Id, (await pg.Store.ResolveAsync(ds, "place", "Little Rissington, Glos."))!.Id);
        Assert.Null(Reconciler.LegacyIdentifier(placeholder with { ParsedJson = "not json" }));
    }

    [PostgresFact]
    public async Task Strings_are_overridden_matched_in_store_accepted_queued_or_minted()
    {
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        await new GettyVocabLoader(pg.Store).LoadAsync(NTriples.ReadText(UlanSample), GettyVocabulary.Ulan, "test-sample");
        // a second source that agrees with ULAN about Dürer through the sameAs link
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79118011", "loc", "Dürer, Albrecht", ["Dürer, Albrecht", "Durero, Alberto"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));

        var options = new ReconcilerOptions
        {
            Contexts = new Dictionary<string, ContextRule>(StringComparer.OrdinalIgnoreCase)
            {
                ["persauthorfull"] = new([EntityClass.Person], "default"),
                ["corpauthor"] = new([EntityClass.Group], "default"),
                ["heading"] = new([EntityClass.Person, EntityClass.Group]), // no parser: a dated heading is matched whole
            },
        };
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan"), new LocalIndexSource(pg.Store, "loc")], options);

        var tateOverride = scheme.Uri(EntityClass.Group, "pmc-tate");
        await pg.Store.PutOverrideAsync(new Override(ds, null, "tate", tateOverride, "test"));
        var tate = await pg.Store.CollectAsync(ds, "corpauthor", "Tate");
        var durerDated = await pg.Store.CollectAsync(ds, "persauthorfull", "Dürer, Albrecht, 1471-1528");
        var durerInverted = await pg.Store.CollectAsync(ds, "persauthorfull", "Albrecht Durer");
        var smith = await pg.Store.CollectAsync(ds, "persauthorfull", "Smith, John");
        var nobody = await pg.Store.CollectAsync(ds, "persauthorfull", "Nobody, Zed, 1900-1980");
        var wrongDates = await pg.Store.CollectAsync(ds, "persauthorfull", "Dürer, Albrecht, 1800-1870");

        var report = await reconciler.RunAsync(ds);
        // oldest first: Tate (override), the dated Dürer (vote), the inverted Dürer (now in the store), Smith (two exact Smiths: review),
        // Nobody (minted), the wrongly dated Dürer (ULAN vetoed by dates, and the LoC record it is linked to falls with it; the project's own
        // Dürer, dated through them, conflicts too, and a namesake of the project's own entity is the desk's, not a second entity: queued, finding 93)
        Assert.Equal(new ReconcileReport(Considered: 6, Overridden: 1, MatchedStore: 1, Accepted: 1, Queued: 2, Minted: 1, Deferred: 0, Skipped: 0, Reconsidered: 2, Rounds: 1), report); // the second pass looked at Smith and the wrongly dated Dürer again and left them queued

        // override: the entity was created under the curated identifier
        var tateEntity = (await pg.Store.ResolveAsync(ds, "corpauthor", "Tate"))!;
        Assert.Equal(tateOverride, tateEntity.Id);
        Assert.Equal(EntityStatus.Confirmed, tateEntity.Status);

        // accepted: ULAN and LoC agree through the sameAs link, and the string's dates agree with ULAN's; the inverted spelling then matched the new entity in the store
        var durer = (await pg.Store.ResolveAsync(ds, "persauthorfull", "Dürer, Albrecht, 1471-1528"))!;
        Assert.Equal(EntityStatus.Aligned, durer.Status);
        Assert.Equal("Dürer, Albrecht", durer.Label);
        Assert.Equal(1471, durer.Lifespan!.BeginEarliest!.Value.Year);
        Assert.Equal(["http://id.loc.gov/authorities/names/n79118011", "http://vocab.getty.edu/ulan/500115493", "http://www.wikidata.org/entity/Q5580"], durer.Equivalents.Select(e => e.Uri).OrderBy(x => x));
        Assert.Equal(durer.Id, (await pg.Store.ResolveAsync(ds, "persauthorfull", "Albrecht Durer"))!.Id);
        var decision = (await pg.Store.DecisionForAsync(durerDated.Id))!;
        Assert.Equal(DecisionMethod.Vote, decision.Method);
        Assert.Contains("dates agree", decision.EvidenceJson);

        // queued: two ULAN Smiths, both exact, nothing to choose; a provisional entity meanwhile
        var smithDecision = (await pg.Store.DecisionForAsync(smith.Id))!;
        Assert.Equal(DecisionMethod.Queued, smithDecision.Method);
        Assert.Equal(EntityStatus.Provisional, (await pg.Store.GetEntityAsync(smithDecision.EntityId!))!.Status);
        Assert.Contains("500000001", smithDecision.EvidenceJson);
        Assert.Contains("500000002", smithDecision.EvidenceJson);

        // minted: nothing found. The wrongly dated string: the ULAN candidate is vetoed by its dates and takes the linked LoC record with it
        Assert.Equal(DecisionMethod.Minted, (await pg.Store.DecisionForAsync(nobody.Id))!.Method);
        // a provisional entity of the project's own, queued for another string of the name, is a lookalike, not a rival group: ULAN's
        // one "England & Co." is an exact-single (finding 38)
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500302086", "ulan", "England & Co.", ["England & Co.", "England & Co"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        var englandCoQueued = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "England & Co", ["England & Co"]), scheme);
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "persauthorfull", "England & Co")).Id, englandCoQueued.Id, DecisionMethod.Queued);
        var englandCo = await pg.Store.CollectAsync(ds, "corpauthor", "England & Co");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, englandCo));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(englandCo.Id))!.Method);
        // a one-word firm name against a record plainly a firm is an exact-single (finding 42), and the project's own provisional
        // placeholder above it does not take the rule's eye (finding 68)
        Assert.True(NameMatcher.PlainlyABody("Remondini (Firm)")); Assert.True(NameMatcher.PlainlyABody("Macmillan, Inc.")); Assert.False(NameMatcher.PlainlyABody("Hutchinson")); Assert.False(NameMatcher.PlainlyABody("Garland (Destroyer)"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n50064239", "loc", "Remondini (Firm)", ["Remondini (Firm)"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        var remondiniPlaceholder = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Remondini", ["Remondini"]), scheme);
        await pg.Store.DecideAsync((await pg.Store.CollectAsync(ds, "persauthorfull", "Remondini")).Id, remondiniPlaceholder.Id, DecisionMethod.Queued);
        var remondini = await pg.Store.CollectAsync(ds, "corpauthor", "Remondini");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, remondini));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(remondini.Id))!.Method);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "corpauthor", "Remondini"))!.Equivalents, q => q.Uri.EndsWith("n50064239"));
        // a dated string whose only record is dated by a window holding its dates is that record (finding 65)
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500017028", "ulan", "MacDonald, Biddy", ["MacDonald, Biddy"], "Person", new Lifespan(new DateTimeOffset(1855, 1, 1, 0, 0, 0, TimeSpan.Zero), null, null, new DateTimeOffset(1968, 12, 31, 0, 0, 0, TimeSpan.Zero), "1855~-~1968"), [], null, DateTimeOffset.UtcNow, "test"));
        var biddy = await pg.Store.CollectAsync(ds, "persauthorfull", "MacDonald, Biddy, 1871-1952");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, biddy));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(biddy.Id))!.Method);
        // groups below the review score are noise, not rivals, and a dated heading equal to LoC's dated record is not an undated string
        // claiming a disambiguated heading (findings 44 and 45): "Williams, Peter, 1914-1995", matched whole in a context with no parser,
        // is an exact-single beside ULAN's two "Williams, Peter" at 0.40
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/nb90018330", "loc", "Williams, Peter, 1914-1995", ["Williams, Peter, 1914-1995", "Williams, Peter"], "Person", GettyVocabLoader.LifespanFromYears("1914", "1995"), [], "{\"headingDates\":\"1914-1995\"}", DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500237103", "ulan", "Williams, Peter", ["Williams, Peter"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500333144", "ulan", "Williams, Peter", ["Williams, Peter"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var williams = await pg.Store.CollectAsync(ds, "heading", "Williams, Peter, 1914-1995");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, williams));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(williams.Id))!.Method);
        // not for a person: ULAN's one "Jones, Evan" beside LoC's "Jones, Evan (Clergyman)" at 0.85 stays with the desk (finding 48 is for concepts and places)
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500999001", "ulan", "Jones, Evan", ["Jones, Evan"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n99900001", "loc", "Jones, Evan (Clergyman)", ["Jones, Evan (Clergyman)"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var jones = await pg.Store.CollectAsync(ds, "persauthorfull", "Jones, Evan");
        var jonesEvaluation = await reconciler.EvaluateAsync(ds, jones);
        Assert.Equal(Outcome.Queued, jonesEvaluation.Outcome);
        Assert.Contains(jonesEvaluation.Groups, g => g.Score >= 0.6 && g.Score < 0.9); // the lookalike that holds it
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, jones)); // decided, so the counts below are unchanged
        // two sources that each have exactly one exact record of a body, unlinked, join and vote (finding 40, the owner's policy); a
        // source with two exact records of the name sends it to the desk
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500125190", "ulan", "National Gallery", ["National Gallery", "National Gallery, London"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n80081622", "loc", "National Gallery (Great Britain)", ["National Gallery (Great Britain)", "National Gallery, London"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        var nationalGallery = await pg.Store.CollectAsync(ds, "corpauthor", "National Gallery London");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, nationalGallery));
        var nationalGalleryDecision = (await pg.Store.DecisionForAsync(nationalGallery.Id))!;
        Assert.Equal(DecisionMethod.Vote, nationalGalleryDecision.Method); Assert.Contains("one record of the body, as ulan's one is", nationalGalleryDecision.EvidenceJson);
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500251424", "ulan", "Department of the Environment", ["Department of the Environment"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500301747", "ulan", "Department of the Environment", ["Department of the Environment"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n79000400", "loc", "Great Britain. Department of the Environment", ["Great Britain. Department of the Environment", "Department of the Environment"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "corpauthor", "Department of the Environment")));
        // a dated string whose only candidate is LoC's one undated record of the name is that record (finding 24, the owner's policy);
        // two LoC records of the name, one undated and one dated (and vetoed), send a third Terence to the desk
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/no2008125105", "loc", "Coventry, Terence", ["Coventry, Terence"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var coventry = await pg.Store.CollectAsync(ds, "persauthorfull", "Coventry, Terence, 1938-");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, coventry));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(coventry.Id))!.Method);
        // a string with working dates against LoC's one record of the name, whose lifespan holds them, is that record (finding 75):
        // "Dodd, Phyllis, op 1959" and "Dodd, Phyllis, 1899-1995"; working dates after the death are a conflict and the string is minted
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n96121017", "loc", "Dodd, Phyllis, 1899-1995", ["Dodd, Phyllis, 1899-1995", "Dodd, Phyllis"], "Person", GettyVocabLoader.LifespanFromYears("1899", "1995"), [], "{\"headingDates\":\"1899-1995\"}", DateTimeOffset.UtcNow, "test"));
        var dodd = await pg.Store.CollectAsync(ds, "persauthorfull", "Dodd, Phyllis, op 1959");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, dodd));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(dodd.Id))!.Method);
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Dodd, Phyllis, fl. 2001-2005")));
        // and a record exact only through a variant is not LoC's record of the name (finding 74): "Kirby, John, active 1918" against
        // LoC's one "Kirby, John C." with the variant "Kirby, John" stays with the desk
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n50048556", "loc", "Kirby, John C.", ["Kirby, John C.", "Kirby, John"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var kirbyRecord = (await pg.Store.FindAuthoritiesByLabelAsync(StringKey.Normalise("Kirby, John"), "loc")).Single();
        Assert.True(LocalIndexSource.ToCandidate(kirbyRecord, StringReading.Read(await pg.Store.CollectAsync(ds, "persauthorfull", "Kirby, John, active 1918"), new ContextRule([EntityClass.Person], "default"), new AgentStringParser(AgentProfileCatalog.BuiltIn.Get("default"))), "local").ByVariant);
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Kirby, John, active 1918")));
        // but a name that is the heading written shorter is the heading (finding 78): "Horlor, George W, op 1849-1890" is ULAN's one
        // "Horlor, George William" (variant "Horlor, George W."), dated by a window the working years sit in
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500030412", "ulan", "Horlor, George William", ["Horlor, George William", "Horlor, George W."], "Person", new Lifespan(new DateTimeOffset(1819, 1, 1, 0, 0, 0, TimeSpan.Zero), null, null, new DateTimeOffset(1920, 12, 31, 0, 0, 0, TimeSpan.Zero), "1819~-~1920"), [], null, DateTimeOffset.UtcNow, "test"));
        var horlor = await pg.Store.CollectAsync(ds, "persauthorfull", "Horlor, George W, op 1849-1890");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, horlor));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(horlor.Id))!.Method);
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/no2008125106", "loc", "Blenkinsop, Terence, 1900-1950", ["Blenkinsop, Terence, 1900-1950", "Blenkinsop, Terence"], "Person", GettyVocabLoader.LifespanFromYears("1900", "1950"), [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/no2008125107", "loc", "Blenkinsop, Terence", ["Blenkinsop, Terence"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Blenkinsop, Terence, 1960-"))); // the dated namesake is vetoed, but it is a second record of the name
        var minted = (await pg.Store.ResolveAsync(ds, "persauthorfull", "Nobody, Zed, 1900-1980"))!;
        Assert.Equal("Nobody, Zed", minted.Label);
        Assert.Equal(1900, minted.Lifespan!.BeginEarliest!.Value.Year);
        var conflict = (await pg.Store.DecisionForAsync(wrongDates.Id))!;
        Assert.Equal(DecisionMethod.Queued, conflict.Method); // finding 93: minted until 2026-10-24
        Assert.Contains("dates conflict", conflict.EvidenceJson);
        Assert.Contains("vetoed", conflict.EvidenceJson);
        Assert.Contains("the project's own entity of the name, its dates conflicting: the desk's, not a second entity", conflict.EvidenceJson);
        Assert.NotEqual(durer.Id, conflict.EntityId); // a placeholder of its own while it waits, not Dürer's

        // lookalikes: a sibling of a string awaiting review is queued too, never answered by the lookalike; a sibling of an
        // unknown minted name is consolidated onto it; two provisional lookalikes with different dates make an undated string ambiguous
        var smithAgain = await pg.Store.CollectAsync(ds, "persauthorfull", "Smith, John (editor)");
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, smithAgain));
        var nobodyAgain = await pg.Store.CollectAsync(ds, "persauthorfull", "Nobody, Zed (editor)");
        Assert.Equal(Outcome.MatchedStore, await reconciler.ReconcileOneAsync(ds, nobodyAgain));
        Assert.Equal(minted.Id, (await pg.Store.ResolveAsync(ds, "persauthorfull", "Nobody, Zed (editor)"))!.Id);
        await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Brown, Mary, 1800-1850"));
        await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Brown, Mary, 1900-1960"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Brown, Mary")));
        // a dated string whose only candidate has dates on the other side is not accepted on a single source
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000001", "loc", "Green, Ann", ["Green, Ann"], "Person", new Lifespan(null, null, new DateTimeOffset(1700, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1700, 12, 31, 0, 0, 0, TimeSpan.Zero), "-1700"), [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Minted, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Green, Ann, 1850-"))); // born after the record's death: conflict
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000002", "loc", "White, Bea", ["White, Bea"], "Person", new Lifespan(null, null, new DateTimeOffset(1900, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1900, 12, 31, 0, 0, 0, TimeSpan.Zero), "-1900"), [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "White, Bea, 1850-"))); // not comparable: review, not acceptance
        // policy: an undated string whose one exact match in one source is the only candidate at all is accepted as exact-single
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000003", "loc", "Black, Cy", ["Black, Cy"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var black = await pg.Store.CollectAsync(ds, "persauthorfull", "Black, Cy (author)");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, black));
        Assert.Equal(DecisionMethod.ExactSingle, (await pg.Store.DecisionForAsync(black.Id))!.Method);
        Assert.Contains((await pg.Store.ResolveAsync(ds, "persauthorfull", "Black, Cy (author)"))!.Equivalents, q => q.Uri.EndsWith("n00000003") && q.Method == DecisionMethod.ExactSingle);
        // not when a namesake exists anywhere, however it scores
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000004", "loc", "Grey, Di", ["Grey, Di"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000005", "loc", "Grey, Di, 1950-", ["Grey, Di, 1950-", "Grey, Di"], "Person", new Lifespan(new DateTimeOffset(1950, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1950, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1950-"), [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Grey, Di (author)")));
        // nor for a heading that carries dates: LoC dated "Taylor, Desmond, 1930-" to tell him from other Desmond Taylors
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n81013508", "loc", "Taylor, Desmond, 1930-", ["Taylor, Desmond, 1930-", "Taylor, Desmond"], "Person", new Lifespan(new DateTimeOffset(1930, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(1930, 12, 31, 0, 0, 0, TimeSpan.Zero), null, null, "1930-"), [], "{\"headingDates\":\"1930-\"}", DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Taylor, Desmond (author)")));
        // nor for a one-word name: an honorific and a surname is not an exact name
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500000777", "ulan", "Hoard, William Henry", ["Hoard, William Henry", "Hoard"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Mr Hoard"))); // the test corpauthor context allows groups only
        // and not at all when the project turns the policy off
        var strict = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan"), new LocalIndexSource(pg.Store, "loc")], options with { AcceptUniqueExactSingleSource = false });
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n00000006", "loc", "Pink, Al", ["Pink, Al"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Equal(Outcome.Queued, await strict.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", "Pink, Al (author)")));
        // a truncated lookup never accepts: with room for one record, the dated Dürer string is queued although ULAN alone would have carried it
        var narrow = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan", limit: 1)], options);
        var narrowString = await pg.Store.CollectAsync(ds, "persauthorfull", "Smith, John, 1700-1750");
        var narrowEvaluation = await narrow.EvaluateAsync(ds, narrowString, includeStore: false);
        Assert.True(narrowEvaluation.Truncated);
        Assert.NotEqual(Outcome.Accepted, narrowEvaluation.Outcome);
        await narrow.CommitAsync(ds, narrowString, narrowEvaluation);

        // a later run: a new spelling of a known person is answered from the store, not the indexes
        var later = await pg.Store.CollectAsync(ds, "persauthorfull", "Durer, Albrecht (engraver)");
        var again = await reconciler.RunAsync(ds);
        Assert.Equal(1, again.Considered);
        Assert.Equal(1, again.MatchedStore);
        // an imported entity without dates is checked against its authority record's dates before the store answers for it
        var imported = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Dürer, Albrecht", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(imported.Id, new Equivalent("http://vocab.getty.edu/ulan/500115493", "ulan", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var modern = await pg.Store.CollectAsync(ds, "persauthorfull", "Dürer, Albrecht, 1900-1980");
        var modernEvaluation = await reconciler.EvaluateAsync(ds, modern);
        Assert.NotEqual(Outcome.MatchedStore, modernEvaluation.Outcome);
        Assert.Contains(modernEvaluation.Groups.SelectMany(g => g.Members), m => m.Candidate.EntityId == imported.Id && m.Veto);
        await reconciler.CommitAsync(ds, modern, modernEvaluation);
        Assert.Equal(durer.Id, (await pg.Store.ResolveAsync(ds, "persauthorfull", "Durer, Albrecht (engraver)"))!.Id);
        Assert.Equal(DecisionMethod.ExactName, (await pg.Store.DecisionForAsync(later.Id))!.Method);
        Assert.Equal(0, (await reconciler.RunAsync(ds)).Considered);

        // the shadow run re-judges the decisions with the store hidden: the voted Dürer agrees with itself through its ULAN id,
        // the override agrees through its target, the minted ones have nothing to compare
        var shadow = await new ShadowRun(pg.Store, reconciler).RunAsync(ds, method: DecisionMethod.Vote);
        Assert.Equal(2, shadow[Verdict.Agree]); // Dürer, and the National Gallery vote above (finding 40)
        Assert.Equal(2, shadow.Considered);
        var shadowAll = await new ShadowRun(pg.Store, reconciler).RunAsync(ds, method: DecisionMethod.Minted);
        Assert.Equal(shadowAll.Considered, shadowAll[Verdict.OldLocal]);
        // a wrong old answer is caught: give Dürer's string a decision to an entity with a different ULAN id
        var impostor = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Dürer, Albrecht", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(impostor.Id, new Equivalent("http://vocab.getty.edu/ulan/500000099", "ulan", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        await pg.Store.DecideAsync(durerDated.Id, impostor.Id, DecisionMethod.Imported);
        var caught = await new ShadowRun(pg.Store, reconciler).RunAsync(ds, method: DecisionMethod.Imported);
        Assert.Equal(1, caught[Verdict.Disagree]);
        await pg.Store.DecideAsync(durerDated.Id, durer.Id, DecisionMethod.Vote); // put it back

        // the audit: Dürer's entity agrees with its ULAN record; the impostor's ULAN id is not in the index
        var flagged = new List<AuditItem>();
        var audit = await new IndexAudit(pg.Store).RunAsync(ds, item => { flagged.Add(item); return Task.CompletedTask; });
        Assert.Equal(7, audit.WithUlan); // Dürer, the impostor, the undated import above, England & Co. (finding 38), the National Gallery (finding 40), Biddy MacDonald (finding 65) and George Horlor (finding 78)
        Assert.True(audit.Clean >= 1);
        // an entity with only the LoC id is reached through ULAN's link and could gain the ULAN id
        var locOnly = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Durer, Albrecht", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(locOnly.Id, new Equivalent("http://id.loc.gov/authorities/names/n79118011", "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var viaLink = new List<AuditItem>();
        var audit2 = await new IndexAudit(pg.Store).RunAsync(ds, item => { viaLink.Add(item); return Task.CompletedTask; });
        Assert.Equal(1, audit2.ViaLink);
        Assert.Contains(viaLink, f => f.Entity.Id == locOnly.Id && f.Flags.Contains(AuditFlag.UlanViaLink) && f.Detail.Contains("500115493"));
        // two ULAN ids on one entity are flagged, and both are checked
        var conflated = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Dürer, Albrecht", Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(conflated.Id, new Equivalent("http://vocab.getty.edu/ulan/500115493", "ulan", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        await pg.Store.AddEquivalentAsync(conflated.Id, new Equivalent("http://vocab.getty.edu/ulan/500000001", "ulan", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow));
        var multi = new List<AuditItem>();
        await new IndexAudit(pg.Store).RunAsync(ds, item => { multi.Add(item); return Task.CompletedTask; });
        var flaggedMulti = Assert.Single(multi, f => f.Entity.Id == conflated.Id);
        Assert.Contains(AuditFlag.MultipleUlan, flaggedMulti.Flags);
        Assert.Contains(AuditFlag.LabelMismatch, flaggedMulti.Flags); // Smith, John is not Dürer
        Assert.Contains(flagged, f => f.Entity.Id == impostor.Id && f.Flags.Contains(AuditFlag.UlanMissing));
        var linkConflict = IndexAudit.Check(durer with { Equivalents = [.. durer.Equivalents.Where(q => q.Source != "loc"), new Equivalent("http://id.loc.gov/authorities/names/n00000000", "loc", DecisionMethod.Imported, 1, DateTimeOffset.UtcNow)] },
            "http://vocab.getty.edu/ulan/500115493", await pg.Store.GetAuthorityAsync("http://vocab.getty.edu/ulan/500115493"));
        Assert.Contains(AuditFlag.LinkConflict, linkConflict.Flags);
        Assert.Contains("n79118011", linkConflict.Detail);

        // undoing a run: its strings are undecided again, the provisional entities it minted go, the aligned one stays
        var run = await pg.Store.StartRunAsync(ds);
        var extra = await pg.Store.CollectAsync(ds, "persauthorfull", "Nobody Else, 1901-1981");
        await reconciler.RunAsync(ds, runId: run.Id);
        var provisional = (await pg.Store.DecisionForAsync(extra.Id))!.EntityId!;
        var undone = await pg.Store.UndoRunAsync(run.Id);
        Assert.Equal(new UndoResult(DecisionsInvalidated: 1, ProvisionalEntitiesRemoved: 1), undone);
        Assert.Null(await pg.Store.DecisionForAsync(extra.Id));
        Assert.Null(await pg.Store.GetEntityAsync(provisional));
        Assert.NotNull(await pg.Store.GetEntityAsync(durer.Id));
        Assert.Equal(1, (await reconciler.RunAsync(ds)).Considered);
        // a run that voted: its entity and its equivalents go too, so a rerun cannot find its own old answer
        var voteRun = await pg.Store.StartRunAsync(ds);
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500999999", "ulan", "Voted, Vera", ["Voted, Vera"], "Person", GettyVocabLoader.LifespanFromYears("1900", "1980"), ["http://id.loc.gov/authorities/names/n99999999"], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n99999999", "loc", "Voted, Vera", ["Voted, Vera"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var vera = await pg.Store.CollectAsync(ds, "persauthorfull", "Voted, Vera, 1900-1980");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, vera, voteRun.Id));
        var veraEntity = (await pg.Store.ResolveAsync(ds, "persauthorfull", "Voted, Vera, 1900-1980"))!;
        Assert.Equal(EntityStatus.Aligned, veraEntity.Status);
        var voteUndone = await pg.Store.UndoRunAsync(voteRun.Id);
        Assert.Equal(1, voteUndone.ProvisionalEntitiesRemoved);
        Assert.Null(await pg.Store.GetEntityAsync(veraEntity.Id));
        Assert.Empty(await pg.Store.FindEntitiesByEquivalentAsync("http://vocab.getty.edu/ulan/500999999"));
        Assert.Equal(1, (await reconciler.RunAsync(ds)).Considered); // the string is open again
        // but an entity a person has decided a record onto stays, with what the run gave it: the run's decision goes, the person's stands
        var keptRun = await pg.Store.StartRunAsync(ds);
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500999998", "ulan", "Kept, Kate", ["Kept, Kate"], "Person", GettyVocabLoader.LifespanFromYears("1901", "1981"), ["http://id.loc.gov/authorities/names/n99999998"], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/n99999998", "loc", "Kept, Kate", ["Kept, Kate"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        vera = await pg.Store.CollectAsync(ds, "persauthorfull", "Kept, Kate, 1901-1981");
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, vera, keptRun.Id));
        var kept = (await pg.Store.ResolveAsync(ds, "persauthorfull", "Kept, Kate, 1901-1981"))!;
        await pg.Store.PutRecordDecisionAsync(ds, "library", "R1", "persauthorfull", "another vera", kept.Id, DecisionMethod.Human, null, "tester");
        await pg.Store.UndoRunAsync(keptRun.Id);
        Assert.NotEmpty((await pg.Store.GetEntityAsync(kept.Id))!.Equivalents);
        Assert.Null(await pg.Store.DecisionForAsync(vera.Id));
    }

    [PostgresFact]
    public async Task A_publisher_born_after_the_book_is_ruled_out_and_a_subject_born_before_the_latest_record_is_not()
    {
        var ds = "na-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var uri = $"http://id.loc.gov/authorities/names/nna{tag}";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(uri, "loc", $"Franklin{tag}, Burt, 1903-1972", [$"Franklin{tag}, Burt"], "Person",
            LinkedArtNet.Alignment.Authorities.GettyVocabLoader.LifespanFromYears("1903", "1972"), [], null, DateTimeOffset.UtcNow, "test"));
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds), [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        async Task<Evaluation> In(string context, string record, string raw)
        {
            var s = await pg.Store.CollectAsync(ds, context, raw);
            await pg.Store.PutExamplesAsync([new StringExample(s.Id, record + tag, "library", "A book", "1905", context, "{}")]);
            return await reconciler.EvaluateAsync(ds, s);
        }
        var published = await In("publisher", "p1", $"Franklin{tag}, Burt");
        Assert.Contains(published.Groups.SelectMany(g => g.Members), m => m.Veto && m.Reason.Contains("too late"));
        var about = await In(LinkedArtNet.Alignment.Import.DScribeArchiveCollector.NameContext, "k1", $"Franklin{tag}; Burt");
        Assert.DoesNotContain(about.Groups.SelectMany(g => g.Members), m => m.Veto && m.Reason.Contains("born"));
    }

    [PostgresFact]
    public async Task An_undated_author_does_not_take_the_projects_own_namesake_by_name_where_the_life_does_not_fit()
    {
        var ds = "sn-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds + "/"), [], ProjectManifest.PmcDefault.ToOptions());
        // two people the project knows from dated subject headings, each an entity of its own
        foreach (var heading in new[] { $"Wright{tag}, Edward, 1912-1988", $"Wood{tag}, Christopher, 1901-1930" })
            await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "keywords", heading));
        async Task<Evaluation> Author(string raw, string year)
        {
            var s = await pg.Store.CollectAsync(ds, "persauthorfull", raw);
            await pg.Store.PutExamplesAsync([new StringExample(s.Id, "r" + Guid.NewGuid().ToString("N")[..8], "library", "A book", year, "persauthorfull", "{}")]);
            return await reconciler.EvaluateAsync(ds, s);
        }
        // born long after the book: a namesake
        Assert.NotEqual(Outcome.MatchedStore, (await Author($"Wright{tag}, Edward (author)", "1730")).Outcome);
        // an author long dead is the author of a reprint
        var reprint = await Author($"Wood{tag}, Christopher (author)", "1984");
        Assert.Equal(Outcome.MatchedStore, reprint.Outcome);
        // and the card says how long dead, the answer unchanged (the second usability run, 2026-12-13)
        Assert.Contains(reprint.Groups.SelectMany(g => g.Members), m => m.Reason.Contains("died 1930, 54 years before the record this string is in (1984): the author of a reprint, or a namesake"));
        // the writer of its introduction is not
        var intro = await Author($"Wood{tag}, Christopher (introduction by)", "1984");
        Assert.NotEqual(Outcome.MatchedStore, intro.Outcome);
        Assert.Contains(intro.Groups.SelectMany(g => g.Members), m => m.SomeRecordsOnly && m.Reason.Contains("a namesake, perhaps"));
        // nor its curator; a foreword written within living memory of the death is left to the name
        Assert.NotEqual(Outcome.MatchedStore, (await Author($"Wood{tag}, Christopher (curator)", "1989")).Outcome);
        Assert.Equal(Outcome.MatchedStore, (await Author($"Wood{tag}, Christopher (foreword by)", "1950")).Outcome);
        // one who owned the book was not its maker, and may be born long after it
        Assert.Equal(Outcome.MatchedStore, (await Author($"Wright{tag}, Edward (former owner)", "1648")).Outcome);
    }

    [PostgresFact]
    public async Task A_string_with_years_does_not_take_an_undated_entity_by_name_while_a_source_has_the_dated_record()
    {
        var ds = "dy-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds + "/"), [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        string Loc(string id) => "http://id.loc.gov/authorities/names/" + id + tag;
        // the project knows two people from undated author strings, each on the one undated record its source then had
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc("nu1"), "loc", $"Parr{tag}, Martin", [$"Parr{tag}, Martin"], "Person", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc("nu2"), "loc", $"Bone{tag}, Ann", [$"Bone{tag}, Ann"], "Person", null, [], null, now, "test"));
        foreach (var author in new[] { $"Parr{tag}, Martin (author)", $"Bone{tag}, Ann (author)" })
            await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "persauthorfull", author));
        var undated = Assert.Single(await pg.Store.FindEntitiesByEquivalentAsync(Loc("nu1")));
        // the source has another record of the first name, with years
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc("nd1"), "loc", $"Parr{tag}, Martin, 1952-2025", [$"Parr{tag}, Martin, 1952-2025", $"Parr{tag}, Martin"], "Person", GettyVocabLoader.LifespanFromYears("1952", "2025"), [], null, now, "test"));

        // a heading with those years is the dated record's, not the undated entity's by its name
        var dated = await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "keywords", $"Parr{tag}, Martin, 1952-2025"));
        Assert.NotEqual(Outcome.MatchedStore, dated.Outcome);
        Assert.DoesNotContain(undated.Id, dated.TargetUris);
        Assert.Contains(dated.Groups.SelectMany(g => g.Members), m => m.Candidate.EntityId == undated.Id && m.Reason.Contains("states no years"));
        // where no source has a record with the years, the entity answers as before
        Assert.Equal(Outcome.MatchedStore, (await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "keywords", $"Bone{tag}, Ann, 1900-1980"))).Outcome);
    }

    [PostgresFact]
    public async Task An_undated_author_does_not_take_the_projects_entity_silently_among_dated_namesakes_alive_at_its_records()
    {
        var ds = "nk-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds + "/"), [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        string Loc(string id) => "http://id.loc.gov/authorities/names/" + id + tag;
        Task Person(string id, string name, string born, string died) => pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc(id), "loc", $"{name}, {born}-{died}", [$"{name}, {born}-{died}", name], "Person", GettyVocabLoader.LifespanFromYears(born, died), [], null, now, "test"));
        // two people named Gay, both alive in 1997; one person named Bone
        await Person("ng1", $"Gay{tag}, John", "1909", "1999");
        await Person("ng2", $"Gay{tag}, John", "1925", "2010");
        await Person("nb1", $"Bone{tag}, Ann", "1930", "2005");
        // the project knows one of each from a dated subject heading
        foreach (var heading in new[] { $"Gay{tag}, John, 1909-1999", $"Bone{tag}, Ann, 1930-2005" })
            await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "keywords", heading));
        var gay = Assert.Single(await pg.Store.FindEntitiesByEquivalentAsync(Loc("ng1")));
        async Task<Evaluation> Author(string raw, string year)
        {
            var s = await pg.Store.CollectAsync(ds, "persauthorfull", raw);
            await pg.Store.PutExamplesAsync([new StringExample(s.Id, "r" + Guid.NewGuid().ToString("N")[..8], "library", "A book", year, "persauthorfull", "{}")]);
            return await reconciler.EvaluateAsync(ds, s);
        }
        // which John Gay the run met first is no evidence
        var among = await Author($"Gay{tag}, John (author)", "1997");
        Assert.NotEqual(Outcome.MatchedStore, among.Outcome);
        Assert.Contains(among.Groups.SelectMany(g => g.Members), m => m.Candidate.EntityId == gay.Id && m.Reason.Contains("no silent answer"));
        // and once it is at the desk, looking at it again does not put it back
        var atDesk = await pg.Store.CollectAsync(ds, "persauthorfull", $"Gay{tag}, John (author)");
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, atDesk));
        Assert.Equal(Outcome.Queued, (await reconciler.ReconsiderQueuedAsync(ds, atDesk)).Outcome);
        // one person of the name: the entity answers as before
        Assert.Equal(Outcome.MatchedStore, (await Author($"Bone{tag}, Ann (author)", "1997")).Outcome);
        // where the entity's own person is the only one of age at the record, as before
        Assert.Equal(Outcome.MatchedStore, (await Author($"Gay{tag}, John (editor)", "1935")).Outcome);
        // where the only one alive at the record is the other, the entity is not the answer
        Assert.NotEqual(Outcome.MatchedStore, (await Author($"Gay{tag}, John (compiler)", "2005")).Outcome);
    }

    [PostgresFact]
    public async Task A_body_written_as_its_sources_whole_heading_is_that_record_exactly()
    {
        var ds = "wh-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var heading = $"Maclaurin{tag} Art Gallery (Ayr, Scotland)";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://id.loc.gov/authorities/names/nwh" + tag, "loc", heading, [heading], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds + "/"), [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        var e = await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "corpauthor", heading));
        Assert.True(e.Outcome == Outcome.Accepted, $"{e.Outcome}: text '{e.Reading.Text}' qualifier '{e.Reading.Qualifier}' override '{e.Reading.LabelOverride}' | " + string.Join(" || ", e.Groups.SelectMany(g => g.Members).Select(m => $"{m.Score:0.00} {m.Reason}")));
        Assert.Contains(e.Groups.SelectMany(g => g.Members), m => m.Reason.Contains("the whole heading"));
    }

    [PostgresFact]
    public async Task A_queued_string_is_settled_when_looked_at_again_and_the_rules_now_decide_it()
    {
        var ds = "rq-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var scheme = new IdentifierScheme("https://data.example.org/" + ds + "/");
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        string Loc(string id) => "http://id.loc.gov/authorities/names/" + id + tag;
        // two undated bodies of one name: the desk's
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc("q1"), "loc", $"Rocket{tag} Press", [$"Rocket{tag} Press"], "Group", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc("q2"), "loc", $"Rocket{tag} Press (Firm)", [$"Rocket{tag} Press (Firm)", $"Rocket{tag} Press"], "Group", null, [], null, now, "test"));
        var s = await pg.Store.CollectAsync(ds, "publisher", $"Rocket{tag} Press");
        Assert.Equal(Outcome.Queued, await reconciler.ReconcileOneAsync(ds, s));
        var card = await pg.Store.DecisionForAsync(s.Id);
        // looked at again with nothing changed: left exactly as it is
        Assert.Equal(Outcome.Queued, (await reconciler.ReconsiderQueuedAsync(ds, s)).Outcome);
        Assert.Equal(card!.Id, (await pg.Store.DecisionForAsync(s.Id))!.Id);
        // a person decides a twin string onto one of the two: the project now has an entity of the name
        var twin = await pg.Store.CollectAsync(ds, "corpauthor", $"Rocket{tag} Press");
        await reconciler.ReconcileOneAsync(ds, twin);
        var entity = await new ReviewService(pg.Store, scheme, reconciler).AcceptAsync(ds, twin.Id, Loc("q1"), "tester");
        var again = await reconciler.ReconsiderQueuedAsync(ds, s);
        Assert.True(again.Outcome == Outcome.MatchedStore, $"{again.Outcome}: " + string.Join(" || ", again.Groups.SelectMany(g => g.Members).Select(m => $"{m.Score:0.00} {m.Reason}")));
        var settled = await pg.Store.DecisionForAsync(s.Id);
        Assert.NotEqual(DecisionMethod.Queued, settled!.Method);
        Assert.Equal(entity.Id, (await pg.Store.ResolveEntityAsync(settled.EntityId!))!.Id);
    }

    [PostgresFact]
    public async Task A_string_plainly_a_bodys_does_not_take_a_person_typed_record_silently()
    {
        var ds = "pb-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var reconciler = new Reconciler(pg.Store, new IdentifierScheme("https://data.example.org/" + ds + "/"), [new LocalIndexSource(pg.Store, "ulan")], ProjectManifest.PmcDefault.ToOptions());
        string Ulan(string id) => "http://vocab.getty.edu/ulan/97" + id + tag;
        Task Put(string id, string label, string type) => pg.Store.PutAuthorityAsync(new AuthorityRecord(Ulan(id), "ulan", label, [label], type, null, [], null, now, "test"));
        await Put("1", $"Gooden{tag} & Fox Ltd", "Person");          // a firm its source types as a person
        await Put("2", $"Moore{tag} Foundation", "Person");
        await Put("3", $"Matthiesen{tag} Ltd", "Group");             // a firm typed a firm
        await Put("4", $"Gibbs{tag}, Christopher", "Person");        // a man trading under his own name
        async Task<Evaluation> Read(string context, string raw) => await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, context, raw));

        var firm = await Read("corpauthor", $"Gooden{tag} & Fox Ltd");
        Assert.Equal(Outcome.Queued, firm.Outcome);
        Assert.Contains(firm.Groups.SelectMany(g => g.Members), m => m.Candidate.Uri == Ulan("1") && m.Reason.Contains("a body's by its wording"));
        Assert.Equal(Outcome.Queued, (await Read("publisher", $"The Moore{tag} Foundation")).Outcome);
        // a body typed a body, and a name with nothing of a body in it, are taken as before
        Assert.Equal(Outcome.Accepted, (await Read("corpauthor", $"Matthiesen{tag} Ltd")).Outcome);
        Assert.DoesNotContain((await Read("corpauthor", $"Christopher Gibbs{tag}")).Groups.SelectMany(g => g.Members), m => m.Reason.Contains("a body's by its wording"));
        // and the project's own person-classed entity of the name does not answer for it either, until a person has confirmed it
        var twin = await pg.Store.CollectAsync(ds, "publisher", $"Gooden{tag} & Fox Ltd");
        var scheme = new IdentifierScheme("https://data.example.org/" + ds + "/");
        var first = await pg.Store.CollectAsync(ds, "corpauthor", $"Gooden{tag} & Fox Ltd");
        await reconciler.ReconcileOneAsync(ds, first);
        var entity = await new ReviewService(pg.Store, scheme, reconciler).AcceptAsync(ds, first.Id, Ulan("1"), "tester");
        Assert.Equal(EntityStatus.Confirmed, (await pg.Store.GetEntityAsync(entity.Id))!.Status);
        Assert.Equal(Outcome.MatchedStore, (await reconciler.EvaluateAsync(ds, twin)).Outcome);
    }

    [PostgresFact]
    public async Task A_house_of_several_branches_is_decided_record_by_record_by_the_records_place()
    {
        var ds = "hr-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var scheme = new IdentifierScheme("https://data.example.org/" + ds + "/");
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        string Loc(string id) => "http://id.loc.gov/authorities/names/nhr" + id + tag;
        Task Put(string id, string label) => pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc(id), "loc", label, [label], "Group", null, [], null, now, "test"));
        await Put("london", $"Bidwell{tag}, Manson & Woods"); await Put("ny", $"Bidwell{tag}, Manson & Woods International Inc."); await Put("sk", $"Bidwell{tag}'s South Kensington, Ltd.");
        var house = new HouseRule("Bidwell's", [$"bidwell{tag}'s"], ["publisher"],
            [new("South Kensington", Loc("sk")), new("King Street", Loc("london")), new("New York", Loc("ny")), new("London", Loc("london"))], NoPlace: Loc("london"));
        // the rule's own reading of a record's place: a district before its city, a part of what is said, no place, a place not listed
        Assert.Equal(Loc("sk"), house.For(["South Kensington, London"]));
        Assert.Equal(Loc("london"), house.For(["[London]"]));
        Assert.Equal(Loc("london"), house.For(["King Street"]));
        Assert.Equal(Loc("london"), house.For([]));
        Assert.Null(house.For(["Geneva"]));
        Assert.Equal(Loc("london"), house.For(["[S.l.]"])); // sine loco: no place

        var s = await pg.Store.CollectAsync(ds, "publisher", $"Bidwell{tag}'s");
        SourceRecord Rec(string id, string? place) => new("library", id, "A sale", "1990", place is null ? "{}" : $"{{\"place\":[\"{place}\"]}}", id);
        await pg.Store.PutRecordsAsync(ds, "c1", [Rec("r1", "London"), Rec("r2", "New York"), Rec("r3", "South Kensington, London"), Rec("r4", null), Rec("r5", "Geneva")]);
        await pg.Store.PutExamplesAsync(new[] { "r1", "r2", "r3", "r4", "r5" }.Select(id => new StringExample(s.Id, id, "library", "A sale", "1990", "publisher", "{}")).ToList());
        await reconciler.ReconcileOneAsync(ds, s);
        var rules = new HouseRules(pg.Store, reconciler);

        // read first: nothing written
        var dry = Assert.Single(await rules.RunAsync(ds, [house], apply: false));
        Assert.Equal(4, dry.ByTarget.Values.Sum()); Assert.Equal(2, dry.ByTarget[Loc("london")]);
        Assert.Equal(1, dry.PlacesLeft["Geneva"]);
        Assert.Empty(await pg.Store.RecordDecisionsForStringAsync(s.Id));

        // a person has decided one record for itself; the rule leaves it
        var desk = new ReviewService(pg.Store, scheme, reconciler);
        await desk.DecideRecordsAsync(ds, s.Id, ["rec|library|r2"], Loc("london"), "tester");
        var done = Assert.Single(await rules.RunAsync(ds, [house], apply: true));
        Assert.Equal(1, done.ByAPerson); Assert.Equal(3, done.Decided);
        var decisions = await pg.Store.RecordDecisionsForStringAsync(s.Id);
        Assert.Equal(4, decisions.Count);
        var london = Assert.Single(await pg.Store.FindEntitiesByEquivalentAsync(Loc("london")));
        var kensington = Assert.Single(await pg.Store.FindEntitiesByEquivalentAsync(Loc("sk")));
        Assert.Equal(london.Id, decisions.Single(d => d.RecordId == "r1").EntityId);
        Assert.Equal(london.Id, decisions.Single(d => d.RecordId == "r4").EntityId);   // no place: the rule's default
        Assert.Equal(kensington.Id, decisions.Single(d => d.RecordId == "r3").EntityId);
        Assert.Equal(london.Id, decisions.Single(d => d.RecordId == "r2").EntityId);   // the person's, not the rule's New York
        // a record of a place the rule does not list is left, so the string is not yet decided by record
        Assert.NotEqual(DecisionMethod.ByRecord, (await pg.Store.DecisionForAsync(s.Id))!.Method);
        // run again: the same, and nothing doubled
        await rules.RunAsync(ds, [house], apply: true);
        Assert.Equal(4, (await pg.Store.RecordDecisionsForStringAsync(s.Id)).Count);
        // with a place for "anywhere else" the record of Geneva is decided too, and the string, every record decided, is "by record"
        await rules.RunAsync(ds, [house with { Otherwise = Loc("london") }], apply: true);
        Assert.Equal(5, (await pg.Store.RecordDecisionsForStringAsync(s.Id)).Count);
        Assert.Equal(DecisionMethod.ByRecord, (await pg.Store.DecisionForAsync(s.Id))!.Method);
        // taken back: the rule's four go, the person's one stays
        Assert.Equal(4, await rules.TakeBackAsync(ds, [house]));
        Assert.Equal("r2", Assert.Single(await pg.Store.RecordDecisionsForStringAsync(s.Id)).RecordId);
    }

    [Fact]
    public void A_family_is_gathered_on_asking_for_any_word_and_two_are_joined()
    {
        (long, string, string, int)[] names = [(1, "publisher", "Bonhams", 3), (2, "corpauthor", "Bonham's", 1), (3, "publisher", "Bonhams (Firm)", 2), (4, "publisher", "W. & F. C. Bonham & Sons", 1),
            (5, "publisher", "Bonhomie Press", 1), (6, "publisher", "UCL Art Collections", 1), (7, "publisher", "University College London", 2), (8, "corpauthor", "University College, London. Library", 1)];
        // few names, and the possessive folds to the singular: all four are gathered, and not the word that only begins alike
        var bonhams = Families.Holding(names, "Bonhams")!;
        Assert.Equal("bonhams", bonhams.Key);
        Assert.Equal(["bonham", "bonhams", "bonhams firm", "w f c bonham sons"], bonhams.Names.Select(n => n.Folded).Order(StringComparer.Ordinal));
        Assert.Equal(7, bonhams.Records);
        Assert.Null(Families.Holding(names, "Sotheby"));
        // a phrase is held whole and in order
        var college = Families.Holding(names, "university college london")!;
        Assert.Equal(2, college.Names.Count);
        // a body and its abbreviation share no word: joined by a person, the first giving the key
        var both = Families.Join(college, Families.Holding(names, "ucl")!);
        Assert.Equal("university college london", both.Key);
        Assert.Equal(["university college london", "ucl"], both.Seeds);
        Assert.Equal(3, both.Names.Count);
        // and the manifest remembers what was brought in
        var rule = new FamilyRule(both.Key, [], both.Names.Select(n => n.Folded).ToList()) { Also = ["ucl"] };
        var back = ProjectManifest.FromJson((new ProjectManifest() with { Families = [rule] }).ToJson());
        Assert.Equal(["ucl"], back.Families.Single().Also);
    }

    [Fact]
    public void A_word_is_common_by_a_share_of_the_names_on_a_small_project_and_by_the_floor_on_a_large_one()
    {
        var o = new Families.Options();
        Assert.Equal(10, o.Common(40));        // never under the small floor
        Assert.Equal(12, o.Common(100));       // one name in eight: "and", in 23 of a hundred names, is no seed
        Assert.Equal(40, o.Common(320));       // the floor is met
        Assert.Equal(40, o.Common(9_000));     // and holds as it did
        Assert.Equal(58, o.Common(14_531));    // until the large project's share passes it
    }

    [Fact]
    public void Families_are_found_from_the_names_alone()
    {
        var names = new List<(long, string, string, int)>();
        long id = 0;
        void Name(string raw, int records, string field = "publisher") => names.Add((++id, field, raw, records));
        // a house under several names, a word of its own in each; a name whose words are both common, with qualified variants
        Name("Christie's", 400); Name("Christie, Manson & Woods", 900, "corpauthor"); Name("Christie & Manson", 40); Name("Mr Christie", 30); Name("Christie\u2019s East", 5);
        Name("Christie's South Kensington", 20); Name("Manson & Woods", 2);
        Name("National Gallery", 180); Name("The National Gallery", 3); Name("National Gallery of Ireland", 150); Name("National Gallery of Scotland", 80);
        Name("National Gallery (Great Britain)", 30); Name("National Gallery of Art", 60); Name("Trustees of the National Gallery", 4);
        // the common words of the corpus, and names of one word shared by nothing
        for (var k = 0; k < 60; k++) { Name($"Gallery {(char)('A' + k % 26)}{k}", 1); Name($"National Press {(char)('A' + k % 26)}{k}", 1); }
        Name("William Brown", 3); Name("William Smith & Co", 2); Name("William Jones", 1); Name("William Clowes", 9); Name("William Heinemann", 9);
        var persons = Enumerable.Range(0, 60).Select(k => $"Surname{k}, William");
        var found = Families.Find(names, persons, new Families.Options(CommonShare: 0.2, CommonFloor: 30, MinNames: 3));

        var christie = found.Single(f => f.Seeds.Contains("christie"));
        Assert.Equal(christie, found[0]);                                         // the family of most records first
        Assert.Contains("manson", christie.Seeds);                                // words that travel together are one family
        Assert.Contains(christie.Names, n => n.Raw == "Christie\u2019s East");     // a curly apostrophe and "'s" are folded
        Assert.Contains(christie.Names, n => n.Raw == "Manson & Woods");
        var gallery = found.Single(f => f.Seeds.Contains("national gallery"));    // both words common, the name itself a string within others
        Assert.Equal(6, gallery.Names.Count);                                     // "The National Gallery" is the name alone, written with its article
        Assert.True(gallery.Names.Single(n => n.Folded == "national gallery").Bare);
        Assert.Equal(183, gallery.Names.Single(n => n.Bare).Records);
        Assert.False(gallery.Names.Single(n => n.Raw == "National Gallery of Ireland").Bare);
        Assert.DoesNotContain(found, f => f.Seeds.Contains("gallery") || f.Seeds.Contains("national"));   // common words are no family
        Assert.DoesNotContain(found, f => f.Seeds.Contains("william"));                                    // a word of the persons' fields
        // a list is each of its parts, and two bodies joined by a phrase are each of the two
        var split = FamilyFields.Names(ProjectManifest.PmcDefault, [(1L, "publisher", "Metropolitan Museum of Art; National Gallery of Art; Yale University Press", 3),
            (2L, "publisher", "Irish Academic Press in association with the National Gallery of Ireland", 1), (3L, "publisher", "Tate Gallery", 9)]).Select(n => n.Raw).ToList();
        Assert.Equal(["Metropolitan Museum of Art", "National Gallery of Art", "Yale University Press", "Irish Academic Press", "the National Gallery of Ireland", "Tate Gallery"], split);
        // a first sorting to correct: a longer phrase shared by a few of the names gathers them; the rest are left to the person
        var more = names.Concat([(9001L, "publisher", "National Gallery of Ireland", 20), (9002L, "publisher", "National Gallery of Ireland (Dublin)", 6), (9003L, "publisher", "Friends of the National Gallery of Ireland", 5),
            (9004L, "corpauthor", "National Gallery of Ireland Publications", 2), (9005L, "publisher", "Press of the National Gallery of Ireland", 1)]).ToList();
        var wider = Families.Find(more, persons, new Families.Options(CommonShare: 0.2, CommonFloor: 30, MinNames: 3)).Single(f => f.Seeds.Contains("national gallery"));
        var guess = Families.SuggestThings(wider);
        Assert.Contains(guess, t => t.Count == 5 && t.All(n => n.Folded.Contains("national gallery of ireland")));
        Assert.DoesNotContain(guess, t => t.Any(n => n.Folded == "national gallery" || n.Folded == "national gallery of scotland"));
    }

    [PostgresFact]
    public async Task Names_a_blind_run_missed_beside_their_own_headings_are_found()
    {
        // a library's publications built without sight of its identifiers (2026-12-03): 13 names minted beside the Library of
        // Congress heading their records named; four causes mended here, each with the name it was found on
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var now = DateTimeOffset.UtcNow;
        AuthorityRecord Loc(string id, params string[] labels) => new("http://id.loc.gov/authorities/names/" + id, "loc", labels[0], labels, "Person", null, [], null, now, "test");
        await pg.Store.PutAuthorityAsync(Loc("nr2001032762", "Aanavi, Don"));
        await pg.Store.PutAuthorityAsync(Loc("nr97001144", "Avissar, M.", "Avissar, Miriam"));
        await pg.Store.PutAuthorityAsync(Loc("n90607707", "Barrington, Russell, Mrs., 1841-1933", "Barrington, Russell, Mrs", "Barrington, Emilie Isabel Wilson, 1841-1933")); // the second form is the undated one the name file's loader indexes
        await pg.Store.PutAuthorityAsync(Loc("n82056480", "Takeuchi, Jun'ichi, 1941-", "Takeuchi, Jun'ichi"));
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "loc")], LinkedArtNet.Alignment.Import.MarcKnowledge.Manifest().ToOptions());
        async Task<Evaluation> Of(string name) => await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "person", name));
        bool Offers(Evaluation e, string id) => e.Groups.SelectMany(g => g.Members).Any(m => m.Candidate.Uri.EndsWith("/" + id) && !m.Veto);

        var don = await Of("Aanavi, Don");                               // "Don" a forename, not the Spanish title
        Assert.Equal("Aanavi, Don", don.Reading.Text); Assert.True(Offers(don, "nr2001032762"));
        var initial = await Of("Avissar, M.");                           // one letter an initial, not "Monsieur"
        Assert.StartsWith("Avissar, M", initial.Reading.Text); Assert.True(Offers(initial, "nr97001144"));
        var wife = await Of("Barrington, Russell, Mrs., 1841-1933");                           // "Mrs." after the name, as the heading has it
        Assert.True(Offers(wife, "n90607707"), $"read as \"{wife.Reading.Text}\", keys {string.Join(" | ", wife.Reading.Keys)}; {string.Join(" || ", wife.Groups.SelectMany(g => g.Members).Select(m => m.Candidate.Label + ": " + m.Reason))}");
        Assert.True(Offers(await Of("Takeuchi, Jun\u02BCichi, 1941-"), "n82056480"));          // the apostrophe as a letter
    }

    [PostgresFact]
    public async Task A_family_named_as_an_owner_is_not_the_surname_heading_and_a_wife_is_not_put_on_her_husbands_record()
    {
        // the owner, 2026-12-04, at an auction library's owners: "Lea Family" on LCSH's "Lee family"; "Mrs. Nelson A. Rockefeller" on him
        var ds = Dataset();
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var now = DateTimeOffset.UtcNow;
        const string family = "http://id.loc.gov/authorities/subjects/sh85075711", loc = "http://id.loc.gov/authorities/names/n79055297", ulan = "http://vocab.getty.edu/ulan/500251765";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(family, "lcsh", "Lee family", ["Lee family", "Lea family", "Leigh family"], "Group", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(loc, "loc", "Rockefeller, Nelson A. (Nelson Aldrich), 1908-1979", ["Rockefeller, Nelson A. (Nelson Aldrich), 1908-1979", "Rockefeller, Nelson A."], "Person", null, [ulan], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(ulan, "ulan", "Rockefeller, Nelson A.", ["Rockefeller, Nelson A.", "Nelson A. Rockefeller"], "Person", null, [loc], null, now, "test"));
        var manifest = LinkedArtNet.Alignment.Import.MarcKnowledge.Manifest();
        manifest.Contexts["owner"] = new([EntityClass.Person, EntityClass.Group], "default", Label: "former owner");
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "lcsh"), new LocalIndexSource(pg.Store, "loc"), new LocalIndexSource(pg.Store, "ulan")], manifest.ToOptions());

        // as a subject the heading is the field's own vocabulary and stands; as an owner it is ruled out, with the reason
        Assert.Equal(Outcome.Accepted, (await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "subject", "Lee family"))).Outcome);
        var lea = await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "owner", "Lea Family"));
        Assert.NotEqual(Outcome.Accepted, lea.Outcome);
        Assert.Contains(lea.Groups.SelectMany(g => g.Members), m => m.Candidate.Uri == family && m.Veto && m.Reason.Contains("a heading for a surname"));

        // the man is accepted; his wife, written under his name, waits with his record offered
        // (the project's entity of his name is what her string finds: the case as it was met)
        Assert.Equal(Outcome.Accepted, await reconciler.ReconcileOneAsync(ds, await pg.Store.CollectAsync(ds, "owner", "Nelson A. Rockefeller")));
        var wife = await reconciler.EvaluateAsync(ds, await pg.Store.CollectAsync(ds, "owner", "Mrs. Nelson A. Rockefeller"));
        Assert.Equal(Outcome.Queued, wife.Outcome);
        Assert.Equal("written as a wife's name; the record or entity found may be her husband's", wife.Note);
        Assert.Contains(wife.Groups.SelectMany(g => g.Members), m => !m.Veto && m.Reason.Contains("may be her husband"));
    }

    [Fact]
    public void What_is_said_of_a_family_is_kept_in_the_manifest()
    {
        var rule = new FamilyRule("national gallery", [new FamilyThing("National Gallery", ["national gallery", "national gallery great britain"])],
            ["national gallery", "national gallery great britain", "national gallery of art"], By: "someone", At: DateTimeOffset.UnixEpoch);
        var manifest = ProjectManifest.PmcDefault with { Families = [rule] };
        var back = ProjectManifest.FromJson(manifest.ToJson());
        Assert.Equal("National Gallery", back.Families.Single().ThingOf("national gallery great britain")!.Name);
        Assert.Null(back.Families.Single().ThingOf("national gallery of art"));            // it stands apart
        Assert.Null(back.Families.Single().Relations);                                       // none kept, none written
        var related = ProjectManifest.FromJson((manifest with { Families = [rule with { Relations = [new FamilyRelation("national gallery of art", "part_of", null, "Smithsonian Institution", "until 1937", "n", "a model")] }] }).ToJson());
        Assert.Equal("Smithsonian Institution", related.Families.Single().Relations!.Single().ToLabel);
        Assert.Equal("is a branch, subsidiary, department or publishing arm of", FamilyRelation.Says("part_of"));
        Assert.Empty(back.Differences(ProjectManifest.PmcDefault));   // the project's own knowledge, no drift from the rules
        Assert.Contains((ProjectManifest.PmcDefault with { Houses = [] }).Differences(ProjectManifest.PmcDefault), d => d.Contains("house rules"));
    }

    [Fact]
    public void What_the_works_name_is_placed_by_where_it_stands_on_the_card()
    {
        // the desk's works lists (step 6 (g)): one who may be the person, by the card as the run left it
        static string Card(params (string Uri, double Score, bool Veto)[] members) => System.Text.Json.JsonSerializer.Serialize(new
            { groups = members.Select(m => new { score = m.Score, members = new[] { new { uri = m.Uri, veto = m.Veto } } }) });
        const string a = "http://id.loc.gov/authorities/names/n1", b = "http://id.loc.gov/authorities/names/n2";
        Assert.Null(WorksNames.Part([], Card((a, 1.0, false))));
        Assert.Equal(WorksNames.First, WorksNames.Part([a], Card((a, 1.0, false), (b, 0.9, false))));
        Assert.Equal(WorksNames.Level, WorksNames.Part([a], Card((a, 1.0, false), (b, 1.0, false))));
        Assert.Equal(WorksNames.Below, WorksNames.Part([a], Card((a, 0.9, false), (b, 1.0, false))));
        Assert.Equal(WorksNames.First, WorksNames.Part([a], Card((a, 0.9, false), (b, 1.0, true))));     // a candidate ruled out is not on the card
        Assert.Equal(WorksNames.Absent, WorksNames.Part([a], Card((b, 1.0, false))));
        Assert.Equal(WorksNames.Absent, WorksNames.Part([a], null));
        Assert.Equal(WorksNames.Absent, WorksNames.Part([a], "{}"));
        Assert.Equal(WorksNames.Several, WorksNames.Part([a, b], Card((a, 1.0, false))));
        // a name not written "surname, forename" is judged by no list, as on the card
        var s = new SourceString(1, "d", "f", "Hill J W", "hill j w", null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1);
        Assert.Null(WorksNames.Part(new WaitingWithWorks(s, null, [(a, "Hill, J. W.")]), "Hill J W"));
        Assert.Equal(WorksNames.Absent, WorksNames.Part(new WaitingWithWorks(s, null, [(a, "Hill, B. J. W. (Barrington Julian Warren)"), (b, "Shepard, Ernest H.")]), "Hill, J W"));
        // a heading that stands for several people of one name is in a list of its own, whatever its place on the card
        Assert.Equal(WorksNames.ManyOfOneName, WorksNames.Part(new WaitingWithWorks(s, Card((a, 1.0, false)), [(a, "Hill, B. J. W. (Barrington Julian Warren)")], new HashSet<string> { a }), "Hill, J W"));
        Assert.Equal(WorksNames.First, WorksNames.Part(new WaitingWithWorks(s, Card((a, 1.0, false)), [(a, "Hill, B. J. W. (Barrington Julian Warren)")], new HashSet<string> { b }), "Hill, J W"));
        Assert.True(DeskLists.IsList(WorksNames.Level) && DeskLists.IsList(KnownNames.Dates) && !DeskLists.IsList("queued"));
    }
}
