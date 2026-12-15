using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>The country a body's heading names, against where a name's records were published: a caution on the card, never a rule.</summary>
public class HeadingCountryTests
{
    [Theory]
    [InlineData("Stationery Office (Great Britain)", "Great Britain")]
    [InlineData("Ireland. Stationery Office", "Ireland")]
    [InlineData("Richmond (N.Z.). Borough Council", "New Zealand")]
    [InlineData("National Sporting Library and Museum (U.S.)", "the United States")]
    [InlineData("Methuen & Co.", null)]
    [InlineData("Smith, John (Firm)", null)]
    public void The_country_is_read_from_the_heading(string heading, string? country) => Assert.Equal(country, HeadingCountry.Of(heading));

    [Fact]
    public void Most_records_published_in_another_country_is_said()
    {
        (string, string?, int)[] dublin = [("Dublin", "Dublin, Ireland, Europe, World", 11), ("Edinburgh", "Edinburgh, Scotland, United Kingdom, Europe, World", 1), ("s.l.", null, 3)];
        var said = HeadingCountry.Caution("Stationery Office (Great Britain)", dublin);
        Assert.Equal("This heading names Great Britain. 11 of the 12 records whose place of publication is known were published elsewhere: Dublin (11).", said);
        Assert.Null(HeadingCountry.Caution("Ireland. Stationery Office", dublin));
        // Belfast is not in Ireland as a heading means it, nor in Great Britain; half and half says nothing; no known place says nothing
        Assert.NotNull(HeadingCountry.Caution("Ireland. Ordnance Survey", [("Belfast", "Belfast, Northern Ireland, United Kingdom, Europe, World", 2)]));
        Assert.Null(HeadingCountry.Caution("Stationery Office (Great Britain)", [("Dublin", "Dublin, Ireland, Europe, World", 1), ("London", "London, England, United Kingdom, Europe, World", 1)]));
        Assert.Null(HeadingCountry.Caution("Stationery Office (Great Britain)", [("s.l.", null, 4)]));
        Assert.Null(HeadingCountry.Caution("Methuen & Co.", dublin));
    }
}
