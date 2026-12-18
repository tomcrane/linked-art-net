using LinkedArtNet.Alignment.Authorities;
using LinkedArtNet.Alignment.Reconciliation;

namespace LinkedArtNet.Alignment.Tests;

[Collection("postgres")]
public class ReviewServiceTests(PostgresFixture pg)
{
    private const string UlanSample = """
        <http://vocab.getty.edu/ulan/500000001> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
        <http://vocab.getty.edu/ulan/500000001> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500000001-en> .
        <http://vocab.getty.edu/ulan/500000001> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500000001-en> .
        <http://vocab.getty.edu/ulan/term/1500000001-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Smith, John"@en .
        <http://vocab.getty.edu/ulan/500000001> <http://www.w3.org/2004/02/skos/core#exactMatch> <http://www.wikidata.org/entity/Q1> .
        <http://vocab.getty.edu/ulan/500000002> <http://www.w3.org/1999/02/22-rdf-syntax-ns#type> <http://vocab.getty.edu/ontology#PersonConcept> .
        <http://vocab.getty.edu/ulan/500000002> <http://vocab.getty.edu/ontology#prefLabelGVP> <http://vocab.getty.edu/ulan/term/1500000002-en> .
        <http://vocab.getty.edu/ulan/500000002> <http://www.w3.org/2008/05/skos-xl#prefLabel> <http://vocab.getty.edu/ulan/term/1500000002-en> .
        <http://vocab.getty.edu/ulan/term/1500000002-en> <http://www.w3.org/2008/05/skos-xl#literalForm> "Smith, John"@en .
        """;

