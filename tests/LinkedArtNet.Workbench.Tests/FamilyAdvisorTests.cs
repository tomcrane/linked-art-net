using LinkedArtNet.Alignment.Reconciliation;
using LinkedArtNet.Workbench.Services;
using Microsoft.Extensions.Configuration;

namespace LinkedArtNet.Workbench.Tests;

public class FamilyAdvisorTests
{
    [Fact]
    public void The_helpers_answer_is_read_by_the_names_numbers()
    {
        FamilyName Name(string folded, string raw, int records) => new(folded, raw, [1], ["publisher"], records, false);
        var family = new Family(["national gallery"], [Name("national gallery", "National Gallery", 181), Name("national gallery great britain", "National Gallery (Great Britain)", 30),
            Name("national gallery of art", "National Gallery of Art", 67), Name("national gallery of art washington", "National Gallery of Art, Washington", 16), Name("gallery national of nowhere", "Gallery National", 1)]);
        var advisor = new FamilyAdvisor(new ConfigurationBuilder().Build());
        Assert.Equal("claude-opus-5-5", advisor.Model);
        var advice = advisor.Parse(family,
            """
            {"summary":"Two galleries.","things":[{"label":"National Gallery (London)","names":[1,2],"reason":"The London gallery, with LoC's qualifier."},
              {"label":"National Gallery of Art (Washington)","names":[3,4,4,99],"reason":"Washington."},{"label":"One alone","names":[5],"reason":"x"}],
             "apart":[{"name":1,"reason":"already placed"}],"not_of_family":[{"name":5,"reason":"A stray."}],"also_look_for":["NG"],"by_place":""}
            """);
        Assert.Null(advice.Failed);
        Assert.Equal(2, advice.Things.Count);                                             // a thing of one name is no thing
        Assert.Equal(["national gallery", "national gallery great britain"], advice.Things[0].Names);
        Assert.Equal(2, advice.Things[1].Names.Count);                                    // a number given twice, and one out of range, are dropped
        Assert.Empty(advice.Apart);                                                       // a name answered twice keeps its first answer
        Assert.Equal("gallery national of nowhere", advice.NotOfFamily.Single().Name);
        Assert.Equal(["NG"], advice.AlsoLookFor);
        Assert.NotNull(advisor.Parse(family, "not json").Failed);
        // one model checks the other: the second answer says where it differs
        Assert.Equal("claude-fable-5-2", advisor.Other(advice.Model));
        Assert.Equal("claude-opus-5-5", advisor.Other("claude-fable-5-2"));
        var second = advisor.Parse(family, """{"summary":"s","things":[],"apart":[],"not_of_family":[],"also_look_for":[],"by_place":"","changes":["Name 2 is the same body as name 1, not apart."]}""", "claude-fable-5-2") with { Checked = advice };
        Assert.Equal("claude-fable-5-2", second.Model);
        Assert.Single(second.Changes);
        // whether a check moved a name is worked out from the two answers, whatever either says in prose
        Assert.Equal(5, second.SortedOtherwise().Count);                       // it put nothing together and ruled nothing out: four names of two things, and the stray
        Assert.Empty((advice with { Checked = advice }).SortedOtherwise());   // the same sorting: no name moved
        Assert.Equal(advice.Sorting(), (advice with { Summary = "said otherwise" }).Sorting());
        Assert.Single((second with { Checked = advice }).Before());
        Assert.Equal(4, second.SortedOtherwise(whatIsKept: true).Count);       // the stray is in no thing either way: kept alike
        // one name leaves a thing of four: that name is what moved, not the three it left
        var four = advisor.Parse(family, """{"summary":"s","things":[{"label":"x","names":[1,2,3,4],"reason":"r"}],"apart":[],"not_of_family":[],"also_look_for":[],"by_place":"","changes":[]}""");
        var three = advisor.Parse(family, """{"summary":"s","things":[{"label":"x","names":[1,2,3],"reason":"r"}],"apart":[{"name":4,"reason":"r"}],"not_of_family":[],"also_look_for":[],"by_place":"","changes":[]}""") with { Checked = four };
        Assert.Equal(["national gallery of art washington"], three.SortedOtherwise(whatIsKept: true));
        Assert.Empty(advice.Changes);
        var found = advisor.Parse(family, """{"summary":"s","things":[],"apart":[],"not_of_family":[],"also_look_for":[],"by_place":"","changes":[],"records_to_check":[{"name":1,"place":"Prague","probably":"National Gallery in Prague","reason":"Published there."},{"name":77,"place":"x","probably":"y","reason":"z"}]}""");
        Assert.Equal(new AdvisedRecords("national gallery", "Prague", "National Gallery in Prague", "Published there."), found.Records.Single());
        // how the bodies are connected: by the names' numbers, a body outside the names by its label; a relation of a name to itself is dropped
        var related = advisor.Parse(family, """{"summary":"s","things":[],"apart":[],"not_of_family":[],"also_look_for":[],"by_place":"","changes":[],"records_to_check":[],"relations":[{"from":3,"kind":"part_of","to":null,"to_label":"Smithsonian Institution","when":"until 1937","reason":"From general knowledge."},{"from":1,"kind":"succeeded_by","to":2,"to_label":"National Gallery (Great Britain)","when":"","reason":"r"},{"from":1,"kind":"nonsense","to":4,"to_label":"x","when":"","reason":"r"},{"from":2,"kind":"renamed_to","to":2,"to_label":"itself","when":"","reason":"r"}]}""");
        Assert.Equal(3, related.Relations.Count);
        Assert.Equal(("national gallery of art", "part_of", (string?)null, "Smithsonian Institution", "until 1937"), (related.Relations[0].From, related.Relations[0].Kind, related.Relations[0].To, related.Relations[0].ToLabel, related.Relations[0].When));
        Assert.Equal("national gallery great britain", related.Relations[1].To);
        Assert.Equal("other", related.Relations[2].Kind);                               // a kind not of the list
        Assert.Equal(("National Gallery of Art", "Smithsonian Institution"), (related.Relations[0].FromLabel, related.Relations[0].ToLabel));   // the names as written
        Assert.Equal("National Gallery (Great Britain)", related.Relations[1].ToLabel);
        Assert.Equal("was taken over by", FamilyRelation.SaysBack("absorbed"));
        Assert.False(related.Relations[0].Checked);                                     // a helper's word is unchecked
        Assert.Equal(related.Relations.Count, System.Text.Json.JsonSerializer.Deserialize<FamilyAdvice>(System.Text.Json.JsonSerializer.Serialize(related))!.Relations.Count);
        // an answer is written and read back whole, the answer it checked with it (it is kept in the store across a restart)
        var back = System.Text.Json.JsonSerializer.Deserialize<FamilyAdvice>(System.Text.Json.JsonSerializer.Serialize(second))!;
        Assert.Equal(second.Changes, back.Changes);
        Assert.Equal(advice.Things[0].Names, back.Checked!.Things[0].Names);
        Assert.Equal("gallery national of nowhere", back.Checked.NotOfFamily.Single().Name);
    }
}
