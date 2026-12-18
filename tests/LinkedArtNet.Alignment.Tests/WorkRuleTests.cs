using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

/// <summary>The parts of the rule for the one a work's record names that guard against a namesake (the owner's caution, 2026-12-18).</summary>
public class WorkRuleTests
{
    [Theory]
    // a forename in full is the heading's forename in full
    [InlineData("Luzio, Alessandro", "Luzio, Alessandro, 1857-1946", true)]
    [InlineData("Hind, C. Lewis", "Hind, C. Lewis (Charles Lewis), 1862-1927", true)]
    [InlineData("Marsh, Edward", "Marsh, Edward Howard, Sir, 1872-1953", true)]
    [InlineData("Shepherd, Elizabeth", "Shepherd, Elizabeth J., 1960-", true)]
    [InlineData("MacKenzie, John MacDonald", "MacKenzie, John M. (John MacDonald), 1943-", true)]
    // an initial is not agreement: another person of the surname shares it
    [InlineData("Smith, John", "Smith, James, 1950-", false)]
    [InlineData("Lightbown, Ronald W", "Lightbown, R. W.", false)]
    [InlineData("Harrison, S", "Harrison, S.", false)]
    // nor is a forename spelt otherwise
    [InlineData("Hicks, Carolina", "Hicks, Carola", false)]
    [InlineData("Gross, Hans", "Gross, Hanns, 1928-", false)]
    [InlineData("Richter, John Paul", "Richter, Jean Paul, 1847-1937", false)]
    // initials alone agree only where they account for every name of the heading
    [InlineData("Tait, A A", "Tait, A. A. (Alan Andrew), 1938-", true)]
    [InlineData("Hill, J W", "Hill, B. J. W. (Barrington Julian Warren)", false)]
    [InlineData("Smith, John", "Jones, John", false)]
    public void A_name_agrees_by_a_forename_in_full_not_by_an_initial(string name, string heading, bool agrees) =>
        Assert.Equal(agrees, WorkRule.NameAgrees(name, heading));

    [Theory]
    [InlineData("Demolishing Whitehall : Leslie Martin, Harold Wilson and the architecture of white heat", "Thornton, Stephen", true)]
    [InlineData("English ironwork of the seventeenth and eighteenth centuries", "Gardner, John Starkie", true)]
    [InlineData("Romanticism and illustration", "Matthews, Susan", true)]
    // what kind of book it is, or the sitter's name, ties it to no one author
    [InlineData("Paintings and drawings", "Smith, John", false)]
    [InlineData("Selected poems", "Smith, John", false)]
    [InlineData("Lucian Freud", "Dawson, David", false)]
    [InlineData("Sarah Lucas : after 2005, before 2012", "Lucas, Sarah", false)]
    [InlineData("A short history of English painting", "Underwood, Eric", false)]
    public void A_title_ties_a_record_to_an_author_only_when_a_namesake_would_not_share_it(string title, string name, bool distinctive) =>
        Assert.Equal(distinctive, WorkRule.Distinctive(title, name));

    [Theory]
    [InlineData("Kemp, Brian, 1937-", true, 1937, null)]
    [InlineData("Luzio, Alessandro, 1857-1946", true, 1857, 1946)]
    [InlineData("Wilson, Henry, active 1834", true, null, null)]
    [InlineData("Macaulay, James", false, null, null)]
    [InlineData("Williams, David, 1938 May 22-", true, 1938, null)]
    public void A_headings_years_are_read_and_years_of_activity_are_no_birth(string label, bool dated, int? born, int? died) =>
        Assert.Equal((dated, born, died), WorkRule.Years(label));
}