    [PostgresFact]
    public async Task The_desk_shows_a_queued_string_and_its_actions_decide_and_undo()
    {
        var ds = "rv-" + IdMinter.Generate(6);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        await new GettyVocabLoader(pg.Store).LoadAsync(NTriples.ReadText(UlanSample), GettyVocabulary.Ulan, "test");
        var manifest = ProjectManifest.PmcDefault;
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan")], manifest.ToOptions());
        var desk = new ReviewService(pg.Store, scheme, reconciler);

        var smith = await pg.Store.CollectAsync(ds, "persauthorfull", "Smith, John (author)");
        var nobody = await pg.Store.CollectAsync(ds, "persauthorfull", "Nobody, Zed");
        await reconciler.RunAsync(ds);

        // the queue holds the ambiguous Smith; the minted Nobody is not queued
        var counts = await desk.QueueCountsAsync(ds);
        Assert.Equal(1, Assert.Single(counts).Count);
        var item = (await desk.NextAsync(ds))!;
        Assert.Equal(smith.Id, item.String.Id);
        Assert.True(item.IsQueued);
        Assert.Equal("Smith, John", item.Evidence.Reading!.Text);
        Assert.Equal(2, item.Evidence.Groups.Count);
        Assert.Equal(2, item.Records.Count); // both ULAN records fetched for the cards
        Assert.Equal(EntityStatus.Provisional, item.Entity!.Status);
        Assert.Null(await desk.NextAsync(ds, afterStringId: smith.Id));

        // accept one candidate: a new entity with the ULAN id and its Wikidata link; the decision is human; the provisional lookalike is folded into it
        var provisionalId = item.Entity.Id;
        var accepted = await desk.AcceptAsync(ds, smith.Id, "http://vocab.getty.edu/ulan/500000001", "tester", "the painter, not the engraver");
        Assert.Equal(EntityStatus.Confirmed, accepted.Status);
        Assert.Equal(accepted.Id, (await pg.Store.ResolveEntityAsync(provisionalId))!.Id);
        Assert.Equal(["http://vocab.getty.edu/ulan/500000001", "http://www.wikidata.org/entity/Q1"], accepted.Equivalents.Select(q => q.Uri).OrderBy(x => x));
        var decision = (await pg.Store.DecisionForAsync(smith.Id))!;
        Assert.Equal(DecisionMethod.Human, decision.Method);
        Assert.Equal("tester", decision.Reviewer);
        Assert.Contains("500000001", decision.EvidenceJson);
        Assert.Single(await pg.Store.NotesAsync(ds, ReviewService.StringTarget(smith.Id)));
        Assert.Empty(await desk.QueueCountsAsync(ds));

        // another project's desk cannot touch this string, and a made-up target is refused
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.AcceptAsync("other-project", smith.Id, "http://vocab.getty.edu/ulan/500000002", "intruder"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.UndoAsync("other-project", smith.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.AcceptAsync(ds, smith.Id, scheme.Uri(EntityClass.Person, "madeup12"), "tester"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.AcceptAsync(ds, smith.Id, "http://example.org/not-an-authority", "tester"));
        Assert.Equal(DecisionMethod.Human, (await pg.Store.DecisionForAsync(smith.Id))!.Method);

        // undo: the queued decision stands again
        var reverted = (await desk.UndoAsync(ds, smith.Id))!;
        Assert.Equal(DecisionMethod.Queued, reverted.Method);
        // and its placeholder is its own again, not left inside the entity just refused (2026-11-25: "Pearson" after Undo)
        Assert.Equal(provisionalId, reverted.EntityId);
        // a run that looks at the queue a second time writes a second "queued" over its first: the string still waits as a run left it, and
        // there is nothing of a person's to undo (it used to take the run's later decision back: the owner at "Verona", 2026-12-12)
        var twice = await pg.Store.DecideAsync(smith.Id, provisionalId, DecisionMethod.Queued, reverted.EvidenceJson);
        Assert.Equal(reverted.Id, twice.Supersedes);
        Assert.Null(await desk.UndoAsync(ds, smith.Id));
        Assert.Equal(twice.Id, (await pg.Store.DecisionForAsync(smith.Id))!.Id);
        var placeholderAfter = (await pg.Store.GetEntityAsync(provisionalId))!;
        Assert.Null(placeholderAfter.MergedInto);
        Assert.Equal(EntityStatus.Provisional, placeholderAfter.Status);
        Assert.Equal(provisionalId, (await pg.Store.ResolveEntityAsync(provisionalId))!.Id);
        // the entity the accept made goes with the decision, since nothing else refers to it: it stood on with its identifiers and no
        // name, and the card then offered it as "Same as ..." (the first comparison run, 2026-12-18)
        Assert.Null(await pg.Store.GetEntityAsync(accepted.Id));
        Assert.Equal(1, Assert.Single(await desk.QueueCountsAsync(ds)).Count);

        // accepting again reuses the entity that already has the id
        var again = await desk.AcceptAsync(ds, smith.Id, "http://vocab.getty.edu/ulan/500000001", "tester");
        Assert.Equal(accepted.Equivalents.Select(q => q.Uri).OrderBy(x => x), again.Equivalents.Select(q => q.Uri).OrderBy(x => x));
        accepted = again; // made afresh: the first went with its undo

        // keep local: the minted Nobody becomes a confirmed local authority with a better label
        var local = await desk.KeepLocalAsync(ds, nobody.Id, "tester", label: "Nobody, Zedekiah", note: "Edinburgh dealer");
        Assert.Equal(EntityStatus.Confirmed, local.Status);
        Assert.Equal("Nobody, Zedekiah", local.Label);
        Assert.Contains("Nobody, Zed", local.Labels);
        // and of the kind the reviewer says, when it is not the field's (the owner, 2026-11-14: a publisher that is a house), noted
        var wasClass = local.Class;
        var asPlace = await desk.KeepLocalAsync(ds, nobody.Id, "tester", cls: EntityClass.Place);
        Assert.Equal(EntityClass.Place, asPlace.Class); Assert.Equal(local.Id, asPlace.Id);
        Assert.Contains(await pg.Store.NotesAsync(ds, asPlace.Id), n => n.Text.StartsWith($"Class changed from {wasClass.ToString().ToLowerInvariant()} to place"));
        await desk.KeepLocalAsync(ds, nobody.Id, "tester", cls: wasClass); // back, for what follows
        Assert.Equal(DecisionMethod.Human, (await pg.Store.DecisionForAsync(nobody.Id))!.Method);
        // keep local with a URL the thing is known at: the identifier in one step; a URL in no recognised namespace is refused
        var dowell = await pg.Store.CollectAsync(ds, "corpauthor", "Dowell's Ltd");
        await reconciler.RunAsync(ds);
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.KeepLocalAsync(ds, dowell.Id, "tester", knownAt: "https://example.org/nothing/1"));
        // a URL another entity of the project holds is refused with the holder named (doc 12 section 13, item 3)
        var holder = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Dowell's of Edinburgh", ["Dowell's of Edinburgh"], Status: EntityStatus.Confirmed), scheme);
        await pg.Store.AddEquivalentAsync(holder.Id, new Equivalent("http://viaf.org/viaf/999999999", "viaf", DecisionMethod.Human, 1, DateTimeOffset.UtcNow));
        // a string reopened from an entity's page has no standing decision; the desk reconciles it as it is opened and shows it (the owner, 2026-11-14)
        Assert.True(await pg.Store.ReopenStringAsync(dowell.Id));
        Assert.Null(await pg.Store.DecisionForAsync(dowell.Id));
        var opened = await desk.GetAsync(dowell.Id);
        Assert.NotNull(opened);
        Assert.NotNull(await pg.Store.DecisionForAsync(dowell.Id));
        Assert.Null(await desk.GetAsync(987654321)); // no such string: nothing, as before
        // a refused URL changes nothing: the entity is not confirmed or relabelled, and the string is as it was (the owner, 2026-11-14)
        var before = (await pg.Store.DecisionForAsync(dowell.Id))!;
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.KeepLocalAsync(ds, dowell.Id, "tester", label: "Not this", knownAt: "https://example.org/nothing"));
        var after = (await pg.Store.DecisionForAsync(dowell.Id))!;
        Assert.Equal(before.Id, after.Id);
        Assert.NotEqual("Not this", (await pg.Store.GetEntityAsync(after.EntityId!))!.Label);
        Assert.NotEqual(EntityStatus.Confirmed, (await pg.Store.GetEntityAsync(after.EntityId!))!.Status);
        var inUse = await Assert.ThrowsAsync<IdentifierInUseException>(() => desk.KeepLocalAsync(ds, dowell.Id, "tester", knownAt: "http://viaf.org/viaf/999999999"));
        Assert.Equal(holder.Id, inUse.Holder.Id);
        var known = await desk.KeepLocalAsync(ds, dowell.Id, "tester", note: "Edinburgh auctioneers", knownAt: "http://viaf.org/viaf/123456789");
        Assert.Equal(EntityStatus.Confirmed, known.Status);
        Assert.Contains(known.Equivalents, q => q.Uri == "http://viaf.org/viaf/123456789" && q.Source == "viaf" && q.Method == DecisionMethod.Human);
        Assert.Contains("knownAt", (await pg.Store.DecisionForAsync(dowell.Id))!.EvidenceJson!);

        // same as: a third string is the same as the accepted Smith
        var smithToo = await pg.Store.CollectAsync(ds, "corpauthor", "J. Smith");
        await reconciler.ReconcileOneAsync(ds, smithToo);
        var same = await desk.SameAsAsync(ds, smithToo.Id, accepted.Id, "tester");
        Assert.Equal(accepted.Id, same.Id);
        Assert.Equal(accepted.Id, (await pg.Store.ResolveAsync(ds, "corpauthor", "J. Smith"))!.Id);

        // override: a spelling is pinned to the other Smith for good, and the reconciler honours it next time
        var pinned = await pg.Store.CollectAsync(ds, "persauthorfull", "Smith, John, the engraver");
        await reconciler.ReconcileOneAsync(ds, pinned);
        var overrideEntity = await desk.OverrideAsync(ds, pinned.Id, "http://vocab.getty.edu/ulan/500000002", "tester");
        Assert.NotEqual(accepted.Id, overrideEntity.Id);
        Assert.Equal(DecisionMethod.Override, (await pg.Store.DecisionForAsync(pinned.Id))!.Method);
        Assert.Equal(overrideEntity.Id, (await pg.Store.OverrideForAsync(ds, pinned.Context, pinned.Normalised))!.Target);
        Assert.Null(await pg.Store.OverrideForAsync(ds, "corpauthor", pinned.Normalised)); // scoped to the field it came from
        var evaluation = await reconciler.EvaluateAsync(ds, pinned);
        Assert.Equal(Outcome.Overridden, evaluation.Outcome);
        // undoing an "always" removes the override it made; undoing one that replaced an earlier override restores that one
        await desk.UndoAsync(ds, pinned.Id);
        Assert.Null(await pg.Store.OverrideForAsync(ds, pinned.Context, pinned.Normalised));
        Assert.Equal(DecisionMethod.Minted, (await pg.Store.DecisionForAsync(pinned.Id))!.Method);
        await desk.OverrideAsync(ds, pinned.Id, "http://vocab.getty.edu/ulan/500000001", "tester");
        var firstTarget = (await pg.Store.OverrideForAsync(ds, pinned.Context, pinned.Normalised))!.Target;
        await desk.OverrideAsync(ds, pinned.Id, "http://vocab.getty.edu/ulan/500000002", "tester");
        Assert.NotEqual(firstTarget, (await pg.Store.OverrideForAsync(ds, pinned.Context, pinned.Normalised))!.Target);
        await desk.UndoAsync(ds, pinned.Id);
        Assert.Equal(firstTarget, (await pg.Store.OverrideForAsync(ds, pinned.Context, pinned.Normalised))!.Target);
        // widened to any field on request
        await desk.OverrideAsync(ds, pinned.Id, "http://vocab.getty.edu/ulan/500000002", "tester", anyField: true);
        Assert.NotNull(await pg.Store.OverrideForAsync(ds, "corpauthor", pinned.Normalised));

        // searching for "same as" and for other records
        Assert.Contains(await desk.SearchEntitiesAsync(ds, "john smith"), e => e.Id == accepted.Id);
        Assert.Equal(2, (await desk.SearchIndexesAsync("Smith, John", "ulan")).Count);
        // capitals run together are tried as initials too (the owner at T. S. Eliot's card, 2026-11-27)
        Assert.Contains("t s eliot", ReviewService.SearchKeys("TS Eliot"));
        Assert.Contains("j m w turner", ReviewService.SearchKeys("JMW Turner"));
        Assert.Contains("t s eliot", ReviewService.SearchKeys("Eliot, TS"));
        Assert.DoesNotContain(ReviewService.SearchKeys("BBC"), k => k.Contains(' '));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://www.wikidata.org/entity/Q-initials-" + ds, "wikidata", "T. S. Eliot", ["T. S. Eliot"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        Assert.Contains(await desk.SearchIndexesAsync("TS Eliot", "wikidata"), r => r.Label == "T. S. Eliot");

        // skip sends a string to the back of the desk, kept across sessions (the owner, 2026-11-07): two queued namesakes, the first skipped,
        // the second is the desk's next from the front; after the last unskipped comes the skipped; after the last skipped, nothing
        var jones = await pg.Store.CollectAsync(ds, "persauthorfull", "Jones, Tom");
        var jones2 = await pg.Store.CollectAsync(ds, "corpauthor", "Jones, Tom");
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500000011", "ulan", "Jones, Tom", ["Jones, Tom"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord("http://vocab.getty.edu/ulan/500000012", "ulan", "Jones, Tom", ["Jones, Tom"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        await reconciler.RunAsync(ds);
        Assert.Equal(jones.Id, (await desk.NextAsync(ds))!.String.Id);
        await desk.SkipAsync(ds, jones.Id);
        Assert.Equal(jones2.Id, (await desk.NextAsync(ds))!.String.Id); // from the front: the unskipped first (Skip's redirect goes to the front)
        Assert.Equal(jones.Id, (await desk.NextAsync(ds, afterStringId: jones2.Id))!.String.Id); // after the last unskipped: the skipped
        Assert.Null(await desk.NextAsync(ds, afterStringId: jones.Id)); // nothing after the last skipped one: the desk is done
        await desk.SkipAsync(ds, jones2.Id); // both skipped: the order is the order of skipping
        Assert.Equal(jones.Id, (await desk.NextAsync(ds))!.String.Id);
        Assert.Equal(jones2.Id, (await desk.NextAsync(ds, afterStringId: jones.Id))!.String.Id);
        Assert.NotNull((await desk.GetAsync(jones.Id))!.SkippedAt);
        await desk.UnskipAsync(ds, jones2.Id); // unskipped, it is in its place by id again, ahead of the skipped one
        Assert.Null((await desk.GetAsync(jones2.Id))!.SkippedAt);
        Assert.Equal(jones2.Id, (await desk.NextAsync(ds))!.String.Id);
        Assert.Equal(jones.Id, (await desk.NextAsync(ds, afterStringId: jones2.Id))!.String.Id);
    }

