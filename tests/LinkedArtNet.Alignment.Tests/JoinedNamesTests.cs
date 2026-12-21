using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

public sealed class JoinedNamesTests
{
    private static readonly PartsRule Rule = new PartsRuleJson(PartsShape.List, ";", Joined: true, ForBy: true,
        Stated: new() { ["Pallant House and Josh Lilley"] = ["Pallant House", "Josh Lilley"], ["A ; B"] = ["A ; B"] }).ToRule(new ProjectManifest().Joiners);

    [Theory]
    [InlineData("Tate Gallery published in association with Thames and Hudson", "Tate Gallery|Thames and Hudson")]
    [InlineData("Merrell Holberton in association with Irish Museum of Modern Art and Tate Gallery St Ives", "Merrell Holberton|Irish Museum of Modern Art and Tate Gallery St Ives")]
    [InlineData("Phaidon, in association with the Talbot Rice Art Centre", "Phaidon|Talbot Rice Art Centre")]
    [InlineData("Lund Humphries in association with The Bodley Head", "Lund Humphries|The Bodley Head")]
    [InlineData("Published for the Paul Mellon Centre for Studies in British Art by Yale University Press", "Yale University Press|Paul Mellon Centre for Studies in British Art")]
    [InlineData("Tate ; Ipswich Borough Council in conjunction with Lund Humphries", "Tate|Ipswich Borough Council|Lund Humphries")]
    [InlineData("Thames and Hudson", "Thames and Hudson")]
    [InlineData("published in association with The Society of the Faith", "published in association with The Society of the Faith")]
    [InlineData("Printed for the author", "Printed for the author")]
    [InlineData("Pallant House and Josh Lilley", "Pallant House|Josh Lilley")]       // a person said so
    [InlineData("A ; B", "A ; B")]                                                     // a person said it is one
    public void A_list_is_cut_at_a_joining_phrase_and_as_for_X_by_Y_and_never_at_and_by_rule(string written, string members) =>
        Assert.Equal(members.Split('|'), Rule.Pieces(written));

    [Fact]
    public void A_field_whose_rule_does_not_say_so_is_cut_at_its_separator_alone() =>
        Assert.Equal(["Tate Gallery in association with Thames and Hudson"], new PartsRuleJson(PartsShape.List, ";").ToRule(new ProjectManifest().Joiners).Pieces("Tate Gallery in association with Thames and Hudson"));

    [Theory]
    [InlineData("Irish Museum of Modern Art and Tate Gallery St Ives", "Irish Museum of Modern Art|Tate Gallery St Ives")]
    [InlineData("Thames and Hudson", "Thames and Hudson")]                                          // known whole
    [InlineData("Sir John Soane's Museum and the Bank of England", "Sir John Soane's Museum and the Bank of England")]   // one side is not known
    [InlineData("the Talbot Rice Art Centre, the University of Edinburgh and the Tate Gallery", "Talbot Rice Art Centre|University of Edinburgh|Tate Gallery")]
    [InlineData("Guildhall Art Gallery, City of London", "Guildhall Art Gallery, City of London")]   // a comma with no "and" is a body and its place
    public void A_side_is_cut_at_and_only_where_every_piece_is_known(string side, string members)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Irish Museum of Modern Art", "Tate Gallery St Ives", "Thames and Hudson", "Sir John Soane's Museum", "Talbot Rice Art Centre", "University of Edinburgh", "Tate Gallery", "Guildhall Art Gallery", "City of London" };
        Assert.Equal(members.Split('|'), JoinedNames.CutAtAnd(side, n => known.Contains(n.StartsWith("the ", StringComparison.OrdinalIgnoreCase) ? n[4..] : n)));
    }
}
