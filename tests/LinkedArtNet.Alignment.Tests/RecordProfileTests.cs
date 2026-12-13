using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

public class RecordProfileTests
{
    private static ProfiledRecord Rec(int n, string date, string place, string subject, string author = "Example, A") =>
        new("lib", n.ToString(), "Title " + n, date, new Dictionary<string, IReadOnlyList<string>>
        {
            ["title"] = ["Title " + n], ["year"] = [date], ["place"] = [place], ["subject"] = [subject, "Art"], ["author"] = [author],
        });

    [Fact]
    public void Too_few_records_have_no_profile() =>
        Assert.Null(RecordProfile.Of([Rec(1, "1990", "London", "Painting"), Rec(2, "1991", "London", "Painting"), Rec(3, "1992", "Paris", "Sculpture")], 3, "author"));

    [Fact]
    public void A_profile_counts_what_the_other_fields_say_and_names_the_record_dated_far_from_the_rest()
    {
        var records = new List<ProfiledRecord>
        {
            Rec(1, "1990", "London", "Painting"), Rec(2, "[1991?]", "London", "Painting"), Rec(3, "1992", "London", "Sculpture"),
            Rec(4, "c1994", "Paris", "Painting"), Rec(5, "1995", "London", "Drawing"), Rec(6, "1869", "Leipzig", "Theology"),
        };
        var p = RecordProfile.Of(records, 6, "author")!;
        Assert.Equal((6, 1869, 1995, 6), (p.Read, p.From, p.To, p.Dated));
        // the string's own field, the title no two records share and the field that only repeats the date are left out
        Assert.Equal(["place", "subject"], p.Fields.Select(f => f.Field).Order());
        var place = p.Fields.Single(f => f.Field == "place");
        Assert.Equal(("London", 4), place.Top[0]);
        Assert.Equal(3, place.Distinct);
        Assert.Equal(("Art", 6), p.Fields.Single(f => f.Field == "subject").Top[0]);
        var apart = Assert.Single(p.Apart);
        Assert.Equal("6", apart.RecordId);
        Assert.Equal("dated 1869, where the rest are 1990 to 1995", apart.Why);
    }

    [Fact]
    public void Dates_spread_evenly_set_no_record_apart()
    {
        var records = Enumerable.Range(0, 8).Select(i => Rec(i, (1950 + i * 9).ToString(), "London", "Painting")).ToList();
        Assert.Empty(RecordProfile.Of(records, 8, "author")!.Apart);
    }
}
