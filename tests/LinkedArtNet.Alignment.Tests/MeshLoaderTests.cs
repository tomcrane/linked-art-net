using System.Text.Json;
using LinkedArtNet.Alignment.Authorities;

namespace LinkedArtNet.Alignment.Tests;

public class MeshLoaderTests
{
    // a descriptor as the yearly file writes it (addresses with the edition's year), cut down; a qualifier; a supplementary record
    private const string File = """
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://id.nlm.nih.gov/mesh/vocab#TopicalDescriptor> .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://www.w3.org/2000/01/rdf-schema#label> "Genetics"@en .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#identifier> "D005823" .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#preferredConcept> <http://id.nlm.nih.gov/mesh/2027/M0009137> .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#concept> <http://id.nlm.nih.gov/mesh/2027/M0009999> .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#broaderDescriptor> <http://id.nlm.nih.gov/mesh/2027/D001695> .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#treeNumber> <http://id.nlm.nih.gov/mesh/2027/H01.158.273.343> .
        <http://id.nlm.nih.gov/mesh/2027/D005823> <http://id.nlm.nih.gov/mesh/vocab#allowableQualifier> <http://id.nlm.nih.gov/mesh/2027/Q000266> .
        <http://id.nlm.nih.gov/mesh/2027/M0009137> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://id.nlm.nih.gov/mesh/vocab#Concept> .
        <http://id.nlm.nih.gov/mesh/2027/M0009137> <http://id.nlm.nih.gov/mesh/vocab#scopeNote> "The branch of science concerned with heredity."@en .
        <http://id.nlm.nih.gov/mesh/2027/M0009137> <http://id.nlm.nih.gov/mesh/vocab#preferredTerm> <http://id.nlm.nih.gov/mesh/2027/T017608> .
        <http://id.nlm.nih.gov/mesh/2027/M0009999> <http://id.nlm.nih.gov/mesh/vocab#term> <http://id.nlm.nih.gov/mesh/2027/T000001> .
        <http://id.nlm.nih.gov/mesh/2027/M0009999> <http://id.nlm.nih.gov/mesh/vocab#scopeNote> "A narrower sense."@en .
        <http://id.nlm.nih.gov/mesh/2027/T017608> <http://id.nlm.nih.gov/mesh/vocab#prefLabel> "Genetics"@en .
        <http://id.nlm.nih.gov/mesh/2027/T000001> <http://id.nlm.nih.gov/mesh/vocab#prefLabel> "Heredity, Study of"@en .
        <http://id.nlm.nih.gov/mesh/2027/T000001> <http://id.nlm.nih.gov/mesh/vocab#altLabel> "Study of Heredity"@en .
        <http://id.nlm.nih.gov/mesh/2027/T999999> <http://id.nlm.nih.gov/mesh/vocab#prefLabel> "A term of no descriptor here"@en .
        <http://id.nlm.nih.gov/mesh/2027/Q000266> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://id.nlm.nih.gov/mesh/vocab#Qualifier> .
        <http://id.nlm.nih.gov/mesh/2027/Q000266> <http://www.w3.org/2000/01/rdf-schema#label> "history"@en .
        <http://id.nlm.nih.gov/mesh/2027/D008131> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://id.nlm.nih.gov/mesh/vocab#GeographicalDescriptor> .
        <http://id.nlm.nih.gov/mesh/2027/D008131> <http://www.w3.org/2000/01/rdf-schema#label> "London"@en .
        <http://id.nlm.nih.gov/mesh/2027/C000001> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://id.nlm.nih.gov/mesh/vocab#SCR_Chemical> .
        <http://id.nlm.nih.gov/mesh/2027/C000001> <http://www.w3.org/2000/01/rdf-schema#label> "a substance"@en .
        <http://id.nlm.nih.gov/mesh/2027/D000000> <http://www.w3.org/2000/01/rdf-schema#label> "A label with no class"@en .
        """;

    [Fact]
    public void A_descriptor_is_a_record_under_the_address_without_a_year_with_its_entry_terms_as_labels()
    {
        var (records, triples, leftOut, edition) = MeshLoader.Read(NTriples.ReadText(File), DateTimeOffset.UtcNow, null);
        Assert.Equal(24, triples);
        Assert.Equal("2027", edition);
        Assert.Equal(1, leftOut);   // the supplementary record: counted, not loaded
        Assert.Equal(["http://id.nlm.nih.gov/mesh/D005823", "http://id.nlm.nih.gov/mesh/D008131", "http://id.nlm.nih.gov/mesh/Q000266"], records.Select(r => r.Uri));
        var genetics = records[0];
        Assert.Equal(("mesh", "Genetics", "Type", "2027"), (genetics.Source, genetics.Label, genetics.Type, genetics.SourceVersion));
        // its own label once, then the terms of its concepts, a narrower concept's among them; no term of another record
        Assert.Equal(["Genetics", "Heredity, Study of", "Study of Heredity"], genetics.Labels);
        var data = JsonDocument.Parse(genetics.DataJson!).RootElement;
        Assert.Equal("TopicalDescriptor", data.GetProperty("kind").GetString());
        Assert.Equal("H01.158.273.343", data.GetProperty("treeNumbers")[0].GetString());
        Assert.Equal("http://id.nlm.nih.gov/mesh/D001695", data.GetProperty("broader")[0].GetString());
        // the scope note is the preferred concept's, not a narrower one's
        Assert.Equal("The branch of science concerned with heredity.", data.GetProperty("scopeNote").GetString());
        Assert.Equal("Place", records[1].Type);
        Assert.Equal(("history", "Type"), (records[2].Label, records[2].Type));
    }

    [Theory]
    [InlineData("http://id.nlm.nih.gov/mesh/2027/D005823")]
    [InlineData("https://id.nlm.nih.gov/mesh/D005823")]
    [InlineData("http://id.nlm.nih.gov/mesh/D005823.html")]
    [InlineData("https://meshb.nlm.nih.gov/record/ui?ui=D005823")]
    public void An_address_of_any_edition_or_the_page_is_the_one_record(string written)
    {
        Assert.Equal("http://id.nlm.nih.gov/mesh/D005823", AuthorityUris.Canonical(written));
        Assert.Equal("mesh", AuthorityUris.SourceOf(AuthorityUris.Canonical(written)));
    }

    [Fact]
    public void A_tree_number_or_the_vocabulary_is_not_a_record()
    {
        Assert.Null(MeshLoader.IdOf("http://id.nlm.nih.gov/mesh/2027/H01.158.273.343"));
        Assert.Null(MeshLoader.IdOf("http://id.nlm.nih.gov/mesh/vocab#Concept"));
        Assert.Equal(("D005823", (string?)null), MeshLoader.IdOf("http://id.nlm.nih.gov/mesh/D005823"));
    }
}
