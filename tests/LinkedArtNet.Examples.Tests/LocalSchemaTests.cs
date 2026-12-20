using LinkedArtNet.Examples;

namespace LinkedArtNet.Examples.Tests;

/// <summary>
/// The local schema (schemas/linked-art/local/changes.json): the published 1.0 schemas with a short list of changes of our own.
/// Each change is shown by a document the published schema refuses and the local one takes, and a plain fault is still refused.
/// </summary>
public class LocalSchemaTests
{
    private static readonly Lazy<(SchemaValidation Schema, IReadOnlyList<SchemaValidation.LocalChange> Changes)> Local =
        new(() => SchemaValidation.LoadLocal(TestPaths.Schemas, Path.Combine(Path.GetDirectoryName(TestPaths.Schemas)!, "local", "changes.json")));

    // one body followed by another, as Rob Sanderson recommended (docs/upstream-issues.md section 7): the successor's Formation
    // caused by the predecessor's Dissolution
    private const string Successor = """
        {"@context": "https://linked.art/ns/v1/linked-art.json", "id": "https://example.org/group/2", "type": "Group", "_label": "The later body",
         "formed_by": {"id": "https://example.org/group/2/formation", "type": "Formation",
           "caused_by": [{"id": "https://example.org/group/1/dissolution", "type": "Dissolution", "_label": "The end of the earlier body"}]}}
        """;

    private const string Period = """
        {"@context": "https://linked.art/ns/v1/linked-art.json", "id": "https://example.org/period/1", "type": "Period", "_label": "A period",
         "equivalent": [{"id": "http://vocab.getty.edu/aat/300404514", "type": "Period", "_label": "The same period elsewhere"}]}
        """;

    [Fact]
    public void Every_change_is_applied_and_explained()
    {
        Assert.NotEmpty(Local.Value.Changes);
        Assert.All(Local.Value.Changes, c => Assert.False(string.IsNullOrWhiteSpace(c.Why)));
    }

    [Theory]
    [InlineData(Successor)]
    [InlineData(Period)]
    public void A_shape_the_published_schema_refuses_passes_the_local_one(string json)
    {
        Assert.NotEmpty(ExampleTests.Schemas.Value.Errors(json));
        Assert.Empty(Local.Value.Schema.Errors(json));
    }

    [Fact]
    public void A_fault_is_still_a_fault()
    {
        var wrong = Successor.Replace("\"type\": \"Dissolution\"", "\"type\": \"Person\"");
        Assert.NotEmpty(Local.Value.Schema.Errors(wrong));
        Assert.NotEmpty(Local.Value.Schema.Errors(Successor.Replace("\"_label\": \"The later body\"", "\"nonsense\": 1")));
    }
}
