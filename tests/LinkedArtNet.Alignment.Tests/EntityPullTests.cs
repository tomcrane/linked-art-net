using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

[Collection("postgres")]
public class EntityPullTests(PostgresFixture pg)
{
    [PostgresFact]
    public async Task What_an_entitys_identifiers_link_to_is_read_from_the_store_and_given_as_the_projects_own_entities()
    {
        var ds = "pull-" + IdMinter.Generate(6);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        var tag = IdMinter.Generate(8);
        var now = DateTimeOffset.UtcNow;
        string Q(string n) => $"http://www.wikidata.org/entity/Q9{tag}{n}";
        var loc = $"http://id.loc.gov/authorities/names/n{tag}";
        // a painter held by a Library of Congress number; Wikidata gives that number, and says where the painter was born and who taught there
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Q("1"), "wikidata", "A Painter", ["A Painter"], "Person", null, [loc],
            "{\"facts\":{\"bornIn\":[{\"q\":\"Q9" + tag + "2\",\"l\":\"A Village\"}],\"occupation\":[{\"q\":\"Q9" + tag + "3\",\"l\":\"painter\"}],\"unknownKind\":[{\"q\":\"Q1\",\"l\":\"x\"}]}}", now, null));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(Q("2"), "wikidata", "A Village", ["A Village"], "Place", null, [], null, now, null));
        var painter = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Painter, A."), scheme);
        await pg.Store.AddEquivalentAsync(painter.Id, new Equivalent(loc, "loc", "test", 1, now));
        var village = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Place, "A Village"), scheme);
        await pg.Store.AddEquivalentAsync(village.Id, new Equivalent(Q("2"), "wikidata", "test", 1, now));

        var pulled = await new EntityPull(pg.Store).ForAsync((await pg.Store.GetEntityAsync(painter.Id))!);
        Assert.Equal(Q("1"), Assert.Single(pulled.From).Uri);
        Assert.Equal(["occupation", "bornIn"], pulled.Facts.Select(f => f.Kind));
        var born = Assert.Single(pulled.Facts.Single(f => f.Kind == "bornIn").Values);
        Assert.Equal(("A Village", Q("2"), village.Id), (born.Label, born.Uri, born.EntityId));
        Assert.Null(Assert.Single(pulled.Facts.Single(f => f.Kind == "occupation").Values).EntityId);
        Assert.Equal("born in", pulled.Facts.Single(f => f.Kind == "bornIn").Says);
        Assert.Null(pulled.Latitude);

        // an entity with no identifier has nothing to read
        var bare = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Nobody, A."), scheme);
        Assert.Empty((await new EntityPull(pg.Store).ForAsync(bare)).Facts);
    }
}