    [PostgresFact]
    public async Task Projects_users_memberships_and_notes_round_trip()
    {
        var ds = "pj-" + IdMinter.Generate(6);
        await pg.Store.UpsertProjectAsync(new Project(ds, "Test project", "a description", "https://data.example.org/" + ds, ProjectManifest.PmcDefault.ToJson(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        var project = (await pg.Store.GetProjectAsync(ds))!;
        Assert.Equal("Test project", project.Name);
        Assert.Equal(9, ProjectManifest.FromJson(project.ManifestJson).Contexts.Count); // the five PMC library fields, the two derived keyword contexts, and the archive's names and families
        Assert.Contains(await pg.Store.ListProjectsAsync(), p => p.Dataset == ds);

        await pg.Store.UpsertUserAsync("alice", "Alice");
        await pg.Store.UpsertUserAsync("alice", null); // keeps the name
        Assert.Equal("Alice", (await pg.Store.GetUserAsync("alice"))!.DisplayName);
        await pg.Store.SetMembershipAsync(ds, "alice", ProjectRole.Reviewer);
        await pg.Store.SetMembershipAsync(ds, "alice", ProjectRole.Operator);
        Assert.Equal(ProjectRole.Operator, Assert.Single(await pg.Store.MembershipsAsync(ds)).Role);
        Assert.Contains(await pg.Store.MembershipsForAsync("alice"), m => m.Dataset == ds);
        await Assert.ThrowsAsync<ArgumentException>(() => pg.Store.SetMembershipAsync(ds, "alice", "king"));
        Assert.True(ProjectRole.Covers(ProjectRole.Owner, ProjectRole.Reviewer));
        Assert.False(ProjectRole.Covers(ProjectRole.Reviewer, ProjectRole.Operator));
        await pg.Store.RemoveMembershipAsync(ds, "alice");
        Assert.Empty(await pg.Store.MembershipsAsync(ds));

        var note = await pg.Store.AddNoteAsync(ds, "string:1", "alice", "check this");
        Assert.Equal("check this", Assert.Single(await pg.Store.NotesAsync(ds, "string:1")).Text);
        Assert.True(note.Id > 0);
    }

    [PostgresFact]
    public async Task Two_of_the_projects_entities_ticked_together_are_merged_on_the_reviewers_word()
    {
        // the owner, 2026-11-06, at "Chris Beetles Ltd": the firm's two entities, "Chris Beetles" holding ULAN's record and "Chris Beetles
        // Limited" holding LoC's, in one group with the string's placeholder and a person placeholder of the name; ticking every card met
        // "merge them on the entity page first". The desk now shows the facts of each entity on its card, says what accepting them together
        // will do, and does the merge on the reviewer's word
        var ds = "rv-" + IdMinter.Generate(6);
        var scheme = new IdentifierScheme("https://data.example.org/" + ds);
        const string ulan = "http://vocab.getty.edu/ulan/500301722", loc = "http://id.loc.gov/authorities/names/n89672369";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(ulan, "ulan", "Chris Beetles", ["Chris Beetles"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(loc, "loc", "Chris Beetles Limited", ["Chris Beetles Limited", "Beetles Limited"], "Group", null, [], null, DateTimeOffset.UtcNow, "test"));
        var beetles = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Chris Beetles", ["Chris Beetles"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(beetles.Id, new Equivalent(ulan, "ulan", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var limited = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Chris Beetles Limited", ["Chris Beetles Limited"], Status: EntityStatus.Aligned), scheme);
        await pg.Store.AddEquivalentAsync(limited.Id, new Equivalent(loc, "loc", DecisionMethod.Vote, 1, DateTimeOffset.UtcNow));
        var person = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Person, "Chris Beetles", ["Chris Beetles"]), scheme);
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan"), new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        var desk = new ReviewService(pg.Store, scheme, reconciler);
        // a string of each entity's own, so the cards have something to stand for
        var earlier = await pg.Store.CollectAsync(ds, "corpauthor", "Chris Beetles");
        await pg.Store.DecideAsync(earlier.Id, beetles.Id, DecisionMethod.Human, "{}", "tester");
        var man = await pg.Store.CollectAsync(ds, "persauthorfull", "Chris Beetles");
        await pg.Store.DecideAsync(man.Id, person.Id, DecisionMethod.Queued, "{}");
        // the string under review, queued onto its own placeholder with the run's evidence: the four in one group, the placeholders beside
        var ltd = await pg.Store.CollectAsync(ds, "corpauthor", "Chris Beetles Ltd");
        var placeholder = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Chris Beetles Ltd", ["Chris Beetles Ltd"]), scheme);
        static ScoredCandidate Member(string uri, string source, string label, double score, string? entityId = null) =>
            new(new Candidate(uri, source, label, EntityClass.Group, null, [], source == "store" ? "store" : "local", score, entityId), score, false, $"name {score:0.00}");
        var group = new CandidateGroup([Member(ulan, "ulan", "Chris Beetles", 0.97), Member(loc, "loc", "Chris Beetles Limited", 0.97), Member(limited.Id, "store", "Chris Beetles Limited", 0.95, limited.Id), Member(beetles.Id, "store", "Chris Beetles", 0.95, beetles.Id)], 0.97, ["ulan", "loc"], [ulan, loc, limited.Id, beetles.Id]);
        var own = new CandidateGroup([Member(placeholder.Id, "store", "Chris Beetles Ltd", 1.0, placeholder.Id)], 1.0, ["store"], [placeholder.Id]);
        var him = new CandidateGroup([Member(person.Id, "store", "Chris Beetles", 0.95, person.Id)], 0.95, ["store"], [person.Id]);
        var reading = reconciler.Read(ltd);
        await pg.Store.DecideAsync(ltd.Id, placeholder.Id, DecisionMethod.Queued, Reconciler.Evidence("queued", reading, [own, group, him], null));

        // the cards carry the entities' facts: class, status, the strings they stand for
        var item = (await desk.GetAsync(ltd.Id))!;
        Assert.Equal(4, item.Entities.Count);
        Assert.Equal(EntityClass.Person, item.Entities[person.Id].Entity.Class);
        Assert.True(item.Entities[person.Id].IsPlaceholder);
        Assert.False(item.Entities[beetles.Id].IsPlaceholder);
        Assert.Equal(["corpauthor"], item.Entities[beetles.Id].Contexts);
        Assert.Single(item.Entities[beetles.Id].Strings);
        // and the other queued string under the name, the man's; the earlier string, decided, is not waiting
        Assert.Equal([man.Id], item.Siblings.Select(x => x.String.Id));

        // every card ticked: refused until the plan has been seen; the plan names the survivor (the first with authority behind it), the
        // entities merging into it, and the records to add (none: each is held already)
        string[] all = [placeholder.Id, ulan, loc, limited.Id, beetles.Id, person.Id];
        await Assert.ThrowsAsync<InvalidOperationException>(() => desk.AcceptTogetherAsync(ds, ltd.Id, all, "tester"));
        var plan = await desk.PlanTogetherAsync(ds, ltd.Id, all);
        Assert.Equal(limited.Id, plan.Survivor.Id);
        Assert.Equal([placeholder.Id, beetles.Id, person.Id], plan.Merging.Select(e => e.Id));
        Assert.Empty(plan.Identifiers);
        // the reviewer chooses the other survivor and leaves the person out
        string[] firm = [placeholder.Id, ulan, loc, limited.Id, beetles.Id];
        var chosen = await desk.PlanTogetherAsync(ds, ltd.Id, firm, beetles.Id);
        Assert.Equal(beetles.Id, chosen.Survivor.Id);
        Assert.Equal([placeholder.Id, limited.Id], chosen.Merging.Select(e => e.Id));

        var entity = await desk.AcceptTogetherAsync(ds, ltd.Id, firm, "tester", "the gallery", beetles.Id, mergeOurs: true);
        Assert.Equal(beetles.Id, entity.Id);
        Assert.Equal([loc, ulan], entity.Equivalents.Select(q => q.Uri).OrderBy(x => x));
        Assert.Equal(beetles.Id, (await pg.Store.ResolveEntityAsync(limited.Id))!.Id); // merged into the survivor
        Assert.Equal(beetles.Id, (await pg.Store.ResolveEntityAsync(placeholder.Id))!.Id); // the string's own placeholder folded in
        Assert.Equal(EntityStatus.Provisional, (await pg.Store.GetEntityAsync(person.Id))!.Status); // the man, left alone
        var decision = (await pg.Store.DecisionForAsync(ltd.Id))!;
        Assert.Equal(DecisionMethod.Human, decision.Method); Assert.Equal(beetles.Id, decision.EntityId);
        Assert.Contains(limited.Id, decision.EvidenceJson); // the merge is in the evidence
        Assert.Equal(2, (await pg.Store.StringsForEntityAsync(beetles.Id)).Count); // its own string and this one; the merged entity had none
        Assert.Single(await pg.Store.NotesAsync(ds, ReviewService.StringTarget(ltd.Id)));
        // the desk finishes the name before it leaves it: the man's string is what comes next, and the survivor's page knows it is waiting
        Assert.Equal([man.Id], (await desk.SiblingsAsync(ds, ltd.Id, entity)).Select(x => x.String.Id));
        Assert.Equal([man.Id], (await desk.WaitingForAsync(ds, entity)).Select(x => x.String.Id));
        // undo takes back the decision, not the merge
        await desk.UndoAsync(ds, ltd.Id);
        Assert.Equal(DecisionMethod.Queued, (await pg.Store.DecisionForAsync(ltd.Id))!.Method);
        Assert.Equal(beetles.Id, (await pg.Store.ResolveEntityAsync(limited.Id))!.Id);

        // the group's "Always, in this field": accepted together and the spelling overridden to the entity in this field; undo removes the override
        var pub = await pg.Store.CollectAsync(ds, "publisher", "Chris Beetles Ltd");
        var pubPlaceholder = await pg.Store.AddEntityAsync(ds, new NewEntity(EntityClass.Group, "Chris Beetles Ltd", ["Chris Beetles Ltd"]), scheme);
        await pg.Store.DecideAsync(pub.Id, pubPlaceholder.Id, DecisionMethod.Queued, "{}");
        var always = await desk.AcceptTogetherAsync(ds, pub.Id, [ulan, loc, beetles.Id], "tester", always: true);
        Assert.Equal(beetles.Id, always.Id);
        Assert.Equal(DecisionMethod.Override, (await pg.Store.DecisionForAsync(pub.Id))!.Method);
        var rule = (await pg.Store.OverrideForAsync(ds, "publisher", pub.Normalised))!;
        Assert.Equal(beetles.Id, rule.Target); Assert.Equal("publisher", rule.Context);
        await desk.UndoAsync(ds, pub.Id);
        Assert.Null(await pg.Store.OverrideForAsync(ds, "publisher", pub.Normalised));
        Assert.Equal(DecisionMethod.Queued, (await pg.Store.DecisionForAsync(pub.Id))!.Method);
    }

