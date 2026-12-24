using LinkedArtNet.Alignment;
using LinkedArtNet.Alignment.Client;
using LinkedArtNet.Alignment.Reconciliation;
using Microsoft.Extensions.DependencyInjection;

namespace LinkedArtNet.Alignment.Api.Tests;

/// <summary>
/// The desk after the second usability run (2026-12-23): a heading's years read one way, a surname and initials searched as such,
/// set-aside strings out of the desk's lists, a third reason for "not a name", and the software's short names in plain words.
/// </summary>
public class DeskAfterRunTwoWordsTests
{
    [Theory]
    [InlineData("Champneys, Basil, 1842-1935", 1842, 1935)]
    [InlineData("Murray, John, -1892", null, 1892)]          // a death alone: it was read as a birth
    [InlineData("Murray, John, d. 1892", null, 1892)]
    [InlineData("Smith, Anne, 1711-", 1711, null)]
    [InlineData("Smith, Anne, b. 1711", 1711, null)]
    [InlineData("Jones, Inigo, 1573-1652, architect", 1573, 1652)]
    [InlineData("Wren, Christopher, Sir, 1632–1723", 1632, 1723)]
    [InlineData("Master of 1518, active 1500-1530", null, null)]   // years of work are not a life
    [InlineData("Brown, John, fl. 1809", null, null)]
    [InlineData("Brown, John, 18th century", null, null)]
    [InlineData("Brown, John", null, null)]
    [InlineData(null, null, null)]
    public void A_headings_years_are_read_one_way(string? heading, int? born, int? died) => Assert.Equal((born, died), HeadingYears.Read(heading));

    [Fact]
    public void What_a_life_was_to_the_records_is_said_and_never_more_than_the_years_say()
    {
        Assert.Equal(("alive at the record of 1863, aged 43", true), HeadingYears.At(1820, 1890, 1863, 1863));
        // a warning beside the button, where the years fit only some of the records or barely fit (a usability run, 2026-12-23: "Earle, C. W.", twice)
        var earle = HeadingYears.At(1836, 1925, 1852, 1885)!.Value;
        Assert.Null(earle.Could);
        Assert.StartsWith("born 1836: 16 at the record of 1852, 49 at that of 1885. Young for it", earle.Says);
        Assert.Contains(HeadingYears.ByRecord, earle.Says);
        var apart = HeadingYears.At(1800, 1890, 1830, 1865)!.Value;
        Assert.True(apart.Could);
        Assert.Contains("The records are 35 years apart", apart.Says);
        Assert.Contains(HeadingYears.ByRecord, apart.Says);
        Assert.Contains(HeadingYears.ByRecord, HeadingYears.At(1820, 1890, 1863, 1900)!.Value.Says);
        Assert.DoesNotContain(HeadingYears.ByRecord, HeadingYears.At(1820, 1890, 1863, 1870)!.Value.Says);
        Assert.Equal(("born 1836: 16 at the record of 1852. Young for it, or another person of the name", (bool?)null), HeadingYears.At(1836, 1925, 1852, 1852));
        Assert.Equal(("died 1835, before the records of 1948 to 1950", false), HeadingYears.At(1752, 1835, 1948, 1950));
        Assert.Equal(("born 1942, a child at the record of 1950", false), HeadingYears.At(1942, null, 1950, 1950));
        Assert.Equal(("born 1960, after the record of 1950", false), HeadingYears.At(1960, null, 1950, 1950));
        // a death alone, before the record: said; after it: only what is known
        Assert.Equal(("died 1892, before the record of 1900", false), HeadingYears.At(null, 1892, 1900, 1900));
        Assert.Equal(("died 1892, after the record of 1880; no birth given", (bool?)null), HeadingYears.At(null, 1892, 1880, 1880));
        // some records and not others is not "could not have": a later edition is by a dead author
        Assert.Null(HeadingYears.At(1820, 1890, 1863, 1900)!.Value.Could);
        Assert.Null(HeadingYears.At(1850, 1920, 1860, 1900)!.Value.Could);
        Assert.Null(HeadingYears.At(null, null, 1863, 1863));
    }

