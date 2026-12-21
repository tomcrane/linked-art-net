using LinkedArtNet.Agents;
using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Import;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>The archive's collect and the rule that takes a cataloguer's identifier as their decision (2026-11-28).</summary>
[Collection("postgres")]
public class ArchiveCollectorTests(PostgresFixture pg)
{
    [Fact]
    public void An_archive_name_is_read_with_its_dates_and_a_title_between_surname_and_forenames()
    {
        var parser = new AgentStringParser(AgentProfileCatalog.BuiltIn.Get("ead"));
        var rule = new ContextRule([EntityClass.Person], "ead");
        StringReading Read(string raw) => StringReading.Read(new SourceString(1, "ds", DScribeArchiveCollector.NameContext, raw, StringKey.Normalise(raw), null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 1), rule, parser);
        var abbott = Read("Abbott; Lemuel Francis (ca.1760-1803)");
        Assert.Equal("Abbott, Lemuel Francis", abbott.Text);
        Assert.Equal(1803, abbott.Lifespan!.EndLatest!.Value.Year);
        Assert.True(Read("Stephenson; Timothy (active 1700-1701)").Lifespan!.IsWorking);
        Assert.Equal("Colvin, Howard Montagu", Read("Colvin; Sir; Howard Montagu (1919-2007)").Text);      // was "Colvin"
        Assert.Equal("Waterfield, Derick Humphrey", Read("Waterfield; Derick Humphrey (1908-1971); Mr").Text);
        // "active 1740, died 1779": first heard of in 1740, not born then; a source's birth of 1720 agrees
        var eccardt = Read("Eccardt; John Giles (active 1740, died 1779)").Lifespan!;
        Assert.Null(eccardt.BeginEarliest);
        Assert.Equal((1740, 1779), (eccardt.BeginLatest!.Value.Year, eccardt.EndLatest!.Value.Year));
        Assert.NotEqual(DateAgreement.Conflict, GettyVocabLoader.LifespanFromYears("1720", "1779")!.Compare(eccardt, 110));
        Assert.Equal(DateAgreement.Conflict, GettyVocabLoader.LifespanFromYears("1760", "1820")!.Compare(eccardt, 110));   // born after he was active
        Assert.Null(Read("Gaddi; Taddeo (active mid 1320s-died 1366)").Lifespan!.BeginEarliest);
        Assert.Equal(1608, Read("Cooper; Samuel (born 1608 or 1609, died 1672)").Lifespan!.BeginEarliest!.Value.Year);          // a birth is a birth
        // a bound on one side of a date (a user's run, 2026-12-01): the death is after the year and open, or by the year with a year's
        // grace; a start that is one of two years is a birth; working dates within a record's working dates agree
        var arlaud = Read("Arlaud; Benjamin (ca. 1670-after 1731)").Lifespan!;
        Assert.Equal(1731, arlaud.EndEarliest!.Value.Year);
        Assert.Null(arlaud.EndLatest);
        Assert.NotEqual(DateAgreement.Conflict, GettyVocabLoader.LifespanFromYears("1668", "1751")!.Compare(arlaud, 110));
        var cock = Read("Cock; Jan de (active by 1506, died before 1527)").Lifespan!;
        Assert.Equal(1527, cock.EndLatest!.Value.Year);
        Assert.NotEqual(DateAgreement.Conflict, GettyVocabLoader.LifespanFromYears("1470", "1527")!.Compare(cock, 110));
        Assert.Equal(1510, Read("Hemessen; Jan van (ca. 1500-before 1510)").Lifespan!.EndLatest!.Value.Year);
        var either = Read("Smith; John (1747 or 1748-1815)").Lifespan!;
        Assert.Equal((1747, 1748, 1815), (either.BeginEarliest!.Value.Year, either.BeginLatest!.Value.Year, either.EndLatest!.Value.Year));
        var bartolommeo = Read("Bartolommeo di Giovanni (active 1488-ca.1500)").Lifespan!;
        Assert.Equal(DateAgreement.Agree, bartolommeo.Compare(Read("Bartolommeo di Giovanni (active 1475-ca. 1500)").Lifespan!, 110));
        Assert.NotEqual(DateAgreement.Agree, bartolommeo.Compare(Read("Bartolommeo di Giovanni (active 1520-1560)").Lifespan!, 110));
        Assert.NotEqual(DateAgreement.Agree, Read("Quigley; David (active 1773)").Lifespan!.Compare(Read("Quigley; David (active 1740-1790)").Lifespan!, 110)); // a lone year says little
    }