    [PostgresFact]
    public async Task Hand_decisions_are_exported_by_text_and_replayed_onto_another_project()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        string a = "ha-" + tag, b = "hb-" + tag;
        var uri = $"http://vocab.getty.edu/ulan/9{Math.Abs(tag.GetHashCode()) % 9_000_000 + 1_000_000}";
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(uri, "ulan", $"Morland{tag}, George", [$"Morland{tag}, George"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        Reconciler For(string ds) => new(pg.Store, new IdentifierScheme($"https://data.example.org/{ds}/"), [new LocalIndexSource(pg.Store, "ulan")], ProjectManifest.PmcDefault.ToOptions());
        async Task<(long Painter, long Dealer, long Twin, long Nothing)> SeedAsync(string ds)
        {
            var r = For(ds);
            var ids = new List<long>();
            foreach (var raw in new[] { $"Morland{tag} (painter)", $"Dealer{tag} and Sons", $"Dealer{tag} Sons Limited", $"s.n.{tag}" })
            {
                var s = await pg.Store.CollectAsync(ds, "publisher", raw);
                await r.ReconcileOneAsync(ds, s);
                ids.Add(s.Id);
            }
            return (ids[0], ids[1], ids[2], ids[3]);
        }
        var one = await SeedAsync(a);
        var deskA = new ReviewService(pg.Store, new IdentifierScheme($"https://data.example.org/{a}/"), For(a));
        await deskA.AcceptAsync(a, one.Painter, uri, "ann");
        var local = await deskA.KeepLocalAsync(a, one.Dealer, "ann", $"Dealer{tag} & Sons (London)", cls: EntityClass.Group);
        await deskA.SameAsAsync(a, one.Twin, local.Id, "ann");
        await new CurationService(pg.Store, new IdentifierScheme($"https://data.example.org/{a}/"), For(a)).NotANameAsync(a, one.Nothing, "ann", CurationService.NothingKnown);

        var file = await new HandDecisions(pg.Store, new IdentifierScheme($"https://data.example.org/{a}/"), For(a)).ExportAsync(a);
        Assert.Equal(4, file.Decisions.Count);
        Assert.Contains(file.Decisions, d => d.Raw == $"Morland{tag} (painter)" && d.Target!.Uris.SequenceEqual([uri]));
        Assert.Contains(file.Decisions, d => d.Kind == "not-a-name" && d.Reason == CurationService.NothingKnown);
        // the file names nothing by an id of the project it came from but the published address
        file = System.Text.Json.JsonSerializer.Deserialize<HandFile>(System.Text.Json.JsonSerializer.Serialize(file, HandDecisions.Json), HandDecisions.Json)!;

        var two = await SeedAsync(b);
        var hand = new HandDecisions(pg.Store, new IdentifierScheme($"https://data.example.org/{b}/"), For(b));
        var dry = await hand.ReplayAsync(b, file, apply: false);
        Assert.Equal(4, dry.Outcomes.Count);
        Assert.All(dry.Outcomes, o => Assert.Null(o.Applied));
        Assert.Null((await pg.Store.DecidedStringAsync(two.Dealer))!.Decision.Reviewer);     // a dry run writes nothing

        var done = await hand.ReplayAsync(b, file, apply: true);
        Assert.DoesNotContain(done.Outcomes, o => o.Applied is { } x && x.StartsWith("NOT APPLIED"));
        var painter = (await pg.Store.DecidedStringAsync(two.Painter))!;
        Assert.Equal("ann", painter.Decision.Reviewer);
        Assert.Contains(uri, (await pg.Store.ResolveEntityAsync(painter.Decision.EntityId!))!.Equivalents.Select(q => q.Uri));
        // the two strings that stood on one local authority stand on one here, an entity of this project's own
        var dealer = (await pg.Store.DecidedStringAsync(two.Dealer))!.Decision.EntityId;
        Assert.Equal(dealer, (await pg.Store.DecidedStringAsync(two.Twin))!.Decision.EntityId);
        Assert.StartsWith($"https://data.example.org/{b}/", dealer);
        Assert.Equal(DecisionMethod.NotAName, (await pg.Store.DecidedStringAsync(two.Nothing))!.Decision.Method);
        // and a second replay finds them agreeing
        var again = await hand.ReplayAsync(b, file, apply: false);
        Assert.Contains(again.Outcomes, o => o.Raw == $"Morland{tag} (painter)" && o.Standing == "agrees");
    }

    [PostgresFact]
    public async Task A_carried_local_authority_does_not_replace_an_entity_of_the_same_name_that_has_identifiers()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        string a = "hc-" + tag, b = "hd-" + tag;
        var uri = $"http://vocab.getty.edu/ulan/8{Math.Abs(tag.GetHashCode()) % 9_000_000 + 1_000_000}";
        var name = $"Peter{tag}, Anna";
        Reconciler For(string ds) => new(pg.Store, new IdentifierScheme($"https://data.example.org/{ds}/"), [new LocalIndexSource(pg.Store, "ulan")], ProjectManifest.PmcDefault.ToOptions());
        // in the first project a person keeps the string as a bare local authority, before any source has a record of the name
        var first = await pg.Store.CollectAsync(a, "persauthorfull", name);
        await For(a).ReconcileOneAsync(a, first);
        var deskA = new ReviewService(pg.Store, new IdentifierScheme($"https://data.example.org/{a}/"), For(a));
        await deskA.KeepLocalAsync(a, first.Id, "ann", name, cls: EntityClass.Person);
        var file = await new HandDecisions(pg.Store, new IdentifierScheme($"https://data.example.org/{a}/"), For(a)).ExportAsync(a);
        Assert.Empty(Assert.Single(file.Decisions).Target!.Uris);
        // in the second the rules reach a record of that very name
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(uri, "ulan", name, [name], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        var second = await pg.Store.CollectAsync(b, "persauthorfull", name);
        await For(b).ReconcileOneAsync(b, second);
        var byRules = (await pg.Store.DecidedStringAsync(second.Id))!.Decision;
        Assert.Contains(uri, (await pg.Store.ResolveEntityAsync(byRules.EntityId!))!.Equivalents.Select(q => q.Uri));
        // the replay leaves it there, says so, and writes nothing
        var done = await new HandDecisions(pg.Store, new IdentifierScheme($"https://data.example.org/{b}/"), For(b)).ReplayAsync(b, file, apply: true);
        var outcome = Assert.Single(done.Outcomes);
        Assert.Equal(HandOutcome.RulesHaveIdentifiers, outcome.Standing);
        Assert.Null(outcome.Applied);
        Assert.Equal(byRules.Id, (await pg.Store.DecidedStringAsync(second.Id))!.Decision.Id);
    }

    [PostgresFact]
    public async Task A_fresh_projects_entities_take_the_addresses_another_published_the_same_things_under()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        string a = "pa-" + tag, b = "pb-" + tag;
        var n = Math.Abs(tag.GetHashCode()) % 9_000_000 + 1_000_000;
        string u1 = $"http://vocab.getty.edu/ulan/7{n}1", u2 = $"http://vocab.getty.edu/ulan/7{n}2", u3 = $"http://vocab.getty.edu/ulan/7{n}3";
        foreach (var (u, name) in new[] { (u1, "Morland"), (u2, "Wardold"), (u3, "Wardnew") })
            await pg.Store.PutAuthorityAsync(new AuthorityRecord(u, "ulan", $"{name}{tag}, George", [$"{name}{tag}, George"], "Person", null, [], null, DateTimeOffset.UtcNow, "test"));
        IdentifierScheme Scheme(string ds) => new($"https://data.example.org/{ds}/");
        Reconciler For(string ds) => new(pg.Store, Scheme(ds), [new LocalIndexSource(pg.Store, "ulan")], ProjectManifest.PmcDefault.ToOptions());
        async Task<(string Painter, string Firm, string Ward)> BuildAsync(string ds, string wardUri)
        {
            var desk = new ReviewService(pg.Store, Scheme(ds), For(ds));
            var ids = new List<long>();
            foreach (var raw in new[] { $"Painter{tag} (engraver)", $"Firm{tag} and Sons", $"Ward{tag} (author)" })
            {
                var str = await pg.Store.CollectAsync(ds, "publisher", raw);
                await For(ds).ReconcileOneAsync(ds, str);
                ids.Add(str.Id);
            }
            var painter = await desk.AcceptAsync(ds, ids[0], u1, "ann");
            var firm = await desk.KeepLocalAsync(ds, ids[1], "ann", $"Firm{tag} & Sons", cls: EntityClass.Group);
            var ward = await desk.AcceptAsync(ds, ids[2], wardUri, "ann");
            return (painter.Id, firm.Id, ward.Id);
        }
        var first = await BuildAsync(a, u2);
        var fresh = await BuildAsync(b, u3);                       // the fresh project reads "Ward" as another man

        var m = await pg.Store.MatchPublishedAsync(b, a);
        Assert.Equal((1, 1, 1), (m.ByIdentifier, m.ByStrings, m.Differs));
        Assert.Equal(first.Painter, (await pg.Store.PublishedAsAsync(fresh.Painter))!.Uri);      // the same record of the source
        var firm = (await pg.Store.PublishedAsAsync(fresh.Firm))!;
        Assert.Equal((first.Firm, "strings", a), (firm.Uri, firm.How, firm.FromDataset));        // a local authority, by its string
        Assert.Null(await pg.Store.PublishedAsAsync(fresh.Ward));                                 // two different men: the address is not carried
        Assert.Equal(1, m.EntitiesWithout);
        Assert.Equal(1, m.AddressesUnclaimed);
        // matched again, the same
        Assert.Equal(m, await pg.Store.MatchPublishedAsync(b, a));
        await Assert.ThrowsAsync<ArgumentException>(() => pg.Store.MatchPublishedAsync(a, a));
    }