    [Theory]
    [InlineData("Champneys, B", "Champneys", "b")]
    [InlineData("Bryce, D.", "Bryce", "d")]
    [InlineData("Pearson, J. L.", "Pearson", "jl")]
    [InlineData("Pearson, J.L.", "Pearson", "jl")]
    [InlineData("St Aubyn, J. P.", "St Aubyn", "jp")]
    public void A_surname_and_initials_is_read_as_such(string text, string surname, string initials)
    {
        var read = ReviewService.SurnameAndInitials(text);
        Assert.NotNull(read);
        Assert.Equal((surname, initials), (read.Value.Surname, new string([.. read.Value.Initials])));
    }

    [Theory]
    [InlineData("Champneys, Basil")]
    [InlineData("Royal Institute of British Architects")]
    [InlineData("London")]
    [InlineData("Smith, John, 1781-1852")]
    [InlineData("B")]
    public void Other_text_is_not_a_surname_and_initials(string text) => Assert.Null(ReviewService.SurnameAndInitials(text));

    [Theory]
    [InlineData("Champneys, Basil, 1842-1935", "Champneys", "b", true)]
    [InlineData("Basil Champneys", "Champneys", "b", true)]                 // a name in its spoken order
    [InlineData("Champneys, Amian L. (Amian Lister), 1879-1951", "Champneys", "b", false)]
    [InlineData("Champneys-Smith, Basil", "Champneys", "b", false)]         // another surname
    [InlineData("Pearson, John Loughborough, 1817-1897", "Pearson", "jl", true)]
    [InlineData("Pearson, John, 1613-1686", "Pearson", "jl", true)]         // one forename given: the second initial has nothing to deny it
    [InlineData("Pearson, John Andrew", "Pearson", "jl", false)]
    [InlineData("Pearson, Lionel", "Pearson", "jl", false)]
    [InlineData("Pearson", "Pearson", "j", false)]
    [InlineData("Thomson, active 1681", "Thomson", "a", false)]              // a forename begins with a capital
    public void A_heading_fits_the_initials_or_does_not(string heading, string surname, string initials, bool fits) =>
        Assert.Equal(fits, ReviewService.FitsInitials(heading, surname, [.. initials]));

    [Fact]
    public void The_more_initials_a_heading_bears_out_the_sooner_it_comes()
    {
        Assert.Equal(2, ReviewService.InitialsBorneOut("Pearson, John Loughborough, 1817-1897", "Pearson", ['j', 'l']));
        Assert.Equal(1, ReviewService.InitialsBorneOut("Pearson, John, 1613-1686", "Pearson", ['j', 'l']));
        Assert.Equal(0, ReviewService.InitialsBorneOut("Pearson, Lionel", "Pearson", ['j', 'l']));
    }

    [Fact]
    public void The_softwares_short_names_have_plain_words()
    {
        foreach (var method in new[] { "queued", "minted", "vote", "single", "exact-single", "exact-name", "cited", "asserted", "work", "override", "human", "not-a-name", "by-record", "list", "composite", "house", "imported" })
        {
            Assert.NotEqual(method, PlainWords.Method(method));
            Assert.StartsWith(method + " (", PlainWords.MethodWithWords(method));
        }
        Assert.Equal("a-method-of-tomorrow", PlainWords.MethodWithWords("a-method-of-tomorrow"));
        Assert.Equal("not decided", PlainWords.MethodWithWords(null));
        Assert.Equal("matching the names against the authority files", PlainWords.Step("reconcile"));
        Assert.Equal("a-step-of-tomorrow", PlainWords.Step("a-step-of-tomorrow"));
        Assert.Equal("starting", PlainWords.Step(null));
    }

}