    [Fact]
    public void A_cataloguers_note_names_its_identifiers()
    {
        Assert.Equal(["http://viaf.org/viaf/12345678"], Reconciler.AssertedIdentifiers("VIAF: 12345678"));
        Assert.Equal(["http://viaf.org/viaf/12345678"], Reconciler.AssertedIdentifiers("VIAF ID:12345678"));
        Assert.Equal(["http://vocab.getty.edu/ulan/500124477"], Reconciler.AssertedIdentifiers("ULAN: 500124477"));
        Assert.Empty(Reconciler.AssertedIdentifiers("VIA: 12345678"));   // a slip: nothing is guessed
        Assert.Empty(Reconciler.AssertedIdentifiers(null));
        // a year or a decade between two sources' dates is the sources differing; more is another person
        static Lifespan Life(string b, string e) => GettyVocabLoader.LifespanFromYears(b, e)!;
        Assert.False(Reconciler.FarApart(Life("1760", "1803"), Life("1760", "1802")));
        Assert.False(Reconciler.FarApart(Life("1730", "1787"), Life("1720", "1787")));
        Assert.True(Reconciler.FarApart(Life("1753", "1812"), Life("1818", "1884")));
        Assert.True(Reconciler.FarApart(Life("1622", "1670"), Life("1540", "1583")));
    }