    [PostgresFact]
    public async Task Records_accepted_together_go_onto_the_entity_that_already_holds_one_of_them()
    {
        var ds = "at-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var scheme = new IdentifierScheme("https://data.example.org/" + ds + "/");
        var reconciler = new Reconciler(pg.Store, scheme, [new LocalIndexSource(pg.Store, "ulan"), new LocalIndexSource(pg.Store, "loc")], ProjectManifest.PmcDefault.ToOptions());
        var desk = new ReviewService(pg.Store, scheme, reconciler);
        var ulanA = "http://vocab.getty.edu/ulan/9001" + tag; var ulanB = "http://vocab.getty.edu/ulan/9002" + tag; var loc = "http://id.loc.gov/authorities/names/nat" + tag;
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(ulanA, "ulan", $"Hazlitt{tag}, Gooden & Fox", [$"Hazlitt{tag}, Gooden & Fox"], "Group", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(ulanB, "ulan", $"Hazlitt{tag}, Gooden and Fox", [$"Hazlitt{tag}, Gooden and Fox"], "Group", null, [], null, now, "test"));
        await pg.Store.PutAuthorityAsync(new AuthorityRecord(loc, "loc", $"Hazlitt{tag}, Gooden & Fox", [$"Hazlitt{tag}, Gooden & Fox"], "Group", null, [], null, now, "test"));
        // the project has an entity of the firm on one of the three records
        var first = await pg.Store.CollectAsync(ds, "publisher", $"Hazlitt{tag}, Gooden and Fox");
        await reconciler.ReconcileOneAsync(ds, first);
        var held = await desk.AcceptAsync(ds, first.Id, ulanB, "tester");
        // another spelling of it, accepted with all three records, that one not the first of them
        var second = await pg.Store.CollectAsync(ds, "corpauthor", $"Hazlitt{tag}, Gooden & Fox.");
        await reconciler.ReconcileOneAsync(ds, second);
        var entity = await desk.AcceptTogetherAsync(ds, second.Id, [ulanA, loc, ulanB], "tester");
        Assert.Equal(held.Id, entity.Id);
        var after = (await pg.Store.GetEntityAsync(held.Id))!;
        Assert.Equal(new[] { loc, ulanA, ulanB }.OrderBy(u => u, StringComparer.Ordinal), after.Equivalents.Select(q => q.Uri).OrderBy(u => u, StringComparer.Ordinal));
        // and no record is held by two entities
        foreach (var u in new[] { ulanA, ulanB, loc })
            Assert.Single(await pg.Store.FindEntitiesByEquivalentAsync(u), e => e.Dataset == ds && e.MergedInto is null);
    }