/// <summary>The same, through the API and the store.</summary>
[Collection("api")]
public class DeskAfterRunTwoTests(ApiFixture fixture)
{
    [ApiFact]
    public async Task A_string_set_aside_leaves_the_desks_lists_and_a_skipped_one_does_not()
    {
        var api = fixture.Client();
        var key = "sa-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Set aside", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Zzyzzogeton, Aloysius", "Zzyzzogeton, Barnaby", "Zzyzzogeton, Cuthbert" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        var ids = (await api.VariantsAsync("rita", key, "Zzyzzogeton")).Groups.SelectMany(g => g.Strings).OrderBy(s => s.Text, StringComparer.Ordinal).Select(s => s.Id).ToList();
        Assert.Equal(3, ids.Count);
        var (first, second, third) = (ids[0], ids[1], ids[2]);
        var list = (await api.DeskCardAsync("rita", key, id: first)).Item!.Decision.Method;
        Assert.Equal(3, (await api.DeskCardAsync("rita", key, method: list)).Queue.Sum(q => q.Count));

        // set aside with a question: out of the list's count and out of its walk, on the page of what is set aside, and still a card by its id
        Assert.Contains("will not bring it round again", (await api.DeskActAsync("rita", key, first, "set-aside", new DeskAct(Text: "which of the brothers?", List: list))).Said);
        var front = await api.DeskCardAsync("rita", key, method: list);
        Assert.Equal(2, front.Queue.Sum(q => q.Count));
        Assert.Equal(second, front.Item!.String.Id);
        Assert.Equal(third, (await api.DeskCardAsync("rita", key, method: list, after: second)).Item!.String.Id);
        var pastTheEnd = await api.DeskCardAsync("rita", key, method: list, after: third);
        Assert.Equal(second, pastTheEnd.Item!.String.Id);   // the list begins again without the one set aside
        Assert.Contains((await api.SetAsideAsync("rita", key)).Questions, s => s.Id == first);
        Assert.Equal(first, (await api.DeskCardAsync("rita", key, id: first)).Item!.String.Id);

        // skipped with no reason: still in the list and its count, at the back
        await api.DeskActAsync("rita", key, second, "skip", new DeskAct(List: list));
        front = await api.DeskCardAsync("rita", key, method: list);
        Assert.Equal(2, front.Queue.Sum(q => q.Count));
        Assert.Equal(third, front.Item!.String.Id);
        Assert.Equal(second, (await api.DeskCardAsync("rita", key, method: list, after: third)).Item!.String.Id);

        // the front page counts the set aside apart, within those that wait (where the list is the waiting one)
        var standing = await api.StandingAsync("rita", key);
        Assert.Equal(list == "queued" ? 1 : 0, standing.SetAside);
        Assert.True(standing.SetAside <= standing.Waiting);
        // and the names by field are those that wait for the next person: the one set aside is not among them (a usability run,
        // 2026-12-23: "The desk 2 ... person 2" with nothing in the desk's list)
        Assert.Equal(standing.Waiting - standing.SetAside, standing.WaitingByField.Sum(f => f.Strings));

        // put back in its place, it is in the list again
        Assert.Equal("Back in its place.", (await api.DeskActAsync("rita", key, first, "unskip")).Said);
        Assert.Equal(3, (await api.DeskCardAsync("rita", key, method: list)).Queue.Sum(q => q.Count));
        Assert.Equal(first, (await api.DeskCardAsync("rita", key, method: list)).Item!.String.Id);
        Assert.Equal(0, (await api.StandingAsync("rita", key)).SetAside);
    }