    [PostgresFact]
    public async Task The_collect_makes_the_strings_and_the_identifier_decides_them()
    {
        var ds = "ar-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var n = Math.Abs(ds.GetHashCode()) % 9_000_000 + 1_000_000;                       // digits for the identifiers of this test
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        string viaf = $"{n}1", viafOdd = $"{n}2", viafNowhere = $"{n}3", ulan = $"5{n}";
        var dir = Path.Combine(Path.GetTempPath(), "archive-" + ds);
        Directory.CreateDirectory(dir);
        try
        {
            string Authority(string code, string name, string dates, string text, string kind = "Person") =>
                $"<DScribeRecord><RecordType>{kind}</RecordType><Code>{code}</Code><PersonName>{name}</PersonName><Dates>{dates}</Dates><Activity>British painter</Activity><Text>{text}</Text><PublicView>Yes</PublicView><RecordID>{Guid.NewGuid()}</RecordID></DScribeRecord>";
            var authorities = Path.Combine(dir, "authorities.xml");
            await File.WriteAllTextAsync(authorities, $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <DScribeDatabase Name="authorities">
                {Authority("DS/UK/1", $"Abbott{tag}; Lemuel Francis (1760-1803)", "1760-1803", $"VIAF: {viaf}")}
                {Authority("DS/UK/2", $"Rooker{tag}; Michael (1743-1801)", "1743-1801", $"ULAN: {ulan}")}
                {Authority("DS/UK/3", $"Guys{tag}; Constantin (1802-1892)", "1802-1892", $"VIAF: {viafOdd}")}
                {Authority("DS/UK/4", $"Surry{tag}; Nigel W (1936-)", "1936-", $"VIAF: {viafNowhere}")}
                {Authority("DS/UK/6", $"Haldin{tag}; Daphne Louise (1899&ndash;1973)", "1899&ndash;1973", "")}
                {Authority("DS/UK/5", $"Oppe{tag} family", "", "", "Family")}
                </DScribeDatabase>
                """);
            var descriptions = Path.Combine(dir, "descriptions.xml");
            await File.WriteAllTextAsync(descriptions, """
                <?xml version="1.0" encoding="UTF-8"?>
                <DScribeDatabase Name="descriptions">
                <DScribeRecord><RecordType>Component</RecordType><RefNo>ABC/1/2</RefNo><Title>Notes on Abbott</Title><Date>1970</Date><Level>File</Level><RelatedNameCode>DS/UK/1</RelatedNameCode><RelatedNameCode>DS/UK/99</RelatedNameCode></DScribeRecord>
                <DScribeRecord><RecordType>Component</RecordType><RefNo>ABC/1/3</RefNo><Title>Unrelated file</Title><Date>1971</Date><Level>File</Level></DScribeRecord>
                <DScribeRecord><RecordType>Component</RecordType><RefNo>ABC</RefNo><Title>Papers</Title><Level>Collection</Level><CreatorName>A. Collector of Papers</CreatorName></DScribeRecord>
                </DScribeDatabase>
                """);
            // the records the identifiers name: LoC's Abbott, which says it is in that VIAF cluster; ULAN's Rooker; and a LoC record of
            // another century in the cluster the third authority was given
            await pg.Store.PutAuthorityAsync(new AuthorityRecord($"http://id.loc.gov/authorities/names/n{n}1", "loc", $"Abbott{tag}, Lemuel Francis, 1760-1803", [$"Abbott{tag}, Lemuel Francis"], "Person",
                GettyVocabLoader.LifespanFromYears("1760", "1803"), [AuthorityUris.Viaf + viaf], null, DateTimeOffset.UtcNow, "test"));
            await pg.Store.PutAuthorityAsync(new AuthorityRecord(AuthorityUris.Ulan + ulan, "ulan", $"Rooker{tag}, Michael Angelo", [$"Rooker{tag}, Michael"], "Person",
                GettyVocabLoader.LifespanFromYears("1743", "1801", "English painter, 1743-1801"), [], null, DateTimeOffset.UtcNow, "test"));
            await pg.Store.PutAuthorityAsync(new AuthorityRecord($"http://id.loc.gov/authorities/names/n{n}3", "loc", $"Guys{tag}, Constantin, 1602-1692", [$"Guys{tag}, Constantin"], "Person",
                GettyVocabLoader.LifespanFromYears("1602", "1692"), [AuthorityUris.Viaf + viafOdd], null, DateTimeOffset.UtcNow, "test"));

            var report = await new DScribeArchiveCollector(pg.Store).CollectAsync(ds, authorities, descriptions, "test");
            Assert.Equal((6, 7, 3, 1, 1, 1), (report.Authorities, report.NewStrings, report.Descriptions, report.Related, report.UnknownCodes, report.Creators));
            // a creator written out is a string of its own, with the collection as its record under the field "creator"
            Assert.Contains((DScribeArchiveCollector.NameContext, StringKey.Normalise("A. Collector of Papers")), (await pg.Store.StringKeysAsync(ds)).Keys);
            Assert.Contains((DScribeArchiveCollector.NameContext, StringKey.Normalise($"Haldin{tag}; Daphne Louise (1899–1973)")), (await pg.Store.StringKeysAsync(ds)).Keys);   // a named character of HTML, which the export uses
            var keys = await pg.Store.StringKeysAsync(ds);
            long Id(string context, string raw) => keys[(context, StringKey.Normalise(raw))];
            var abbott = (await pg.Store.GetSourceStringAsync(Id(DScribeArchiveCollector.NameContext, $"Abbott{tag}; Lemuel Francis (1760-1803)")))!;
            Assert.Equal(2, await pg.Store.RecordCountAsync(abbott.Id));                                    // its authority record and the file about him
            Assert.Equal([$"VIAF: {viaf}"], await pg.Store.RecordFieldValuesAsync(abbott.Id, DScribeArchiveCollector.IdentifierField));
            Assert.Contains((DScribeArchiveCollector.FamilyContext, StringKey.Normalise($"Oppe{tag} family")), keys.Keys);
            // a second collect makes nothing new
            await pg.Store.ClearExamplesAsync(ds, DScribeArchiveCollector.AuthoritySystem); await pg.Store.ClearExamplesAsync(ds, DScribeArchiveCollector.DescriptionSystem);
            Assert.Equal(0, (await new DScribeArchiveCollector(pg.Store).CollectAsync(ds, authorities, descriptions, "test-2")).NewStrings);

            var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan"), new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
            // a VIAF number, through the LoC record that says it is in that cluster
            var a = await reconciler.EvaluateAsync(ds, abbott);
            Assert.Equal((Outcome.Accepted, DecisionMethod.Asserted), (a.Outcome, a.AcceptedMethod));
            Assert.Contains($"http://id.loc.gov/authorities/names/n{n}1", a.Accepted!.Uris);
            Assert.Contains(AuthorityUris.Viaf + viaf, a.Accepted.Uris);
            // a ULAN number, directly
            var r = await reconciler.EvaluateAsync(ds, (await pg.Store.GetSourceStringAsync(Id(DScribeArchiveCollector.NameContext, $"Rooker{tag}; Michael (1743-1801)")))!);
            Assert.Equal((Outcome.Accepted, DecisionMethod.Asserted), (r.Outcome, r.AcceptedMethod));
            // a number that names a man of another century: the desk's, with the reason
            var g = await reconciler.EvaluateAsync(ds, (await pg.Store.GetSourceStringAsync(Id(DScribeArchiveCollector.NameContext, $"Guys{tag}; Constantin (1802-1892)")))!);
            Assert.Equal(Outcome.Queued, g.Outcome);
            Assert.Contains("at odds", g.Note);
            // a number the store has nothing for, on no entity of the project: the desk's
            var s = await reconciler.EvaluateAsync(ds, (await pg.Store.GetSourceStringAsync(Id(DScribeArchiveCollector.NameContext, $"Surry{tag}; Nigel W (1936-)")))!);
            Assert.Equal(Outcome.Queued, s.Outcome);
            Assert.Contains("not in the local indexes", s.Note);
        }
        finally { Directory.Delete(dir, true); }
    }
}