    [PostgresFact]
    public async Task The_desks_search_finds_a_person_with_a_middle_initial_and_without_one()
    {
        var ds = "mi-" + Guid.NewGuid().ToString("N")[..6];
        var tag = new string(ds[3..].Select(ch => char.IsDigit(ch) ? (char)('g' + (ch - '0')) : ch).ToArray());
        var now = DateTimeOffset.UtcNow;
        var scheme = new IdentifierScheme("https://data.example.org/" + ds + "/");
        var desk = new ReviewService(pg.Store, scheme, new Reconciler(pg.Store, scheme, [], ProjectManifest.PmcDefault.ToOptions()));
        string Loc(string id) => "http://id.loc.gov/authorities/names/nmi" + id + tag;
        Task Put(string id, string label) => pg.Store.PutAuthorityAsync(new AuthorityRecord(Loc(id), "loc", label, [label], "Person", null, [], null, now, "test"));
        await Put("1", $"Reid{tag}, Norman H.");
        await Put("2", $"Reid{tag}, Norman, 1915-2007");
        await Put("3", $"Cunliffe{tag}, Barry");
        // the name as the catalogue writes it finds the heading with the initial too, after the plain one
        var found = await desk.SearchIndexesAsync($"Reid{tag}, Norman", "loc");
        Assert.Contains(found, r => r.Uri == Loc("1"));
        var direct = await desk.SearchIndexesAsync($"Norman Reid{tag}", "loc");
        Assert.Contains(direct, r => r.Uri == Loc("1"));
        // and a name written with an initial finds the heading without it
        Assert.Contains(await desk.SearchIndexesAsync($"Cunliffe{tag}, Barry W.", "loc"), r => r.Uri == Loc("3"));

        // by its words, once the source's labels are indexed by word: a forename and the surname, in the order a person says them
        await Put("4", $"Hill{tag}, B. J. W. (Barrington Julian Warren)");
        await pg.Store.EnsureWordIndexAsync("loc");
        Assert.Contains(await desk.SearchIndexesAsync($"Barrington Hill{tag}", "loc"), r => r.Uri == Loc("4"));
        Assert.Contains("reid, norman h", NameMatcher.InitialVariants("Reid, Norman"));
        Assert.Contains("reid, norman h", NameMatcher.InitialVariants("Norman Reid"));
        Assert.Equal(["cunliffe, barry", "barry cunliffe"], NameMatcher.InitialVariants("Cunliffe, Barry W."));
        Assert.Contains("norman h. reid", NameMatcher.InitialVariants("Reid, Norman"));
        Assert.Empty(NameMatcher.InitialVariants("Reid, Norman, 1915-2007"));
        Assert.Empty(NameMatcher.InitialVariants("Tate"));
    }
}