    [ApiFact]
    public async Task A_cataloguers_convention_is_not_a_name_and_may_join_the_projects_list()
    {
        var api = fixture.Client();
        var key = "cv-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Convention", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Printed for the author", "Privately printed", "Qq" }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        async Task<long> Id(string seed) => (await api.VariantsAsync("rita", key, seed)).Groups.SelectMany(g => g.Strings).Single(s => s.Text == seed).Id;
        var (author, privately, slip) = (await Id("Printed for the author"), await Id("Privately printed"), await Id("Qq"));
        async Task<List<string>> ListedAsync() => ProjectManifest.FromJson((await fixture.Store.GetProjectAsync(key))!.ManifestJson!).NotNames;
        var before = await ListedAsync();

        // the reason alone: decided, the card says which, nothing raised for the cataloguers, the project's list as it was
        var done = await api.DeskActAsync("rita", key, privately, "not-a-name", new DeskAct(Reason: DeskWords.Convention));
        Assert.StartsWith("Decided: not a name, a cataloguer's convention that names nobody.", done.Said);
        Assert.DoesNotContain("project's list", done.Said);
        var card = await api.DeskCardAsync("rita", key, id: privately);
        Assert.Equal(("not-a-name", DeskWords.Convention), (card.Item!.Decision.Method, card.Item.Decision.NotANameReason));
        Assert.Empty(card.Logged);
        Assert.Equal(before, await ListedAsync());

        // with "always": the form joins the project's list, once, and the rules then read it so
        done = await api.DeskActAsync("rita", key, author, "not-a-name", new DeskAct(Reason: DeskWords.Convention, Always: true));
        Assert.Contains("The form is on the project's list of strings that are not names", done.Said);
        Assert.Equal([.. before, "Printed for the author"], await ListedAsync());
        Assert.True((await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!.Reconciler.IsNotName("[printed for the author]"));
        // and that is no saving of rules to the front page: the form decided the name it was said of (found 2026-12-24)
        Assert.Null((await api.StandingAsync("rita", key)).Since?.RulesSaved);

        // a record that wants fixing is one record's slip: never listed, whatever is asked
        done = await api.DeskActAsync("rita", key, slip, "not-a-name", new DeskAct(Reason: DeskWords.RecordWantsFixing, Always: true));
        Assert.DoesNotContain("project's list", done.Said);
        Assert.Equal([.. before, "Printed for the author"], await ListedAsync());

        // a reason that is none of the three is refused
        Assert.Equal(System.Net.HttpStatusCode.Conflict, (await Assert.ThrowsAsync<AlignmentApiException>(() => api.DeskActAsync("rita", key, slip, "not-a-name", new DeskAct(Reason: "because")))).Status);
    }

    [ApiFact]
    public async Task A_search_by_surname_and_initials_finds_the_projects_own_person()
    {
        var api = fixture.Client();
        var key = "in-" + Guid.NewGuid().ToString("N")[..10];
        await api.MakeProjectAsync("owner", new(key, "Initials", $"https://data.example.org/{key}/"));
        foreach (var name in new[] { "Zzyzzogeton, Basil, 1842-1935", "Zzyzzogeton, Amian", "Zzyzzogeton, B." }) await fixture.Store.CollectAsync(key, "names", name);
        var project = (await fixture.Factory.Services.GetRequiredService<ProjectServices>().GetAsync(key))!;
        await project.Reconciler.RunAsync(key);
        await api.SetMemberAsync("owner", key, "rita", "reviewer");
        var strings = (await api.VariantsAsync("rita", key, "Zzyzzogeton")).Groups.SelectMany(g => g.Strings).ToList();
        long Id(string text) => strings.Single(s => s.Text == text).Id;
        var basil = (await api.DeskActAsync("rita", key, Id("Zzyzzogeton, Basil, 1842-1935"), "local", new DeskAct(Label: "Zzyzzogeton, Basil, 1842-1935", Class: "person"))).Entity!;
        var amian = (await api.DeskActAsync("rita", key, Id("Zzyzzogeton, Amian"), "local", new DeskAct(Label: "Zzyzzogeton, Amian", Class: "person"))).Entity!;

        var card = await api.DeskCardAsync("rita", key, id: Id("Zzyzzogeton, B."), q: "Zzyzzogeton, B");
        Assert.Equal("Zzyzzogeton, B.", card.ByInitials);
        Assert.Contains(card.EntityMatches, m => m.Entity.Id == basil.Id);
        Assert.DoesNotContain(card.EntityMatches, m => m.Entity.Id == amian.Id);
        // a search that is not a surname and initials says nothing of initials
        Assert.Null((await api.DeskCardAsync("rita", key, id: Id("Zzyzzogeton, B."), q: "Zzyzzogeton")).ByInitials);
    }
}
