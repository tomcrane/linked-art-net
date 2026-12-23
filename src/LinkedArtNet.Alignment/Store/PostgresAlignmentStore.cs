using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Data;
using System.Reflection;
using Npgsql;
using NpgsqlTypes;

namespace LinkedArtNet.Alignment.Store;

/// <summary>
/// The store on PostgreSQL (design decision 2), plain Npgsql, one schema in <c>Schema.sql</c>. Construct with a
/// connection string or a shared <see cref="NpgsqlDataSource"/>; call <see cref="InitialiseAsync"/> once per
/// process. Timestamps are UTC. Text keys are compared as stored; callers normalise with <see cref="StringKey"/>.
/// </summary>
public sealed class PostgresAlignmentStore : IAlignmentStore, IAsyncDisposable
{
    private readonly NpgsqlDataSource _db;
    private readonly bool _ownsDataSource;

    static PostgresAlignmentStore()
    {
        // Npgsql writes DateTime.MinValue and MaxValue as -infinity and infinity unless told not to; the first day of year 1
        // is MinValue exactly, and LoC has people born "approximately 1" (n82239358, Scribonius Largus). Set before any
        // data source is created by this process; the test fixture and the hosts construct the store first.
        AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
    }

    public PostgresAlignmentStore(string connectionString) : this(NpgsqlDataSource.Create(connectionString), ownsDataSource: true) { }

    public PostgresAlignmentStore(NpgsqlDataSource dataSource, bool ownsDataSource = false)
    {
        _db = dataSource;
        _ownsDataSource = ownsDataSource;
    }

    public ValueTask DisposeAsync() => _ownsDataSource ? _db.DisposeAsync() : ValueTask.CompletedTask;

    /// <summary>The connection source, for loaders that stage data beside the store's tables.</summary>
    public NpgsqlDataSource DataSource => _db;

    /// <summary>The schema statements, from the embedded Schema.sql.</summary>
    public static string SchemaSql { get; } = ReadSchema();

    private static string ReadSchema()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("LinkedArtNet.Alignment.Schema.sql") ?? throw new InvalidOperationException("Schema.sql is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>The version the embedded Schema.sql brings a store to: its last schema_version insert.</summary>
    public static int SchemaVersion { get; } = int.Parse(Regex.Matches(SchemaSql, @"insert into schema_version \(version\) values \((\d+)\)")[^1].Groups[1].Value, CultureInfo.InvariantCulture);

    /// <summary>
    /// Brings the store's schema up to date. A store already at the current version is left alone: the script's
    /// "create index if not exists" statements take a share lock on each table even when the index exists, and would
    /// wait behind a running load's insert transaction.
    /// </summary>
    public async Task InitialiseAsync(CancellationToken ct = default)
    {
        if (await CurrentSchemaVersionAsync(ct) >= SchemaVersion) return;
        // a migration may rebuild an index over millions of rows; no client timeout. The script runs as one transaction.
        // one upgrader at a time: two processes started together (the back end and a terminal command, 2026-12-08) each ran the
        // script and deadlocked on each other's table locks. The lock is the transaction's; the second finds the work done.
        await using var cmd = _db.CreateCommand("select pg_advisory_xact_lock(7203112023); " + SchemaSql);
        cmd.CommandTimeout = 0;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task<int> CurrentSchemaVersionAsync(CancellationToken ct)
    {
        await using var cmd = _db.CreateCommand("select coalesce(max(version), 0) from schema_version");
        try { return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture); }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UndefinedTable) { return 0; }
    }

    /// <summary>Drops every table of the store. For disposable test databases only.</summary>
    internal async Task DropAllAsync(CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("drop table if exists job_lines, jobs, fit_advice, desk_advice, family_advice, work_agents, work_lookups, cited_elsewhere, decisions, hyphenated_names, entity_equivalents, overrides, source_strings, authority_records, authority_sources, runs, entities, schema_version, getty_staging, triple_staging, memberships, notes, projects, users cascade; do $$ declare t text; begin for t in select tablename from pg_tables where schemaname = current_schema() and tablename like 'triple_staging_%' loop execute 'drop table if exists ' || quote_ident(t); end loop; end $$");
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // ---- entities --------------------------------------------------------------------------------------------------

    private const string EntityColumns = "e.id, e.dataset, e.class, e.label, e.labels, e.begin_earliest, e.begin_latest, e.end_earliest, e.end_latest, e.lifespan_text, e.nationalities, e.roles, e.status, e.merged_into, e.created_at, e.updated_at, e.run_id, e.set_aside_labels";

    public async Task<Entity> AddEntityAsync(string dataset, NewEntity entity, IdentifierScheme scheme, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var labels = (entity.Labels ?? []).Where(l => !string.IsNullOrWhiteSpace(l)).Distinct(StringComparer.Ordinal).ToArray();
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var id = entity.Id ?? scheme.Mint(entity.Class);
            await using var cmd = _db.CreateCommand(
                """
                insert into entities (id, dataset, class, label, labels, normalised_labels, begin_earliest, begin_latest, end_earliest, end_latest, lifespan_text, nationalities, roles, status, created_at, updated_at, run_id)
                values (@id, @dataset, @class, @label, @labels, @normalised, @b1, @b2, @e1, @e2, @ltext, @nat, @roles, @status, @now, @now, @run)
                on conflict (id) do nothing
                """);
            Add(cmd, "id", id); Add(cmd, "dataset", dataset); Add(cmd, "class", entity.Class.ToString()); Add(cmd, "label", entity.Label);
            Add(cmd, "labels", labels); Add(cmd, "normalised", NormalisedLabels(entity.Label, labels));
            AddLifespan(cmd, entity.Lifespan);
            Add(cmd, "nat", (entity.Nationalities ?? []).ToArray()); Add(cmd, "roles", (entity.Roles ?? []).ToArray());
            Add(cmd, "status", Status(entity.Status)); Add(cmd, "now", now); Add(cmd, "run", entity.RunId);
            var inserted = await cmd.ExecuteNonQueryAsync(ct);
            if (inserted == 1) return (await GetEntityAsync(id, ct))!;
            if (entity.Id is not null) throw new InvalidOperationException($"An entity with id {entity.Id} already exists.");
        }
        throw new InvalidOperationException("Could not mint an unused identifier after 20 attempts.");
    }

    public async Task<Entity?> GetEntityAsync(string id, CancellationToken ct = default)
    {
        var list = await QueryEntitiesAsync($"select {EntityColumns} from entities e where e.id = @id", cmd => Add(cmd, "id", id), ct);
        return list.SingleOrDefault();
    }

    public async Task<Entity?> ResolveEntityAsync(string id, CancellationToken ct = default)
    {
        var current = id;
        for (var hops = 0; hops < 10; hops++)
        {
            var entity = await GetEntityAsync(current, ct);
            if (entity is null) return null;
            if (entity.MergedInto is null) return entity;
            current = entity.MergedInto;
        }
        throw new InvalidOperationException($"Merge chain from {id} is longer than ten hops.");
    }

    public Task<IReadOnlyList<Entity>> FindEntitiesByLabelAsync(string normalisedLabel, string? dataset = null, EntityClass? cls = null, CancellationToken ct = default) =>
        QueryEntitiesAsync(
            $"select {EntityColumns} from entities e where e.normalised_labels @> @key and e.status <> 'merged'" +
            (dataset is null ? "" : " and e.dataset = @dataset") + (cls is null ? "" : " and e.class = @class") + " order by e.created_at",
            cmd => { Add(cmd, "key", new[] { normalisedLabel }); if (dataset is not null) Add(cmd, "dataset", dataset); if (cls is not null) Add(cmd, "class", cls.ToString()!); }, ct);

    public async Task<IReadOnlyList<Entity>> FindEntitiesByLabelsAsync(IReadOnlyList<string> normalisedLabels, string dataset, IReadOnlyList<EntityClass> classes, CancellationToken ct = default)
    {
        if (normalisedLabels.Count == 0 || classes.Count == 0) return [];
        var keysOf = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var found = await QueryEntitiesAsync(
            $"select {EntityColumns}, e.normalised_labels from entities e where e.normalised_labels && @keys and e.status <> 'merged' and e.dataset = @dataset and e.class = any(@classes) order by e.created_at",
            cmd => { Add(cmd, "keys", normalisedLabels.ToArray()); Add(cmd, "dataset", dataset); Add(cmd, "classes", classes.Select(c => c.ToString()).ToArray()); }, ct, keysOf);
        if (found.Count < 2) return found;
        // the order of the questions asked one by one: by class, then by key, then as made
        var ordered = new List<Entity>(found.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var cls in classes)
            foreach (var key in normalisedLabels)
                foreach (var e in found)
                    if (e.Class == cls && keysOf[e.Id].Contains(key, StringComparer.Ordinal) && seen.Add(e.Id)) ordered.Add(e);
        return ordered;
    }

    public Task<IReadOnlyList<Entity>> ListEntitiesAsync(string dataset, string? equivalentSource = null, string? afterId = null, int limit = 500, CancellationToken ct = default) =>
        QueryEntitiesAsync(
            $"select {EntityColumns} from entities e where e.dataset = @dataset and e.merged_into is null"
            + (afterId is null ? "" : " and e.id > @after")
            + (equivalentSource is null ? "" : " and exists (select 1 from entity_equivalents q where q.entity_id = e.id and q.source = @source)")
            + " order by e.id limit @limit",
            cmd => { Add(cmd, "dataset", dataset); if (afterId is not null) Add(cmd, "after", afterId); if (equivalentSource is not null) Add(cmd, "source", equivalentSource); Add(cmd, "limit", limit); }, ct);

    public Task<IReadOnlyList<Entity>> FindEntitiesByLabelContainingAsync(string dataset, string containing, int limit = 20, CancellationToken ct = default)
    {
        if (containing.Length == 0) return Task.FromResult<IReadOnlyList<Entity>>([]);
        var pattern = "%" + containing.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
        return QueryEntitiesAsync(
            $"select {EntityColumns} from entities e where e.dataset = @dataset and e.merged_into is null and exists (select 1 from unnest(e.normalised_labels) l where l like @pattern) order by e.label limit @limit",
            cmd => { Add(cmd, "dataset", dataset); Add(cmd, "pattern", pattern); Add(cmd, "limit", limit); }, ct);
    }

    public Task<IReadOnlyList<Entity>> FindEntitiesByEquivalentAsync(string uri, CancellationToken ct = default) =>
        QueryEntitiesAsync($"select {EntityColumns} from entities e join entity_equivalents q on q.entity_id = e.id where q.uri = @uri order by e.created_at", cmd => Add(cmd, "uri", uri), ct);

    public async Task<IReadOnlySet<string>> CompositeEntityIdsAsync(IReadOnlyCollection<string> entityIds, CancellationToken ct = default)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        if (entityIds.Count == 0) return found;
        await using var cmd = _db.CreateCommand("select distinct entity_id from decisions where valid and method = 'composite' and entity_id = any(@ids)");
        Add(cmd, "ids", entityIds.ToArray());
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found.Add(r.GetString(0));
        return found;
    }

    public async Task<IReadOnlyList<Entity>> CompositePartEntitiesAsync(string entityId, CancellationToken ct = default)
    {
        var ids = new List<string>();
        await using (var cmd = _db.CreateCommand(
            """
            select pd.entity_id
              from source_string_parts p
              join decisions pd on pd.source_string_id = p.part_id and pd.valid and pd.entity_id is not null
             where p.parent_id = (select min(d.source_string_id) from decisions d where d.valid and d.method = 'composite' and d.entity_id = @id)
             order by p.position
            """))
        {
            Add(cmd, "id", entityId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) ids.Add(r.GetString(0));
        }
        var parts = new List<Entity>(ids.Count);
        foreach (var id in ids)
            if (await ResolveEntityAsync(id, ct) is { } part && part.Id != entityId) parts.Add(part);
        return parts;
    }

    public async Task<IReadOnlyList<(string EntityId, string AdviceJson, IReadOnlyList<string> Equivalents)>> DeskAboutAsync(string dataset, CancellationToken ct = default)
    {
        var rows = new List<(string, string, IReadOnlyList<string>)>();
        await using var cmd = _db.CreateCommand(
            """
            select coalesce(m.id, e.id), a.advice::text,
                   array(select q.uri from entity_equivalents q where q.entity_id = coalesce(m.id, e.id))
              from desk_advice a
              join decisions d on d.source_string_id = a.string_id and d.valid and d.method = 'human' and d.entity_id is not null
              join entities e on e.id = d.entity_id
              left join entities m on m.id = e.merged_into
             where a.dataset = @dataset and coalesce(a.advice ->> 'About', '') <> ''
             order by 1
            """);
        Add(cmd, "dataset", dataset);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) rows.Add((r.GetString(0), r.GetString(1), r.GetFieldValue<string[]>(2)));
        return rows;
    }

    public async Task<IReadOnlyList<(string RecordId, string? Title)>> RecordTitlesAsync(string dataset, string system, CancellationToken ct = default)
    {
        var rows = new List<(string, string?)>();
        await using var cmd = _db.CreateCommand("select record_id, title from records where dataset = @dataset and system = @system order by record_id");
        Add(cmd, "dataset", dataset); Add(cmd, "system", system);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) rows.Add((r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1)));
        return rows;
    }

    public async Task<IReadOnlyList<(string EntityId, string RecordId, string FieldsJson)>> RecordsNamingEntitiesAsync(string dataset, string system, CancellationToken ct = default)
    {
        var rows = new List<(string, string, string)>();
        await using var cmd = _db.CreateCommand(
            """
            select distinct coalesce(m.id, e.id), r.record_id, r.fields::text
              from occurrences o
              join decisions d on d.source_string_id = o.string_id and d.valid and d.entity_id is not null
              join entities e on e.id = d.entity_id
              left join entities m on m.id = e.merged_into
              join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
             where o.dataset = @dataset and o.system = @system
             order by 1, 2
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "system", system);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) rows.Add((r.GetString(0), r.GetString(1), r.GetString(2)));
        return rows;
    }

    public async Task<IReadOnlyDictionary<string, int>> WaitingEntitiesAsync(string dataset, CancellationToken ct = default)
    {
        var waiting = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var cmd = _db.CreateCommand(
            """
            select coalesce(m.id, e.id),
                   max(case when jsonb_typeof(d.evidence::jsonb -> 'groups') = 'array' then jsonb_array_length(d.evidence::jsonb -> 'groups') else 0 end)
              from decisions d
              join source_strings s on s.id = d.source_string_id
              join entities e on e.id = d.entity_id
              left join entities m on m.id = e.merged_into
             where s.dataset = @dataset and d.valid and d.method = 'queued'
             group by 1
            """);
        Add(cmd, "dataset", dataset);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) waiting[r.GetString(0)] = r.GetInt32(1);
        return waiting;
    }

    public async Task<IReadOnlyList<Output.RecordName>> RecordNamesAsync(string dataset, string system, string recordId, CancellationToken ct = default)
    {
        var names = new List<Output.RecordName>();
        await using var cmd = _db.CreateCommand(
            """
            select o.field, o.position, s.raw, coalesce(rm.id, re.id, m.id, e.id), coalesce(rm.class, re.class, m.class, e.class), coalesce(rm.label, re.label, m.label, e.label),
                   o.parent_string_id is not null and exists (select 1 from decisions pd where pd.source_string_id = o.parent_string_id and pd.valid and pd.entity_id is not null),
                   coalesce(rd.method, d.method)
              from occurrences o
              join source_strings s on s.id = o.string_id
              left join decisions d on d.source_string_id = s.id and d.valid
              left join entities e on e.id = d.entity_id
              left join entities m on m.id = e.merged_into
              -- a name decided record by record: this record's own decision comes first
              left join record_decisions rd on rd.dataset = o.dataset and rd.system = o.system and rd.record_id = o.record_id and rd.field = o.field
                                           and rd.normalised = s.normalised and rd.valid
              left join entities re on re.id = rd.entity_id
              left join entities rm on rm.id = re.merged_into
             where o.dataset = @dataset and o.system = @system and o.record_id = @record
             order by o.position, o.string_id
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "system", system); Add(cmd, "record", recordId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            names.Add(new(r.GetString(0), r.GetInt32(1), r.GetString(2), Str(r, 3), Str(r, 4) is { } cls ? Enum.Parse<EntityClass>(cls) : null, Str(r, 5), r.GetBoolean(6), Str(r, 7)));
        return names;
    }

    public async Task<bool> SetLabelAsideAsync(string entityId, string name, bool aside, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        string? label; string[] labels; string[] set;
        await using (var cmd = new NpgsqlCommand("select label, labels, set_aside_labels from entities where id = @id for update", conn, tx))
        {
            Add(cmd, "id", entityId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (!await r.ReadAsync(ct)) throw new KeyNotFoundException($"No entity {entityId}.");
            label = Str(r, 0); labels = r.GetFieldValue<string[]>(1); set = r.GetFieldValue<string[]>(2);
        }
        if (aside)
        {
            if (name == label) throw new InvalidOperationException("The entity's own label cannot be set aside: change the label first.");
            if (!labels.Contains(name, StringComparer.Ordinal) || set.Contains(name, StringComparer.Ordinal)) return false;
            labels = labels.Where(l => l != name).ToArray(); set = [.. set, name];
        }
        else
        {
            if (!set.Contains(name, StringComparer.Ordinal)) return false;
            set = set.Where(l => l != name).ToArray(); if (name != label && !labels.Contains(name, StringComparer.Ordinal)) labels = [.. labels, name];
        }
        await using (var cmd = new NpgsqlCommand("update entities set labels = @labels, normalised_labels = @normalised, set_aside_labels = @set, updated_at = @now where id = @id", conn, tx))
        {
            Add(cmd, "id", entityId); Add(cmd, "labels", labels); Add(cmd, "normalised", NormalisedLabels(label, labels)); Add(cmd, "set", set); Add(cmd, "now", DateTimeOffset.UtcNow);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task UpdateEntityAsync(Entity entity, CancellationToken ct = default)
    {
        // a name set aside stays out, whoever holds the entity and however old their copy of it (schema version 12)
        string[] aside = [];
        await using (var read = _db.CreateCommand("select set_aside_labels from entities where id = @id"))
        {
            Add(read, "id", entity.Id);
            if (await read.ExecuteScalarAsync(ct) is string[] found) aside = found;
        }
        var labels = entity.Labels.Where(l => !string.IsNullOrWhiteSpace(l) && !aside.Contains(l, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToArray();
        await using var cmd = _db.CreateCommand(
            """
            update entities set class = @class, label = @label, labels = @labels, normalised_labels = @normalised, begin_earliest = @b1, begin_latest = @b2, end_earliest = @e1, end_latest = @e2,
                lifespan_text = @ltext, nationalities = @nat, roles = @roles, status = @status, updated_at = @now
            where id = @id
            """);
        Add(cmd, "id", entity.Id); Add(cmd, "class", entity.Class.ToString()); Add(cmd, "label", entity.Label); Add(cmd, "labels", labels); Add(cmd, "normalised", NormalisedLabels(entity.Label, labels));
        AddLifespan(cmd, entity.Lifespan); Add(cmd, "nat", entity.Nationalities.ToArray()); Add(cmd, "roles", entity.Roles.ToArray());
        Add(cmd, "status", Status(entity.Status)); Add(cmd, "now", DateTimeOffset.UtcNow);
        if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new KeyNotFoundException($"No entity {entity.Id}.");
    }

    public async Task AddEquivalentAsync(string entityId, Equivalent equivalent, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using (var cmd = new NpgsqlCommand(
            """
            insert into entity_equivalents (entity_id, uri, source, method, confidence, decided_at, dataset_version, run_id)
            values (@entity, @uri, @source, @method, @confidence, @at, @version, @run)
            on conflict (entity_id, uri) do update set source = excluded.source, method = excluded.method, confidence = excluded.confidence, decided_at = excluded.decided_at, dataset_version = excluded.dataset_version, run_id = excluded.run_id
            """, conn, tx))
        {
            Add(cmd, "entity", entityId); Add(cmd, "uri", equivalent.Uri); Add(cmd, "source", equivalent.Source); Add(cmd, "method", equivalent.Method);
            Add(cmd, "confidence", equivalent.Confidence); Add(cmd, "at", equivalent.DecidedAt.ToUniversalTime()); Add(cmd, "version", equivalent.DatasetVersion); Add(cmd, "run", equivalent.RunId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await using (var cmd = new NpgsqlCommand("update entities set status = 'aligned', updated_at = @now where id = @id and status = 'provisional'", conn, tx))
        {
            Add(cmd, "id", entityId); Add(cmd, "now", DateTimeOffset.UtcNow);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task MergeAsync(string loserId, string survivorId, string? reviewer, CancellationToken ct = default)
    {
        if (loserId == survivorId) throw new ArgumentException("An entity cannot be merged into itself.");
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var now = DateTimeOffset.UtcNow;
        // lock both rows; the survivor is followed to the end of its merge chain, and a loser already merged, or sitting on that chain, is refused
        string? loserDataset = null, loserStatus = null;
        await using (var cmd = new NpgsqlCommand("select dataset, status from entities where id = @id for update", conn, tx))
        {
            Add(cmd, "id", loserId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) { loserDataset = r.GetString(0); loserStatus = r.GetString(1); }
        }
        if (loserDataset is null) throw new InvalidOperationException($"Entity {loserId} does not exist.");
        if (loserStatus == "merged") throw new InvalidOperationException($"Entity {loserId} is already merged.");
        var chain = new List<string>();
        for (var current = survivorId; ;)
        {
            if (current == loserId) throw new InvalidOperationException($"Entity {survivorId} resolves through {loserId}: the merge would make a cycle.");
            if (chain.Contains(current) || chain.Count > 10) throw new InvalidOperationException($"Merge chain from {survivorId} does not end.");
            chain.Add(current);
            string? next = null, dataset = null;
            await using (var cmd = new NpgsqlCommand("select merged_into, dataset from entities where id = @id for update", conn, tx))
            {
                Add(cmd, "id", current);
                await using var r = await cmd.ExecuteReaderAsync(ct);
                if (!await r.ReadAsync(ct)) throw new InvalidOperationException($"Entity {current} does not exist.");
                next = Str(r, 0); dataset = r.GetString(1);
            }
            if (dataset != loserDataset) throw new InvalidOperationException("Entities of different projects cannot be merged.");
            if (next is null) { survivorId = current; break; }
            current = next;
        }
        await using (var cmd = new NpgsqlCommand(
            """
            insert into entity_equivalents (entity_id, uri, source, method, confidence, decided_at, dataset_version, run_id)
            select @survivor, uri, source, method, confidence, decided_at, dataset_version, run_id from entity_equivalents where entity_id = @loser
            on conflict (entity_id, uri) do nothing
            """, conn, tx))
        {
            Add(cmd, "survivor", survivorId); Add(cmd, "loser", loserId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await using (var cmd = new NpgsqlCommand("delete from entity_equivalents where entity_id = @loser", conn, tx)) { Add(cmd, "loser", loserId); await cmd.ExecuteNonQueryAsync(ct); }
        await using (var cmd = new NpgsqlCommand("update decisions set entity_id = @survivor where entity_id = @loser and valid", conn, tx)) { Add(cmd, "survivor", survivorId); Add(cmd, "loser", loserId); await cmd.ExecuteNonQueryAsync(ct); }
        // the records decided each for itself follow as the strings do (seen as a user, 2026-11-24: three records of "Newport" decided on an
        // entity stayed on its id when it was merged into another)
        await using (var cmd = new NpgsqlCommand("update record_decisions set entity_id = @survivor where entity_id = @loser and valid", conn, tx)) { Add(cmd, "survivor", survivorId); Add(cmd, "loser", loserId); await cmd.ExecuteNonQueryAsync(ct); }
        await using (var cmd = new NpgsqlCommand("update entities set status = 'merged', merged_into = @survivor, updated_at = @now where id = @loser and status <> 'merged'", conn, tx))
        {
            Add(cmd, "survivor", survivorId); Add(cmd, "loser", loserId); Add(cmd, "now", now);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new InvalidOperationException($"Entity {loserId} does not exist or is already merged.");
        }
        await using (var cmd = new NpgsqlCommand("update entities set updated_at = @now, status = case when status = 'provisional' and exists (select 1 from entity_equivalents where entity_id = @survivor) then 'aligned' else status end where id = @survivor", conn, tx))
        {
            Add(cmd, "survivor", survivorId); Add(cmd, "now", now);
            if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new InvalidOperationException($"Entity {survivorId} does not exist.");
        }
        // the loser's labels come across, so its spellings keep finding the survivor
        // and a name set aside on either stays aside on the survivor
        string? loserLabel = null; string[] loserLabels = []; string? survivorLabel = null; string[] survivorLabels = []; var setAside = new List<string>();
        await using (var cmd = new NpgsqlCommand("select id, label, labels, set_aside_labels from entities where id in (@loser, @survivor)", conn, tx))
        {
            Add(cmd, "loser", loserId); Add(cmd, "survivor", survivorId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                if (r.GetString(0) == loserId) { loserLabel = Str(r, 1); loserLabels = r.GetFieldValue<string[]>(2); }
                else { survivorLabel = Str(r, 1); survivorLabels = r.GetFieldValue<string[]>(2); }
                setAside.AddRange(r.GetFieldValue<string[]>(3));
            }
        }
        var asideNow = setAside.Where(l => l != survivorLabel).Distinct(StringComparer.Ordinal).ToArray();
        var merged = survivorLabels.Concat(loserLabels).Append(loserLabel).OfType<string>().Where(l => l.Length > 0 && l != survivorLabel && !asideNow.Contains(l, StringComparer.Ordinal)).Distinct(StringComparer.Ordinal).ToArray();
        await using (var cmd = new NpgsqlCommand("update entities set labels = @labels, normalised_labels = @normalised, set_aside_labels = @set where id = @survivor", conn, tx))
        {
            Add(cmd, "survivor", survivorId); Add(cmd, "labels", merged); Add(cmd, "normalised", NormalisedLabels(survivorLabel, merged)); Add(cmd, "set", asideNow);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    private async Task<IReadOnlyList<Entity>> QueryEntitiesAsync(string sql, Action<NpgsqlCommand> bind, CancellationToken ct, Dictionary<string, string[]>? normalisedLabels = null)
    {
        var entities = new List<Entity>();
        await using (var cmd = _db.CreateCommand(sql))
        {
            bind(cmd);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                entities.Add(new Entity(
                    r.GetString(0), r.GetString(1), Enum.Parse<EntityClass>(r.GetString(2)), Str(r, 3), r.GetFieldValue<string[]>(4),
                    ReadLifespan(r, 5), r.GetFieldValue<string[]>(10), r.GetFieldValue<string[]>(11),
                    Enum.Parse<EntityStatus>(r.GetString(12), ignoreCase: true), Str(r, 13), [], r.GetFieldValue<DateTimeOffset>(14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16)) { SetAsideLabels = r.GetFieldValue<string[]>(17) });
                // (a query that asks for them after the entity's columns: the keys each entity is filed under)
                normalisedLabels?.TryAdd(r.GetString(0), r.GetFieldValue<string[]>(18));
            }
        }
        if (entities.Count == 0) return entities;
        var byId = entities.ToDictionary(e => e.Id, e => new List<Equivalent>());
        await using (var cmd = _db.CreateCommand("select entity_id, uri, source, method, confidence, decided_at, dataset_version, run_id from entity_equivalents where entity_id = any(@ids) order by decided_at"))
        {
            Add(cmd, "ids", byId.Keys.ToArray());
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                byId[r.GetString(0)].Add(new Equivalent(r.GetString(1), r.GetString(2), r.GetString(3), r.GetDouble(4), r.GetFieldValue<DateTimeOffset>(5), Str(r, 6), Str(r, 7)));
        }
        return entities.Select(e => e with { Equivalents = byId[e.Id] }).ToList();
    }

    /// <summary>A session-level advisory lock on a key, held on its own connection until disposed: two writers that would create an entity for the same authority URI take turns.</summary>
    public async Task<IAsyncDisposable> LockAsync(string key, CancellationToken ct = default)
    {
        var conn = await _db.OpenConnectionAsync(ct);
        try
        {
            await using var take = new NpgsqlCommand("select pg_advisory_lock(hashtext(@key))", conn);
            take.Parameters.AddWithValue("key", key);
            await take.ExecuteNonQueryAsync(ct);
        }
        catch { await conn.DisposeAsync(); throw; }
        return new AdvisoryLock(conn, key);
    }

    private sealed class AdvisoryLock(NpgsqlConnection conn, string key) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await using var release = new NpgsqlCommand("select pg_advisory_unlock(hashtext(@key))", conn);
                release.Parameters.AddWithValue("key", key);
                await release.ExecuteNonQueryAsync();
            }
            finally { await conn.DisposeAsync(); }
        }
    }

    /// <summary>Recomputes every entity's and authority record's lookup keys from its labels, after the key rules change (<see cref="StringKey.Variants"/>). Returns how many rows were rewritten.</summary>
    public async Task<(int Entities, int AuthorityRecords)> ReindexLabelsAsync(string? source = null, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var entities = await ReindexAsync("entities", "id", null, progress, ct);
        var records = await ReindexAsync("authority_records", "uri", source, progress, ct);
        await using (var cmd = _db.CreateCommand("analyze entities; analyze authority_records")) await cmd.ExecuteNonQueryAsync(ct);
        return (entities, records);
    }

    private async Task<int> ReindexAsync(string table, string keyColumn, string? source, IProgress<string>? progress, CancellationToken ct)
    {
        var seen = 0; var written = 0;
        string? after = null;
        while (true)
        {
            var batch = new List<(string Key, string? Label, string[] Labels, string[] Current)>();
            await using (var cmd = _db.CreateCommand($"select {keyColumn}, label, labels, normalised_labels from {table} where true"
                + (source is null ? "" : " and source = @source") + (after is null ? "" : $" and {keyColumn} > @after") + $" order by {keyColumn} limit 2000"))
            {
                if (source is not null) Add(cmd, "source", source);
                if (after is not null) Add(cmd, "after", after);
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct)) batch.Add((r.GetString(0), Str(r, 1), r.GetFieldValue<string[]>(2), r.GetFieldValue<string[]>(3)));
            }
            if (batch.Count == 0) break;
            await using (var conn = await _db.OpenConnectionAsync(ct))
            await using (var b = conn.CreateBatch())
            {
                foreach (var (key, label, labels, current) in batch)
                {
                    var keys = NormalisedLabels(label, labels);
                    if (keys.SequenceEqual(current, StringComparer.Ordinal)) continue; // already current: no write, no index churn
                    var c = new NpgsqlBatchCommand($"update {table} set normalised_labels = @n where {keyColumn} = @k");
                    c.Parameters.AddWithValue("n", keys); c.Parameters.AddWithValue("k", key);
                    b.BatchCommands.Add(c);
                    written++;
                }
                if (b.BatchCommands.Count > 0) await b.ExecuteNonQueryAsync(ct);
            }
            seen += batch.Count;
            after = batch[^1].Key;
            if (seen % 20000 == 0) progress?.Report($"{table}: {seen:N0} checked, {written:N0} rewritten");
        }
        return written;
    }

    /// <summary>Removes a source's records that a load did not touch (fetched before the load began): retired or merged ids. Returns how many went.</summary>
    public async Task<int> RetireAuthoritiesAsync(string source, DateTimeOffset notFetchedSince, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from authority_records where source = @source and fetched_at < @since; "
            + "update authority_sources set records = (select count(*) from authority_records where source = @source) where source = @source");
        Add(cmd, "source", source); Add(cmd, "since", notFetchedSince.ToUniversalTime());
        cmd.CommandTimeout = 0;
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// Gives an undated LoC person the dates of the one Wikidata item that names it (doc 10 section 7.6, written by hand on
    /// 2026-10-24: 354,991 records; the owner's sample of twenty read right). Half of LoC's personal headings carry no dates, and
    /// the item that links to one usually has them. The filter is the measured one: the item is a person with dates and carries
    /// one LoC id only (a merged item spreads nothing), and the heading's surname stands in one of the item's labels. The item is
    /// kept on the record as <c>datesFrom</c>, so the dates' provenance shows and the step can be taken back. Only records with
    /// no dates are written, so it may be run again at any time; a load of LoC names runs it at its end, because a load writes
    /// each record afresh (the reload of 2026-11-28 lost every one of these dates, and the reconcile after it read 106 records
    /// of the run before as undated). Returns how many records were dated.
    /// </summary>
    public async Task<int> DateLocPersonsThroughWikidataAsync(CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            with links as (
              select w.uri as item, w.normalised_labels as wlabels, w.begin_earliest, w.begin_latest, w.end_earliest, w.end_latest, w.lifespan_text, u.loc_uri
              from authority_records w cross join lateral unnest(w.same_as) as u(loc_uri)
              where w.source = 'wikidata' and w.type = 'Person' and u.loc_uri like 'http://id.loc.gov/%'
                and (w.begin_earliest is not null or w.end_latest is not null)
                and cardinality(array(select x from unnest(w.same_as) x where x like 'http://id.loc.gov/%')) = 1)
            update authority_records a
               set begin_earliest = l.begin_earliest, begin_latest = l.begin_latest, end_earliest = l.end_earliest, end_latest = l.end_latest,
                   lifespan_text = l.lifespan_text, data = coalesce(a.data, '{}'::jsonb) || jsonb_build_object('datesFrom', l.item)
              from links l
             where a.uri = l.loc_uri and a.source = 'loc' and a.type = 'Person'
               and a.begin_earliest is null and a.begin_latest is null and a.end_earliest is null and a.end_latest is null
               and exists (select 1 from unnest(l.wlabels) wl where wl like '%' || lower(split_part(a.label, ',', 1)) || '%')
            """);
        cmd.CommandTimeout = 0;
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> RemoveEquivalentAsync(string entityId, string uri, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from entity_equivalents where entity_id = @e and uri = @uri");
        Add(cmd, "e", entityId); Add(cmd, "uri", uri);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public Task<IReadOnlyList<Entity>> BrowseEntitiesAsync(string dataset, EntityStatus? status = null, EntityClass? cls = null, string? afterId = null, int limit = 50, CancellationToken ct = default) =>
        QueryEntitiesAsync(
            $"select {EntityColumns} from entities e where e.dataset = @dataset and e.merged_into is null"
            + (status is null ? "" : " and e.status = @status") + (cls is null ? "" : " and e.class = @class") + (afterId is null ? "" : " and e.id > @after")
            + " order by e.id limit @limit",
            cmd => { Add(cmd, "dataset", dataset); if (status is not null) Add(cmd, "status", Status(status.Value)); if (cls is not null) Add(cmd, "class", cls.ToString()!); if (afterId is not null) Add(cmd, "after", afterId); Add(cmd, "limit", limit); }, ct);

    public async Task<IReadOnlyList<DecidedString>> StringsForEntityAsync(string entityId, int limit = 200, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"select {StringColumns}, {DecisionColumns} from decisions d join source_strings s on s.id = d.source_string_id where d.entity_id = @e and d.valid order by s.context, s.raw limit @limit");
        Add(cmd, "e", entityId); Add(cmd, "limit", limit);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var s = ReadString(r);
            var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
            list.Add(new DecidedString(s, d));
        }
        return list;
    }

    public async Task<IReadOnlyList<SourceString>> FindStringsAsync(string dataset, string containing, int limit = 200, CancellationToken ct = default)
    {
        var pattern = "%" + containing.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        await using var cmd = _db.CreateCommand($"select {StringColumns} from source_strings s where s.dataset = @dataset and s.normalised like @pattern order by s.raw limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "pattern", pattern); Add(cmd, "limit", limit);
        var list = new List<SourceString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadString(r));
        return list;
    }

    public async Task<bool> ReopenStringAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update decisions set valid = false where source_string_id = @s and valid");
        Add(cmd, "s", stringId);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public Task<IReadOnlyList<Entity>> EntitiesSharingLabelAsync(string dataset, CancellationToken ct = default) =>
        QueryEntitiesAsync(
            $"""
            with twins as (
              select class, lower(trim(label)) as l from entities
              where dataset = @dataset and merged_into is null and label is not null
              group by class, lower(trim(label)) having count(*) > 1)
            select {EntityColumns} from entities e
            join twins t on t.class = e.class and t.l = lower(trim(e.label))
            where e.dataset = @dataset and e.merged_into is null
            order by e.class, lower(trim(e.label)), e.created_at, e.id
            """, cmd => Add(cmd, "dataset", dataset), ct);

    public async Task<bool> RemoveProvisionalIfUnreferencedAsync(string entityId, CancellationToken ct = default, bool withMerged = false)
    {
        // as the undo does: the superseded decisions that still name the placeholder let go of it first (the foreign key), then it goes
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using var cmd = new NpgsqlCommand(
            """
            create temp table remove_entity on commit drop as
              with recursive family as (
                  select e.id, true as head from entities e where e.id = @id and e.status = 'provisional' and e.merged_into is null
                  union
                  select m.id, false from entities m join family f on m.merged_into = f.id)
              select f.id, f.head from family f
              where not exists (select 1 from family x join decisions d on d.entity_id = x.id and d.valid)
                and not exists (select 1 from family x join entity_equivalents q on q.entity_id = x.id)
                and (@merged or (select count(*) from family) = 1);
            update decisions set entity_id = null where not valid and entity_id in (select id from remove_entity)
            """, conn, tx);
        cmd.Parameters.AddWithValue("id", entityId); cmd.Parameters.AddWithValue("merged", withMerged);
        await cmd.ExecuteNonQueryAsync(ct);
        // the delete on its own, so that what it reports is the entity and not the decisions let go before it: counted together, an
        // entity with a superseded decision was removed and reported as kept (found by a test, 2026-11-22)
        await using var delete = new NpgsqlCommand("delete from entities where id in (select id from remove_entity)", conn, tx);
        var removed = await delete.ExecuteNonQueryAsync(ct) >= 1;
        await tx.CommitAsync(ct);
        return removed;
    }

    public async Task<IReadOnlyList<(string Id, string? Label)>> UnreferencedEntitiesAsync(string dataset, DateTimeOffset since, string? entityId, bool remove, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var list = new List<(string, string?)>();
        await using (var cmd = new NpgsqlCommand(
            """
            create temp table unreferenced on commit drop as
            select e.id, e.label from entities e
            where e.dataset = @dataset and e.created_at >= @since and e.merged_into is null and (@id is null or e.id = @id)
              and not exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
              and not exists (select 1 from record_decisions d where d.entity_id = e.id and d.valid)
              and not exists (select 1 from entities m where m.merged_into = e.id)
              and not exists (select 1 from published_as p where p.entity_id = e.id)
              and not exists (select 1 from notes n where n.dataset = e.dataset and n.target = e.id)
              and not exists (select 1 from overrides o where o.dataset = e.dataset and o.target = e.id)
              and not exists (select 1 from cited_elsewhere c where c.entity_id = e.id);
            select id, label from unreferenced order by id
            """, conn, tx))
        {
            cmd.Parameters.AddWithValue("dataset", dataset); cmd.Parameters.AddWithValue("since", since);
            cmd.Parameters.Add(new NpgsqlParameter("id", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)entityId ?? DBNull.Value });
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1)));
        }
        if (remove && list.Count > 0)
        {
            // the decisions taken back, which still name it, let go of it first (the foreign keys), as for a placeholder
            await using var go = new NpgsqlCommand(
                """
                update decisions set entity_id = null where not valid and entity_id in (select id from unreferenced);
                update record_decisions set entity_id = null where not valid and entity_id in (select id from unreferenced);
                delete from entity_equivalents where entity_id in (select id from unreferenced);
                delete from entities where id in (select id from unreferenced)
                """, conn, tx);
            await go.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return list;
    }

    public async Task<IReadOnlySet<string>> UnstoodEntityIdsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select e.id from entities e where e.dataset = @dataset and e.status = 'provisional' and e.merged_into is null
              and not exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
              and not exists (select 1 from entities m where m.merged_into = e.id)
              and not exists (select 1 from entity_equivalents q where q.entity_id = e.id)
            """);
        Add(cmd, "dataset", dataset);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) ids.Add(reader.GetString(0));
        return ids;
    }

    public async Task<int> RemoveOrphanProvisionalsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            delete from entities e where e.dataset = @dataset and e.status = 'provisional' and e.merged_into is null
              and not exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
              and not exists (select 1 from entities m where m.merged_into = e.id)
              and not exists (select 1 from entity_equivalents q where q.entity_id = e.id)
              and not exists (select 1 from decisions d where d.entity_id = e.id)
            """);
        Add(cmd, "dataset", dataset);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    // ---- source strings --------------------------------------------------------------------------------------------

    private const string StringColumns = "s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences";

    public async Task<SourceString> CollectAsync(string dataset, string context, string raw, string? parsedJson = null, CancellationToken ct = default, bool count = true)
    {
        var normalised = StringKey.Normalise(raw);
        if (normalised.Length == 0) throw new ArgumentException("An empty string cannot be collected.", nameof(raw));
        await using var cmd = _db.CreateCommand(
            $"""
            insert into source_strings as s (dataset, context, raw, normalised, parsed, first_seen, last_seen, occurrences)
            values (@dataset, @context, @raw, @normalised, @parsed, @now, @now, 1)
            on conflict (dataset, context, normalised) do update set last_seen = @now, occurrences = s.occurrences + {(count ? 1 : 0)}, parsed = coalesce(excluded.parsed, s.parsed)
            returning {StringColumns}
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "context", context); Add(cmd, "raw", raw.Trim()); Add(cmd, "normalised", normalised); AddJson(cmd, "parsed", parsedJson); Add(cmd, "now", DateTimeOffset.UtcNow);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return ReadString(r);
    }

    public async Task<SourceString?> GetSourceStringAsync(long id, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {StringColumns} from source_strings s where s.id = @id");
        Add(cmd, "id", id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadString(r) : null;
    }

    public async Task<SourceString?> FindSourceStringAsync(string dataset, string context, string raw, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {StringColumns} from source_strings s where s.dataset = @dataset and s.context = @context and s.normalised = @normalised");
        Add(cmd, "dataset", dataset); Add(cmd, "context", context); Add(cmd, "normalised", StringKey.Normalise(raw));
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadString(r) : null;
    }

    public async Task<IReadOnlyList<SourceString>> UndecidedAsync(string dataset, int limit = 1000, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {StringColumns} from source_strings s where s.dataset = @dataset and not exists (select 1 from decisions d where d.source_string_id = s.id and d.valid) order by s.first_seen, s.id limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "limit", limit);
        var list = new List<SourceString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadString(r));
        return list;
    }

    private static SourceString ReadString(NpgsqlDataReader r) =>
        new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), Str(r, 5), r.GetFieldValue<DateTimeOffset>(6), r.GetFieldValue<DateTimeOffset>(7), r.GetInt32(8));

    // ---- decisions -------------------------------------------------------------------------------------------------

    private const string DecisionColumns = "d.id, d.source_string_id, d.entity_id, d.method, d.evidence::text, d.reviewer, d.decided_at, d.dataset_version, d.run_id, d.valid, d.supersedes";

    public async Task<Decision> DecideAsync(long sourceStringId, string? entityId, string method, string? evidenceJson = null, string? reviewer = null, string? datasetVersion = null, string? runId = null, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        // the string row is the lock: two deciders for one string take turns, and the unique index on valid decisions is the backstop
        await using (var cmd = new NpgsqlCommand("select 1 from source_strings where id = @s for update", conn, tx))
        {
            Add(cmd, "s", sourceStringId);
            if (await cmd.ExecuteScalarAsync(ct) is null) throw new KeyNotFoundException($"No source string {sourceStringId}.");
        }
        long? superseded;
        await using (var cmd = new NpgsqlCommand("update decisions set valid = false where source_string_id = @s and valid returning id", conn, tx))
        {
            Add(cmd, "s", sourceStringId);
            superseded = (long?)await cmd.ExecuteScalarAsync(ct);
        }
        long id;
        await using (var cmd = new NpgsqlCommand(
            """
            insert into decisions (source_string_id, entity_id, method, evidence, reviewer, decided_at, dataset_version, run_id, valid, supersedes)
            values (@s, @entity, @method, @evidence, @reviewer, @now, @version, @run, true, @supersedes) returning id
            """, conn, tx))
        {
            Add(cmd, "s", sourceStringId); Add(cmd, "entity", entityId); Add(cmd, "method", method); AddJson(cmd, "evidence", evidenceJson); Add(cmd, "reviewer", reviewer);
            Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "version", datasetVersion); Add(cmd, "run", runId); Add(cmd, "supersedes", superseded);
            id = (long)(await cmd.ExecuteScalarAsync(ct))!;
        }
        await tx.CommitAsync(ct);
        return (await GetDecisionAsync(id, ct))!;
    }

    private async Task<Decision?> GetDecisionAsync(long id, CancellationToken ct)
    {
        await using var cmd = _db.CreateCommand($"select {DecisionColumns} from decisions d where d.id = @id");
        Add(cmd, "id", id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadDecision(r) : null;
    }

    public async Task<bool> HasValidDecisionAsync(string entityId, string method, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select exists (select 1 from decisions where entity_id = @e and method = @m and valid)");
        Add(cmd, "e", entityId); Add(cmd, "m", method);
        return (bool)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task<Decision?> DecisionForAsync(long sourceStringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {DecisionColumns} from decisions d where d.source_string_id = @s and d.valid order by d.decided_at desc limit 1");
        Add(cmd, "s", sourceStringId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadDecision(r) : null;
    }

    public async Task<Entity?> ResolveAsync(string dataset, string context, string raw, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select d.entity_id from source_strings s join decisions d on d.source_string_id = s.id and d.valid
            where s.dataset = @dataset and s.context = @context and s.normalised = @normalised order by d.decided_at desc limit 1
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "context", context); Add(cmd, "normalised", StringKey.Normalise(raw));
        var entityId = await cmd.ExecuteScalarAsync(ct) as string;
        return entityId is null ? null : await ResolveEntityAsync(entityId, ct);
    }

    public async Task<int> InvalidateDecisionsForEntityAsync(string entityId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update decisions set valid = false where entity_id = @e and valid");
        Add(cmd, "e", entityId);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>
    /// What keeps a string that was SET ASIDE (with a question, or as meaning different things in different records) out of the
    /// desk's lists and their counts: it waits for an answer, not for the next person at the desk, and the page of what is set aside
    /// is where it is found (a usability run, 2026-12-23: such cards came round again and stood in "waiting for a person"). Set
    /// aside is what that page reads: parked, and the latest note on the string says so. A string skipped with no reason stays in
    /// the lists, at their back. A card asked for by its id opens as ever.
    /// </summary>
    private const string NotSetAside =
        " and (s.skipped_at is null or d.method not in ('queued', 'minted') or coalesce((select x.text from notes x where x.dataset = s.dataset and x.target = 'string:' || s.id order by x.created_at desc, x.id desc limit 1), '') not like 'Set aside%')";

    public async Task<long> SetAsideCountAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select count(*) from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method = 'queued' where s.dataset = @dataset and s.skipped_at is not null and not (true" + NotSetAside + ")");
        Add(cmd, "dataset", dataset);
        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task<DecidedString?> NextForDeskAsync(string dataset, string method, string? context = null, long afterStringId = 0, CancellationToken ct = default)
    {
        // the order is (skipped?, skipped_at, id); "after" a string means later than it in that order: after an unskipped string, the
        // unskipped with a greater id and then every skipped one; after a skipped string, the skipped ones skipped later (or later by id)
        await using var cmd = _db.CreateCommand(
            $"with a as (select skipped_at from source_strings where id = @after) " +
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.entity_id is not null " +
            "where s.dataset = @dataset and d.method = @method" + NotSetAside + (context is null ? "" : " and s.context = @context") +
            " and (@after = 0" +
            "   or ((select skipped_at from a) is null and ((s.skipped_at is null and s.id > @after) or s.skipped_at is not null))" +
            "   or ((select skipped_at from a) is not null and s.skipped_at is not null and (s.skipped_at, s.id) > ((select skipped_at from a), @after)))" +
            " order by (s.skipped_at is not null), s.skipped_at, s.id limit 1");
        Add(cmd, "dataset", dataset); Add(cmd, "method", method); Add(cmd, "after", afterStringId); if (context is not null) Add(cmd, "context", context);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new DecidedString(ReadString(r), new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19)));
    }

    public async Task<long[]> WaitingByRecordsAsync(string dataset, int atLeast, CancellationToken ct = default, string method = DecisionMethod.Queued)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method = @method and d.entity_id is not null
                 join occurrences o on o.string_id = s.id
            where s.dataset = @dataset
              and not exists (select 1 from record_decisions rd where rd.dataset = o.dataset and rd.system = o.system and rd.record_id = o.record_id and rd.field = o.field and rd.normalised = s.normalised and rd.valid)
            group by s.id having count(distinct (o.system, o.record_id)) >= @least
            order by count(distinct (o.system, o.record_id)) desc, s.id
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "least", atLeast); Add(cmd, "method", method);
        var ids = new List<long>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) ids.Add(r.GetInt64(0));
        return [.. ids];
    }

    public async Task<DecidedString?> NextForDeskAmongAsync(string dataset, IReadOnlyCollection<long> stringIds, string? context = null, long afterStringId = 0, CancellationToken ct = default, bool inGivenOrder = false, string method = DecisionMethod.Queued)
    {
        if (stringIds.Count == 0) return null;
        // the order and "after" as NextForDeskAsync has them; only strings that still wait. A list that has an order of its own
        // (those in the most records first) is walked in it: a string's place among the ids stands where its id did
        var (place, afterPlace) = inGivenOrder ? ("array_position(@ids, s.id)", "coalesce(array_position(@ids, @after), 0)") : ("s.id", "@after");
        await using var cmd = _db.CreateCommand(
            $"with a as (select skipped_at from source_strings where id = @after) " +
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.entity_id is not null " +
            "where s.dataset = @dataset and d.method = @method and s.id = any(@ids)" + NotSetAside + (context is null ? "" : " and s.context = @context") +
            " and (@after = 0" +
            $"   or ((select skipped_at from a) is null and ((s.skipped_at is null and {place} > {afterPlace}) or s.skipped_at is not null))" +
            $"   or ((select skipped_at from a) is not null and s.skipped_at is not null and (s.skipped_at, {place}) > ((select skipped_at from a), {afterPlace})))" +
            $" order by (s.skipped_at is not null), s.skipped_at, {place} limit 1");
        Add(cmd, "dataset", dataset); Add(cmd, "ids", stringIds.ToArray()); Add(cmd, "after", afterStringId); Add(cmd, "method", method); if (context is not null) Add(cmd, "context", context);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        return new DecidedString(ReadString(r), new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19)));
    }

    public async Task<IReadOnlyList<ContextMethodCount>> QueueCountsAmongAsync(string dataset, IReadOnlyCollection<long> stringIds, CancellationToken ct = default, string method = DecisionMethod.Queued)
    {
        var list = new List<ContextMethodCount>();
        if (stringIds.Count == 0) return list;
        await using var cmd = _db.CreateCommand("select s.context, d.method, count(*) from source_strings s join decisions d on d.source_string_id = s.id and d.valid where s.dataset = @dataset and d.method = @method and s.id = any(@ids)" + NotSetAside + " group by s.context, d.method order by s.context");
        Add(cmd, "dataset", dataset); Add(cmd, "ids", stringIds.ToArray()); Add(cmd, "method", method);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new ContextMethodCount(r.GetString(0), r.GetString(1), r.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyList<Reconciliation.KnownNameString>> KnownNameStringsAsync(string dataset, CancellationToken ct = default)
    {
        // counted before it was built (2026-12-11, plan section 0, "HE CHOSE"): 1,232 pairs on pmc-2026. A name is any of an entity's
        // normalised labels; "exactly one" is of the class, so a person and a firm of one name do not hide each other
        // a death is compared by its EARLIEST bound: a life still open has only a guessed latest one ("1952-" is kept to 2102), which
        // would disagree with a death a source has since recorded
        await using var cmd = _db.CreateCommand(
            """
            with live as materialized (
                select en.id, en.class, en.status, extract(year from en.begin_earliest)::int as b, extract(year from en.end_earliest)::int as d, en.normalised_labels,
                       exists (select 1 from entity_equivalents q where q.entity_id = en.id) as aligned
                from entities en where en.dataset = @dataset and en.merged_into is null),
            nm as materialized (select id, class, status, aligned, unnest(normalised_labels) as k from live),
            one as materialized (select class, k, min(id) as aligned_id from nm where aligned group by class, k having count(distinct id) = 1),
            pairs as materialized (select p.id as placeholder_id, min(o.aligned_id) as aligned_id from nm p join one o on o.class = p.class and o.k = p.k
                                   where not p.aligned and p.status = 'provisional' group by p.id having count(distinct o.aligned_id) = 1),
            s as materialized (select pr.placeholder_id, pr.aligned_id, d.source_string_id as sid, d.evidence
                               from pairs pr join decisions d on d.entity_id = pr.placeholder_id and d.valid and d.method = 'queued'
                               join source_strings ss on ss.id = d.source_string_id and ss.dataset = @dataset)
            select s.sid, p.b, p.d, a.b, a.d,
                   (select count(*) from jsonb_array_elements(case when jsonb_typeof(s.evidence->'groups') = 'array' then s.evidence->'groups' else '[]'::jsonb end) g
                     where exists (select 1 from jsonb_array_elements(g->'members') m
                                   where coalesce((m->>'veto')::boolean, false) = false and coalesce((m->>'setAside')::boolean, false) = false and coalesce(m->>'stage', '') <> 'store')
                       and not exists (select 1 from jsonb_array_elements(g->'members') m join entity_equivalents q on q.uri = m->>'uri' and q.entity_id = s.aligned_id)) as rivals
            from s join live p on p.id = s.placeholder_id join live a on a.id = s.aligned_id
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset);
        var list = new List<Reconciliation.KnownNameString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            int? pb = r.IsDBNull(1) ? null : r.GetInt32(1), pd = r.IsDBNull(2) ? null : r.GetInt32(2), ab = r.IsDBNull(3) ? null : r.GetInt32(3), ad = r.IsDBNull(4) ? null : r.GetInt32(4);
            var rivals = r.GetInt64(5);
            var differ = (pb is not null && ab is not null && pb != ab) || (pd is not null && ad is not null && pd != ad);
            var agree = !differ && ((pb is not null && ab is not null) || (pd is not null && ad is not null));
            list.Add(new(r.GetInt64(0), differ ? Reconciliation.KnownNames.Differ : agree ? Reconciliation.KnownNames.Dates
                : rivals == 0 ? Reconciliation.KnownNames.Alone : rivals <= 2 ? Reconciliation.KnownNames.Few : Reconciliation.KnownNames.Many));
        }
        return list;
    }

    public async Task<IReadOnlyList<Reconciliation.WaitingWithWorks>> WaitingWithWorkAgentsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            with many as materialized (
                -- headings that stand for several people of one name: a source line in square brackets (TitleCitation.CatchAll)
                select ar.uri from authority_records ar
                where ar.uri in (select agent_uri from work_agents where dataset = @dataset) and jsonb_typeof(ar.data->'sources') = 'array'
                  and exists (select 1 from jsonb_array_elements_text(ar.data->'sources') src where src ~ '^\s*\[[A-Z][A-Za-z ]{2,30} (of|in) ')),
            w as materialized (
                select o.string_id, array_agg(distinct a.agent_uri || E'\t' || coalesce(a.agent_label, '') || E'\t' || coalesce(rc.title, '') || E'\t' || coalesce(a.work_title, '')) as agents,
                       array_remove(array_agg(distinct m.uri), null) as many
                from work_agents a join occurrences o on o.dataset = a.dataset and o.system = a.system and o.record_id = a.record_id
                join records rc on rc.dataset = a.dataset and rc.system = a.system and rc.record_id = a.record_id
                left join many m on m.uri = a.agent_uri
                where a.dataset = @dataset group by o.string_id)
            select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, d.evidence::text, w.agents, w.many
            from w join source_strings s on s.id = w.string_id and s.dataset = @dataset
            join decisions d on d.source_string_id = s.id and d.valid and d.method = 'queued'
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset);
        var list = new List<Reconciliation.WaitingWithWorks>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            // only the works that are the record's own book (LocWorks.IsOfRecord); a string none of whose works is, is in no list
            var agents = r.GetFieldValue<string[]>(10).Select(x => x.Split('\t', 4)).Where(x => x.Length == 4 && Authorities.LocWorks.IsOfRecord(x[2], x[3]))
                .Select(x => (x[0], x[1].Length > 0 ? x[1] : null)).Distinct().ToList();
            if (agents.Count > 0) list.Add(new(ReadString(r), Str(r, 9), [.. agents], r.GetFieldValue<string[]>(11).ToHashSet(StringComparer.Ordinal)));
        }
        return list;
    }

    // WHICH LIST A DECISION WAS MADE FROM (the owner's desk session, 2026-12-12: "how often is the one entity the right answer in each
    // part?" could not be counted by list, since a decided string leaves its list and nothing kept where it had been). Kept in the
    // decision's own evidence, under "extra": the list, and whether the entity chosen holds an identifier that a library's record of
    // one of the string's works names. A measure for judging a rule; nothing reads it to decide anything
    public async Task MarkDecidedFromAsync(long stringId, string reviewer, string list, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            update decisions d set evidence = jsonb_set(coalesce(d.evidence, '{}'::jsonb), '{extra}', coalesce(d.evidence->'extra', '{}'::jsonb) || jsonb_build_object('fromList', @list, 'onNamed',
                d.entity_id is not null and exists (select 1 from occurrences o join work_agents wa on wa.dataset = o.dataset and wa.system = o.system and wa.record_id = o.record_id
                                                    join entity_equivalents q on q.uri = wa.agent_uri and q.entity_id = d.entity_id where o.string_id = d.source_string_id)))
            where d.source_string_id = @id and d.valid and d.reviewer = @reviewer and d.decided_at > now() - interval '1 minute'
            """);
        Add(cmd, "id", stringId); Add(cmd, "reviewer", reviewer); Add(cmd, "list", list);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<(int Decided, int OnNamed)> DecidedFromAsync(string dataset, string list, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select count(*)::int, count(*) filter (where (d.evidence->'extra'->>'onNamed')::boolean)::int
            from decisions d join source_strings s on s.id = d.source_string_id
            where s.dataset = @dataset and d.valid and d.reviewer is not null and d.evidence->'extra'->>'fromList' = @list
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "list", list);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return (r.GetInt32(0), r.GetInt32(1));
    }

    public async Task<string?> CandidatesBehindAsync(long decisionId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            with recursive back as (
                select d.id, d.supersedes, d.evidence, 0 as depth from decisions d where d.id = @id
                union all
                select p.id, p.supersedes, p.evidence, b.depth + 1 from back b join decisions p on p.id = b.supersedes where b.depth < 12)
            select evidence::text from back where depth > 0 and jsonb_typeof(evidence->'groups') = 'array' and jsonb_array_length(evidence->'groups') > 0 order by depth limit 1
            """);
        Add(cmd, "id", decisionId);
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    public async Task SkipAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update source_strings set skipped_at = now() where id = @id");
        Add(cmd, "id", stringId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UnskipAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update source_strings set skipped_at = null where id = @id");
        Add(cmd, "id", stringId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<DateTimeOffset?> SkippedAtAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select skipped_at from source_strings where id = @id");
        Add(cmd, "id", stringId);
        var v = await cmd.ExecuteScalarAsync(ct);
        return v is DateTimeOffset t ? t : v is DateTime d ? new DateTimeOffset(d, TimeSpan.Zero) : null;
    }

    public async Task<IReadOnlyList<DecidedString>> DecidedStringsAsync(string dataset, string? method = null, string? context = null, long afterStringId = 0, int limit = 500, bool sample = false, CancellationToken ct = default, bool withoutEntity = false)
    {
        await using var cmd = _db.CreateCommand(
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from source_strings s join decisions d on d.source_string_id = s.id and d.valid" + (withoutEntity ? "" : " and d.entity_id is not null") + " where s.dataset = @dataset and s.id > @after"
            + (method is null ? "" : " and d.method = @method") + (context is null ? "" : " and s.context = @context")
            + (sample ? " order by random()" : " order by s.id") + " limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "after", afterStringId); if (method is not null) Add(cmd, "method", method); if (context is not null) Add(cmd, "context", context); Add(cmd, "limit", limit);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var s = ReadString(r);
            var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
            list.Add(new DecidedString(s, d));
        }
        return list;
    }

    public async Task<IReadOnlyList<(string System, string RecordId, string? Title)>> RecordsNotAskedOfWorksAsync(long stringId, string source, int limit = 3, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select o.system, o.record_id, r.title from occurrences o join records r using (dataset, system, record_id) where o.string_id = @id " +
            "and not exists (select 1 from work_lookups w where w.dataset = o.dataset and w.system = o.system and w.record_id = o.record_id and w.source = @source) " +
            "group by o.system, o.record_id, r.title order by o.record_id limit @limit");
        Add(cmd, "id", stringId); Add(cmd, "source", source); Add(cmd, "limit", limit);
        var list = new List<(string, string, string?)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1), Str(r, 2)));
        return list;
    }

    public async Task PutWorkLookupAsync(string dataset, string system, string recordId, string source, string titleAsked, int worksFound, IReadOnlyList<(string WorkUri, string? WorkTitle, string AgentUri, string? AgentLabel)> agents, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using (var cmd = new NpgsqlCommand(
            "delete from work_agents where dataset = @d and system = @s and record_id = @r and source = @src; " +
            "insert into work_lookups (dataset, system, record_id, source, title_asked, works_found) values (@d, @s, @r, @src, @title, @works) " +
            "on conflict (dataset, system, record_id, source) do update set title_asked = excluded.title_asked, works_found = excluded.works_found, asked_at = now()", conn, tx))
        {
            cmd.Parameters.AddWithValue("d", dataset); cmd.Parameters.AddWithValue("s", system); cmd.Parameters.AddWithValue("r", recordId); cmd.Parameters.AddWithValue("src", source);
            cmd.Parameters.AddWithValue("title", titleAsked); cmd.Parameters.AddWithValue("works", worksFound);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        foreach (var a in agents)
        {
            await using var cmd = new NpgsqlCommand(
                "insert into work_agents (dataset, system, record_id, source, work_uri, work_title, agent_uri, agent_label) values (@d, @s, @r, @src, @w, @wt, @a, @al) on conflict do nothing", conn, tx);
            cmd.Parameters.AddWithValue("d", dataset); cmd.Parameters.AddWithValue("s", system); cmd.Parameters.AddWithValue("r", recordId); cmd.Parameters.AddWithValue("src", source);
            cmd.Parameters.AddWithValue("w", a.WorkUri); cmd.Parameters.AddWithValue("wt", (object?)a.WorkTitle ?? DBNull.Value);
            cmd.Parameters.AddWithValue("a", a.AgentUri); cmd.Parameters.AddWithValue("al", (object?)a.AgentLabel ?? DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<(IReadOnlyList<WorkAgent> Agents, int Asked, int Records)> WorkAgentsForStringAsync(long stringId, CancellationToken ct = default)
    {
        var list = new List<WorkAgent>();
        await using (var cmd = _db.CreateCommand(
            "select distinct o.system, o.record_id, r.title, w.source, w.work_uri, w.work_title, w.agent_uri, w.agent_label from occurrences o join records r using (dataset, system, record_id) " +
            "join work_agents w on w.dataset = o.dataset and w.system = o.system and w.record_id = o.record_id where o.string_id = @id order by o.record_id, w.work_uri, w.agent_uri"))
        {
            Add(cmd, "id", stringId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            // a work kept by the lookup that is not the record's own book is not shown (LocWorks.IsOfRecord)
            while (await r.ReadAsync(ct))
                if (Authorities.LocWorks.IsOfRecord(Str(r, 2), Str(r, 5))) list.Add(new WorkAgent(r.GetString(0), r.GetString(1), Str(r, 2), r.GetString(3), r.GetString(4), Str(r, 5), r.GetString(6), Str(r, 7)));
        }
        await using var count = _db.CreateCommand(
            "select count(distinct (o.system, o.record_id))::int, count(distinct (o.system, o.record_id)) filter (where exists (select 1 from work_lookups w where w.dataset = o.dataset and w.system = o.system and w.record_id = o.record_id))::int " +
            "from occurrences o where o.string_id = @id");
        Add(count, "id", stringId);
        await using var c = await count.ExecuteReaderAsync(ct);
        await c.ReadAsync(ct);
        return (list, c.GetInt32(1), c.GetInt32(0));
    }

    private const string ByHand = "d.valid and d.method in ('human', 'not-a-name', 'by-record') and d.reviewer is not null";

    public async Task<IReadOnlyList<HandReviewer>> HandReviewersAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select d.reviewer, count(*)::int, min(d.decided_at), max(d.decided_at) from decisions d join source_strings s on s.id = d.source_string_id " +
            $"where s.dataset = @dataset and {ByHand} group by d.reviewer order by min(d.decided_at)");
        Add(cmd, "dataset", dataset);
        var list = new List<HandReviewer>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new HandReviewer(r.GetString(0), r.GetInt32(1), r.GetFieldValue<DateTimeOffset>(2), r.GetFieldValue<DateTimeOffset>(3)));
        return list;
    }

    public async Task<IReadOnlyList<DecidedString>> HandDecisionsAsync(string dataset, string? reviewer = null, int limit = 100, int offset = 0, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            $"from source_strings s join decisions d on d.source_string_id = s.id where s.dataset = @dataset and {ByHand}" + (reviewer is null ? "" : " and d.reviewer = @reviewer") +
            " order by d.decided_at, d.id limit @limit offset @offset");
        Add(cmd, "dataset", dataset); if (reviewer is not null) Add(cmd, "reviewer", reviewer); Add(cmd, "limit", limit); Add(cmd, "offset", offset);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var s = ReadString(r);
            var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
            list.Add(new DecidedString(s, d));
        }
        return list;
    }

    public async Task<IReadOnlyList<DecidedString>> QueuedByKeysAsync(string dataset, IReadOnlyList<string> keys, int limit = 20, CancellationToken ct = default)
    {
        if (keys.Count == 0) return [];
        await using var cmd = _db.CreateCommand(
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.entity_id is not null " +
            "where s.dataset = @dataset and d.method = 'queued' and s.normalised = any(@keys) order by s.id limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "keys", keys.ToArray()); Add(cmd, "limit", limit);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var s = ReadString(r);
            var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
            list.Add(new DecidedString(s, d));
        }
        return list;
    }

    public async Task LinkPartAsync(long parentId, int position, long partId, string? role = null, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("insert into source_string_parts (parent_id, position, part_id, role) values (@parent, @position, @part, @role) on conflict (parent_id, position) do update set part_id = excluded.part_id, role = excluded.role");
        Add(cmd, "parent", parentId); Add(cmd, "position", position); Add(cmd, "part", partId); Add(cmd, "role", role);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ClearPartsAsync(long parentId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from source_string_parts where parent_id = @id");
        Add(cmd, "id", parentId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // a head or sub row whose heading has a standing decision that is not composite: the heading is read whole now, and the row is of an older split
    private const string StaleParent =
        "(p.role in ('head', 'sub') and exists (select 1 from decisions d where d.source_string_id = p.parent_id and d.valid and d.method <> 'composite'))";

    public async Task<int> ClearStalePartsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "delete from source_string_parts p using source_strings h where h.id = p.parent_id and h.dataset = @dataset and " + StaleParent);
        Add(cmd, "dataset", dataset);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<SourceString>> OrphanPartStringsAsync(string dataset, IReadOnlyCollection<string> partContexts, CancellationToken ct = default)
    {
        if (partContexts.Count == 0) return [];
        await using var cmd = _db.CreateCommand(
            $"select {StringColumns} from source_strings s where s.dataset = @dataset and s.context = any(@contexts) " +
            "and not exists (select 1 from source_string_parts p where p.part_id = s.id and not " + StaleParent + ") order by s.context, s.raw");
        Add(cmd, "dataset", dataset); Add(cmd, "contexts", partContexts.ToArray());
        var list = new List<SourceString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadString(r));
        return list;
    }

    public async Task<IReadOnlyList<HyphenatedName>> HyphenatedNamesAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select written, reviewer, added_at from hyphenated_names where dataset = @dataset order by normalised");
        Add(cmd, "dataset", dataset);
        var list = new List<HyphenatedName>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new HyphenatedName(dataset, r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1), r.GetFieldValue<DateTimeOffset>(2)));
        return list;
    }

    public async Task PutHyphenatedNameAsync(string dataset, string written, string? reviewer, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("insert into hyphenated_names (dataset, normalised, written, reviewer) values (@dataset, @normalised, @written, @reviewer) on conflict do nothing");
        Add(cmd, "dataset", dataset); Add(cmd, "normalised", HyphenatedName.Key(written)); Add(cmd, "written", written.Trim()); Add(cmd, "reviewer", (object?)reviewer ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> RemoveHyphenatedNameAsync(string dataset, string written, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from hyphenated_names where dataset = @dataset and normalised = @normalised");
        Add(cmd, "dataset", dataset); Add(cmd, "normalised", HyphenatedName.Key(written));
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<IReadOnlyList<SourceString>> StringsCarryingNameAsync(string dataset, IReadOnlyCollection<string> contexts, string written, string separator, CancellationToken ct = default)
    {
        // each hyphen of the name may stand in the text as the separator or as itself; the name is met at a word's edge
        var pattern = @"(^|[^\w])" + string.Join("(" + Regex.Escape(separator) + "|-)", written.Trim().Split('-').Select(Regex.Escape)) + @"($|[^\w])";
        await using var cmd = _db.CreateCommand($"select {StringColumns} from source_strings s where s.dataset = @dataset and s.context = any(@contexts) and s.raw ~* @pattern order by s.id");
        Add(cmd, "dataset", dataset); Add(cmd, "contexts", contexts.ToArray()); Add(cmd, "pattern", pattern);
        var list = new List<SourceString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadString(r));
        return list;
    }

    public async Task<int> DeleteStringsAsync(IReadOnlyCollection<long> stringIds, CancellationToken ct = default)
    {
        if (stringIds.Count == 0) return 0;
        await using var cmd = _db.CreateCommand("delete from source_strings where id = any(@ids)");
        cmd.CommandTimeout = 0; // the cascades over decisions, parts and examples; no client timeout, the transaction keeps it whole
        Add(cmd, "ids", stringIds.ToArray());
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public Task<IReadOnlyList<SourceString>> PartsAsync(long parentId, CancellationToken ct = default) =>
        StringsAsync($"select {StringColumns} from source_string_parts p join source_strings s on s.id = p.part_id where p.parent_id = @id order by p.position", parentId, ct);

    public Task<IReadOnlyList<SourceString>> ParentsAsync(long partId, CancellationToken ct = default) =>
        StringsAsync($"select {StringColumns} from source_string_parts p join source_strings s on s.id = p.parent_id where p.part_id = @id order by s.id", partId, ct);

    private async Task<IReadOnlyList<SourceString>> StringsAsync(string sql, long id, CancellationToken ct)
    {
        await using var cmd = _db.CreateCommand(sql);
        Add(cmd, "id", id);
        var list = new List<SourceString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadString(r));
        return list;
    }

    public async Task<IReadOnlyList<DecidedString>> DecisionsForRunAsync(string runId, string? method = null, int limit = 50, string? context = null, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from decisions d join source_strings s on s.id = d.source_string_id where d.run_id = @run and d.valid" + (method is null ? "" : " and d.method = @method") + (context is null ? "" : " and s.context = @context") + " order by d.id limit @limit");
        Add(cmd, "run", runId); if (method is not null) Add(cmd, "method", method); if (context is not null) Add(cmd, "context", context); Add(cmd, "limit", limit);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var s = ReadString(r);
            var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
            list.Add(new DecidedString(s, d));
        }
        return list;
    }

    public async Task<UndoResult> UndoRunAsync(string runId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        // a corpus-wide run has tens of thousands of decisions: no client timeout on any step; the transaction keeps it all-or-nothing
        int decisions, entities;
        await using (var cmd = new NpgsqlCommand("update decisions set valid = false where run_id = @run and valid", conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("run", runId);
            decisions = await cmd.ExecuteNonQueryAsync(ct);
        }
        // the equivalents the run added to any entity go; an entity the run left aligned with nothing behind it is provisional again
        await using (var cmd = new NpgsqlCommand(
            """
            create temp table undo_touched on commit drop as select distinct entity_id from entity_equivalents where run_id = @run;
            -- an entity a person decided a record onto keeps what the run gave it: the person's decision stands on it (2026-11-27:
            -- one record of "Pitman" decided at the desk onto a body the run had voted, and the undo failed on the reference)
            delete from entity_equivalents q where q.run_id = @run and not exists (select 1 from record_decisions rd where rd.entity_id = q.entity_id and rd.valid);
            update entities e set status = 'provisional', updated_at = now()
              where e.id in (select entity_id from undo_touched) and e.status = 'aligned'
                and not exists (select 1 from entity_equivalents q where q.entity_id = e.id)
            """, conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("run", runId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        // entities the run minted (provisional or voted) that nothing points at any more; the run's own invalidated decisions let go of them first
        await using (var cmd = new NpgsqlCommand(
            """
            create temp table undo_entities on commit drop as
              select e.id from entities e where e.run_id = @run and e.merged_into is null
                and not exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
                and not exists (select 1 from entities m where m.merged_into = e.id)
                and not exists (select 1 from entity_equivalents q where q.entity_id = e.id)
                and not exists (select 1 from record_decisions rd where rd.entity_id = e.id);
            update decisions set entity_id = null where not valid and entity_id in (select id from undo_entities)
            """, conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("run", runId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await using (var cmd = new NpgsqlCommand("delete from entities where id in (select id from undo_entities)", conn, tx) { CommandTimeout = 0 })
            entities = await cmd.ExecuteNonQueryAsync(ct);
        await using (var cmd = new NpgsqlCommand("update runs set report = coalesce(report, '') || ' [undone]' where id = @run", conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("run", runId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return new UndoResult(decisions, entities);
    }

    public async Task<IReadOnlyList<ContextMethodCount>> RunBreakdownAsync(string runId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select s.context, d.method, count(*) from decisions d join source_strings s on s.id = d.source_string_id where d.run_id = @run and d.valid group by s.context, d.method order by s.context, d.method");
        Add(cmd, "run", runId);
        var list = new List<ContextMethodCount>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new ContextMethodCount(r.GetString(0), r.GetString(1), r.GetInt64(2)));
        return list;
    }

    private static Decision ReadDecision(NpgsqlDataReader r) =>
        new(r.GetInt64(0), r.GetInt64(1), Str(r, 2), r.GetString(3), Str(r, 4), Str(r, 5), r.GetFieldValue<DateTimeOffset>(6), Str(r, 7), Str(r, 8), r.GetBoolean(9), r.IsDBNull(10) ? null : r.GetInt64(10));

    // ---- overrides -------------------------------------------------------------------------------------------------

    public async Task PutOverrideAsync(Override item, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            insert into overrides (dataset, context, normalised, target, source, note) values (@dataset, @context, @normalised, @target, @source, @note)
            on conflict (dataset, context, normalised) do update set target = excluded.target, source = excluded.source, note = excluded.note
            """);
        Add(cmd, "dataset", item.Dataset); Add(cmd, "context", item.Context ?? ""); Add(cmd, "normalised", item.Normalised); Add(cmd, "target", item.Target); Add(cmd, "source", item.Source); Add(cmd, "note", item.Note);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<Override>> OverridesAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select dataset, context, normalised, target, source, note from overrides where dataset = @dataset order by normalised");
        Add(cmd, "dataset", dataset);
        var list = new List<Override>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) { var c = r.GetString(1); list.Add(new Override(r.GetString(0), c.Length == 0 ? null : c, r.GetString(2), r.GetString(3), r.GetString(4), Str(r, 5))); }
        return list;
    }

    public async Task<bool> RemoveOverrideAsync(string dataset, string? context, string normalised, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from overrides where dataset = @dataset and context = @context and normalised = @normalised");
        Add(cmd, "dataset", dataset); Add(cmd, "context", context ?? ""); Add(cmd, "normalised", normalised);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<Override?> OverrideForAsync(string dataset, string context, string normalised, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select dataset, context, normalised, target, source, note from overrides where dataset = @dataset and normalised = @normalised and context in (@context, '') order by context desc limit 1");
        Add(cmd, "dataset", dataset); Add(cmd, "normalised", normalised); Add(cmd, "context", context);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var storedContext = r.GetString(1);
        return new Override(r.GetString(0), storedContext.Length == 0 ? null : storedContext, r.GetString(2), r.GetString(3), r.GetString(4), Str(r, 5));
    }

    // ---- authority records -----------------------------------------------------------------------------------------

    private const string AuthorityColumns = "a.uri, a.source, a.label, a.labels, a.type, a.begin_earliest, a.begin_latest, a.end_earliest, a.end_latest, a.lifespan_text, a.same_as, a.data::text, a.fetched_at, a.source_version";

    public async Task<AuthorityRecord?> GetAuthorityAsync(string uri, CancellationToken ct = default)
    {
        var list = await QueryAuthoritiesAsync($"select {AuthorityColumns} from authority_records a where a.uri = @uri", cmd => Add(cmd, "uri", uri), ct);
        return list.SingleOrDefault();
    }

    public async Task PutPulledAsync(string uri, string source, string? label, string pulledJson, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            insert into authority_records (uri, source, label, labels, normalised_labels, data)
            values (@uri, @source, @label, @labels, @normalised, jsonb_build_object('pulled', @pulled::jsonb))
            on conflict (uri) do update set data = coalesce(authority_records.data, '{}'::jsonb) || jsonb_build_object('pulled', @pulled::jsonb)
            """);
        var labels = label is null ? Array.Empty<string>() : [label];
        Add(cmd, "uri", uri); Add(cmd, "source", source); Add(cmd, "label", label); Add(cmd, "labels", labels); Add(cmd, "normalised", NormalisedLabels(label, labels));
        cmd.Parameters.Add(new NpgsqlParameter("pulled", NpgsqlTypes.NpgsqlDbType.Text) { Value = pulledJson });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task PutAuthorityAsync(AuthorityRecord record, CancellationToken ct = default)
    {
        var labels = record.Labels.Where(l => !string.IsNullOrWhiteSpace(l)).Distinct(StringComparer.Ordinal).ToArray();
        await using var cmd = _db.CreateCommand(
            """
            insert into authority_records (uri, source, label, labels, normalised_labels, type, begin_earliest, begin_latest, end_earliest, end_latest, lifespan_text, same_as, data, fetched_at, source_version)
            values (@uri, @source, @label, @labels, @normalised, @type, @b1, @b2, @e1, @e2, @ltext, @sameas, @data, @fetched, @version)
            on conflict (uri) do update set source = excluded.source, label = excluded.label, labels = excluded.labels, normalised_labels = excluded.normalised_labels, type = excluded.type,
                begin_earliest = excluded.begin_earliest, begin_latest = excluded.begin_latest, end_earliest = excluded.end_earliest, end_latest = excluded.end_latest, lifespan_text = excluded.lifespan_text,
                same_as = excluded.same_as, data = excluded.data, fetched_at = excluded.fetched_at, source_version = excluded.source_version
            """);
        Add(cmd, "uri", record.Uri); Add(cmd, "source", record.Source); Add(cmd, "label", record.Label); Add(cmd, "labels", labels); Add(cmd, "normalised", NormalisedLabels(record.Label, labels));
        Add(cmd, "type", record.Type); AddLifespan(cmd, record.Lifespan); Add(cmd, "sameas", record.SameAs.ToArray()); AddJson(cmd, "data", record.DataJson);
        Add(cmd, "fetched", record.FetchedAt.ToUniversalTime()); Add(cmd, "version", record.SourceVersion);
        await cmd.ExecuteNonQueryAsync(ct);
        await using (var conn = await _db.OpenConnectionAsync(ct)) await EnsureSourceIndexesAsync(conn, [record.Source], ct);
    }

    public Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByLabelAsync(string normalisedLabel, string? source = null, CancellationToken ct = default) =>
        QueryAuthoritiesAsync($"select {AuthorityColumns} from authority_records a where a.normalised_labels @> @key" + (source is null ? "" : " and a.source = @source") + " order by a.uri",
            cmd => { Add(cmd, "key", new[] { normalisedLabel }); if (source is not null) Add(cmd, "source", source); }, ct);

    public async Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByLabelsAsync(IReadOnlyCollection<string> keys, string? source = null, string? type = null, int limit = 50, CancellationToken ct = default)
    {
        if (keys.Count == 0) return [];
        // Each source has its own partial label index, matched only when the source appears as a literal in the
        // predicate; a lookup across sources is a union of one branch per loaded source. Each branch finds its rows in
        // a materialised CTE before any limit applies: with a limit in reach the planner may pick a sequential scan,
        // expecting to meet 201 matches early, and for a rare name that reads the whole table (22 seconds over ten
        // million rows). Materialising makes it use the label index; the cost is bounded by the rows sharing a key.
        // a source with no records has no index either, and asking for it would scan the whole table: answer at once
        var loaded = await SourcesAsync(ct);
        var sources = source is null ? loaded : loaded.Contains(source, StringComparer.Ordinal) ? [source] : [];
        if (sources.Count == 0) { if (source is not null) Literal(source); return []; }
        string Branch(string src) => $"(with h as materialized (select * from authority_records x where x.normalised_labels && @keys and x.source = {Literal(src)}" + (type is null ? "" : " and x.type = @type") + ") select * from h limit @limit)";
        var sql = $"select {AuthorityColumns} from ({string.Join(" union all ", sources.Select(Branch))}) a order by a.uri limit @limit";
        var started = Stopwatch.GetTimestamp();
        var found = await QueryAuthoritiesAsync(sql, cmd => { Add(cmd, "keys", keys.ToArray()); if (type is not null) Add(cmd, "type", type); Add(cmd, "limit", limit); }, ct);
        var elapsed = Stopwatch.GetElapsedTime(started);
        if (elapsed > SlowLookup && SlowLookupReported is { } report)
            report($"slow label lookup {elapsed.TotalSeconds:0.0}s: source {source ?? "any"}, type {type ?? "any"}, {found.Count} found, keys [{string.Join(" | ", keys)}]");
        return found;
    }

    /// <summary>A label lookup slower than this is reported through <see cref="SlowLookupReported"/>, with its keys, so the cause can be seen rather than guessed.</summary>
    public TimeSpan SlowLookup { get; set; } = TimeSpan.FromSeconds(2);
    public Action<string>? SlowLookupReported { get; set; }

    private static readonly Regex SourceName = new("^[a-z0-9_]+$", RegexOptions.Compiled);

    /// <summary>A source name as a SQL literal; source names are short lower-case tokens (ulan, loc, aat, tgn), checked here before they reach SQL or an index name.</summary>
    private static string Literal(string source) => SourceName.IsMatch(source) ? "'" + source + "'" : throw new ArgumentException($"Not a source name: {source}", nameof(source));

    private IReadOnlyList<string>? _sources;
    private DateTimeOffset _sourcesRead;

    /// <summary>The sources with records in the store, from authority_sources; cached a few minutes per store instance.</summary>
    public async Task<IReadOnlyList<string>> SourcesAsync(CancellationToken ct = default)
    {
        if (_sources is not null && DateTimeOffset.UtcNow - _sourcesRead < TimeSpan.FromMinutes(5)) return _sources;
        var list = new List<string>();
        await using (var cmd = _db.CreateCommand("select source from authority_sources where records > 0 order by source"))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct)) list.Add(r.GetString(0));
        _sources = list; _sourcesRead = DateTimeOffset.UtcNow;
        return list;
    }

    /// <summary>The sources loaded, with record counts and when they were last loaded.</summary>
    public async Task<IReadOnlyList<AuthoritySource>> AuthoritySourcesAsync(CancellationToken ct = default)
    {
        var list = new List<AuthoritySource>();
        await using var cmd = _db.CreateCommand("select source, records, loaded_at from authority_sources order by source");
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new AuthoritySource(r.GetString(0), r.GetInt64(1), r.GetFieldValue<DateTimeOffset>(2)));
        return list;
    }

    public async Task<(TimeSpan Took, string Size)> EnsureWordIndexAsync(string source, CancellationToken ct = default)
    {
        var name = $"authority_records_words_{source}";
        var started = Stopwatch.GetTimestamp();
        await using var conn = await _db.OpenConnectionAsync(ct);
        // array_to_string is not immutable (a type's output may depend on settings), and an index wants an immutable expression: the
        // usual wrapper, sound here since the array is of text
        await using (var fn = new NpgsqlCommand("create or replace function labels_text(text[]) returns text language sql immutable parallel safe as $$ select array_to_string($1, ' ; ') $$", conn))
            await fn.ExecuteNonQueryAsync(ct);
        // CONCURRENTLY: a plain build holds off every write to the table while it runs, and the desk writes there when a card fetches
        // what its candidates' headings were made from (the first build of LoC's, ten minutes, 2026-12-01: the owner's card waited on it)
        await using (var cmd = new NpgsqlCommand($"create index concurrently if not exists {name} on authority_records using gin (to_tsvector('simple', labels_text(labels))) where source = {Literal(source)}", conn) { CommandTimeout = 0 })
            await cmd.ExecuteNonQueryAsync(ct);
        await using var size = new NpgsqlCommand($"select pg_size_pretty(pg_relation_size('{name}'))", conn);
        return (Stopwatch.GetElapsedTime(started), (string)(await size.ExecuteScalarAsync(ct))!);
    }

    public async Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesByWordsAsync(IReadOnlyCollection<string> words, string source, string? type = null, int limit = 50, bool lastIsPrefix = false, CancellationToken ct = default)
    {
        // letters and digits only: a word is a term of the query, never a part of its syntax
        var terms = words.Select(w => new string(w.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant()).Where(w => w.Length > 0).ToList();
        if (terms.Count == 0) return [];
        await using (var has = _db.CreateCommand("select 1 from pg_indexes where indexname = @name"))
        {
            Add(has, "name", $"authority_records_words_{source}");
            if (await has.ExecuteScalarAsync(ct) is null) return [];
        }
        var query = string.Join(" & ", terms.Select((t, i) => lastIsPrefix && i == terms.Count - 1 ? t + ":*" : t));
        var sql = $"with h as materialized (select * from authority_records x where to_tsvector('simple', labels_text(x.labels)) @@ to_tsquery('simple', @query) and x.source = {Literal(source)}"
            + (type is null ? "" : " and x.type = @type") + $" limit 2000) select {AuthorityColumns} from h a order by length(a.label), a.label limit @limit";
        return await QueryAuthoritiesAsync(sql, cmd => { Add(cmd, "query", query); if (type is not null) Add(cmd, "type", type); Add(cmd, "limit", limit); }, ct);
    }

    public async Task<IReadOnlyList<AuthorityRecord>> FindPeopleBySurnameAndInitialAsync(string surname, char initial, string source, int limit = 50, CancellationToken ct = default)
    {
        var terms = surname.Split([' ', '-', '\'', '\u2019'], StringSplitOptions.RemoveEmptyEntries).Select(w => new string(w.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant()).Where(w => w.Length > 0).ToList();
        if (terms.Count == 0 || !char.IsLetter(initial)) return [];
        await using (var has = _db.CreateCommand("select 1 from pg_indexes where indexname = @name"))
        {
            Add(has, "name", $"authority_records_words_{source}");
            if (await has.ExecuteScalarAsync(ct) is null) return [];
        }
        // the surname by the index of words, the initial as a filter on what it finds: a one-letter beginning asked of the index
        // itself ("jones & h:*") reads every word that begins with the letter, 0.7 to 4 s on the Library of Congress's ten million
        // however rare the surname; this way a rare surname is a millisecond and "Smith, J." under a second (timed 2026-12-23)
        static string Like(string s) => s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        var sql = $"with h as materialized (select * from authority_records x where to_tsvector('simple', labels_text(x.labels)) @@ to_tsquery('simple', @query) and x.source = {Literal(source)} and x.type = 'Person'"
            + " and exists (select 1 from unnest(x.labels) l where l ilike @inverted or l ilike @spoken) limit 2000)"
            + $" select {AuthorityColumns} from h a order by (a.label ilike @inverted or a.label ilike @spoken) desc, (a.label ~ '[0-9]{{4}}') desc, length(a.label), a.label limit @limit";
        return await QueryAuthoritiesAsync(sql, cmd =>
        {
            Add(cmd, "query", string.Join(" & ", terms));
            Add(cmd, "inverted", $"{Like(surname.Trim())}, {initial}%");
            Add(cmd, "spoken", $"{initial}% {Like(surname.Trim())}");
            Add(cmd, "limit", limit);
        }, ct);
    }

    /// <summary>Makes sure each source has its partial label index and an authority_sources row with a fresh count.</summary>
    private async Task EnsureSourceIndexesAsync(NpgsqlConnection conn, IEnumerable<string> sources, CancellationToken ct)
    {
        foreach (var src in sources.Distinct(StringComparer.Ordinal))
        {
            await using var cmd = new NpgsqlCommand(
                $"create index if not exists authority_records_labels_{src} on authority_records using gin (normalised_labels) where source = {Literal(src)}; "
                + $"insert into authority_sources (source, records, loaded_at) select {Literal(src)}, count(*), now() from authority_records where source = {Literal(src)} "
                + "on conflict (source) do update set records = excluded.records, loaded_at = excluded.loaded_at", conn) { CommandTimeout = 0 };
            await cmd.ExecuteNonQueryAsync(ct);
        }
        _sources = null;
    }

    public Task<IReadOnlyList<AuthorityRecord>> FindAuthoritiesBySameAsAsync(string uri, CancellationToken ct = default) =>
        // asked without parallel workers: the planner expects one row in two hundred of twenty-one million to hold the address
        // (its fixed guess for "an array contains"), so it starts two workers to read what the index gives in a fifteenth of a
        // millisecond, and their starting was 60 to 85 ms of every call. A place of a common name asks this 150 times: 13 of the 14
        // seconds its card took (measured 2026-12-23 on "Newport"). The same rows in the same order; no LIMIT, which has the planner
        // walk the whole table in the order of its key
        QueryAuthoritiesAsync($"set max_parallel_workers_per_gather = 0; select {AuthorityColumns} from authority_records a where a.same_as @> @uri order by a.uri; reset max_parallel_workers_per_gather", cmd => Add(cmd, "uri", new[] { uri }), ct);

    /// <summary>Merges a JSON object into each named authority record's data (the Wikidata loader's sitelink counts, written after the records): keys given replace, others stay. Returns how many patches were given.</summary>
    public async Task<int> MergeAuthorityDataAsync(IAsyncEnumerable<(string Uri, string DataJson)> patches, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using (var create = new NpgsqlCommand("drop table if exists authority_data_in; create temp table authority_data_in (uri text primary key, data jsonb)", conn))
            await create.ExecuteNonQueryAsync(ct);
        var count = 0;
        await using (var writer = await conn.BeginBinaryImportAsync("copy authority_data_in (uri, data) from stdin (format binary)", ct))
        {
            await foreach (var (uri, json) in patches.WithCancellation(ct))
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(uri, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(json, NpgsqlDbType.Jsonb, ct);
                count++;
            }
            await writer.CompleteAsync(ct);
        }
        await using (var update = new NpgsqlCommand("update authority_records a set data = coalesce(a.data, '{}'::jsonb) || i.data from authority_data_in i where i.uri = a.uri", conn) { CommandTimeout = 0 })
            await update.ExecuteNonQueryAsync(ct);
        return count;
    }

    public async Task<int> SetAuthorityTypesByClassAsync(string source, IReadOnlyDictionary<string, string> typeByClass, CancellationToken ct = default)
    {
        if (typeByClass.Count == 0) return 0;
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using (var create = new NpgsqlCommand("drop table if exists class_type_in; create temp table class_type_in (class text primary key, type text not null)", conn))
            await create.ExecuteNonQueryAsync(ct);
        await using (var writer = await conn.BeginBinaryImportAsync("copy class_type_in (class, type) from stdin (format binary)", ct))
        {
            foreach (var (cls, type) in typeByClass)
            {
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(cls, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(type, NpgsqlDbType.Text, ct);
            }
            await writer.CompleteAsync(ct);
        }
        // the first instance-of value, in the record's order, that the map resolves
        await using var update = new NpgsqlCommand(
            """
            update authority_records a
               set type = (select m.type from jsonb_array_elements_text(a.data->'instanceOf') with ordinality e(class, ord)
                           join class_type_in m on m.class = e.class order by e.ord limit 1)
             where a.source = @source and a.type is null
               and exists (select 1 from jsonb_array_elements_text(a.data->'instanceOf') e(class) join class_type_in m on m.class = e.class)
            """, conn) { CommandTimeout = 0 };
        update.Parameters.AddWithValue("source", source);
        return await update.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> PutAuthoritiesAsync(IAsyncEnumerable<AuthorityRecord> records, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        // the merge of millions of rows and its index maintenance want memory; a local setting for this session only
        await using (var tune = new NpgsqlCommand("set work_mem = '512MB'; set maintenance_work_mem = '1GB'", conn)) await tune.ExecuteNonQueryAsync(ct);
        await using (var create = new NpgsqlCommand("drop table if exists authority_records_in; create temp table authority_records_in (like authority_records including defaults)", conn))
            await create.ExecuteNonQueryAsync(ct);
        var count = 0;
        var sources = new HashSet<string>(StringComparer.Ordinal);
        await using (var writer = await conn.BeginBinaryImportAsync("copy authority_records_in (uri, source, label, labels, normalised_labels, type, begin_earliest, begin_latest, end_earliest, end_latest, lifespan_text, same_as, data, fetched_at, source_version) from stdin (format binary)", ct))
        {
            await foreach (var record in records.WithCancellation(ct))
            {
                var labels = record.Labels.Where(l => !string.IsNullOrWhiteSpace(l)).Distinct(StringComparer.Ordinal).ToArray();
                sources.Add(record.Source);
                await writer.StartRowAsync(ct);
                await writer.WriteAsync(record.Uri, NpgsqlDbType.Text, ct);
                await writer.WriteAsync(record.Source, NpgsqlDbType.Text, ct);
                await WriteText(writer, record.Label, ct);
                await writer.WriteAsync(labels, NpgsqlDbType.Array | NpgsqlDbType.Text, ct);
                await writer.WriteAsync(NormalisedLabels(record.Label, labels), NpgsqlDbType.Array | NpgsqlDbType.Text, ct);
                await WriteText(writer, record.Type, ct);
                await WriteTime(writer, record.Lifespan?.BeginEarliest, ct); await WriteTime(writer, record.Lifespan?.BeginLatest, ct);
                await WriteTime(writer, record.Lifespan?.EndEarliest, ct); await WriteTime(writer, record.Lifespan?.EndLatest, ct);
                await WriteText(writer, record.Lifespan?.Text, ct);
                await writer.WriteAsync(record.SameAs.ToArray(), NpgsqlDbType.Array | NpgsqlDbType.Text, ct);
                if (record.DataJson is null) await writer.WriteNullAsync(ct); else await writer.WriteAsync(record.DataJson, NpgsqlDbType.Jsonb, ct);
                await writer.WriteAsync(record.FetchedAt.ToUniversalTime(), NpgsqlDbType.TimestampTz, ct);
                await WriteText(writer, record.SourceVersion, ct);
                count++;
            }
            await writer.CompleteAsync(ct);
        }
        // A large batch rebuilds the two GIN indexes after the insert instead of maintaining them row by row, which
        // is several times cheaper (the per-row path is bound by writing the transaction log). All in one implicit
        // transaction, so a failure rolls the drops back; the table is locked against readers while it runs.
        var rebuild = count >= RebuildIndexesAbove;
        foreach (var src in sources) Literal(src); // validated before any of them reaches SQL
        var dropIndexes = "drop index if exists authority_records_same_as" + string.Concat(sources.Select(src => $", authority_records_labels_{src}")) + "; ";
        var createSame = "create index authority_records_same_as on authority_records using gin (same_as); ";
        await using (var merge = new NpgsqlCommand(
            (rebuild ? dropIndexes : "")
            + """
            insert into authority_records (uri, source, label, labels, normalised_labels, type, begin_earliest, begin_latest, end_earliest, end_latest, lifespan_text, same_as, data, fetched_at, source_version)
            select distinct on (uri) uri, source, label, labels, normalised_labels, type, begin_earliest, begin_latest, end_earliest, end_latest, lifespan_text, same_as, data, fetched_at, source_version from authority_records_in order by uri
            on conflict (uri) do update set source = excluded.source, label = excluded.label, labels = excluded.labels, normalised_labels = excluded.normalised_labels, type = excluded.type,
                begin_earliest = excluded.begin_earliest, begin_latest = excluded.begin_latest, end_earliest = excluded.end_earliest, end_latest = excluded.end_latest, lifespan_text = excluded.lifespan_text,
                same_as = excluded.same_as, data = excluded.data, fetched_at = excluded.fetched_at, source_version = excluded.source_version;
            drop table authority_records_in;
            """
            + (rebuild ? createSame : "")
            + "analyze authority_records", conn))
        {
            merge.CommandTimeout = 0;
            await merge.ExecuteNonQueryAsync(ct);
        }
        // the per-source label indexes: rebuilt after a large batch (dropped above), created for a source new to the store, and the source counts refreshed
        await EnsureSourceIndexesAsync(conn, sources, ct);
        if (count >= VacuumAbove)
        {
            // a load leaves dead row versions (replaced records) and the GIN indexes with pending lists of new entries that
            // every lookup scans until a vacuum folds them in: reloading ULAN (404k rows) made each lookup 20 times slower
            // until one ran. Autovacuum would get there throttled, over an hour or more. So vacuum now, unthrottled; it
            // must run outside the transaction above, as a command of its own.
            await using (var stats = new NpgsqlCommand("alter table authority_records alter column normalised_labels set statistics 1000", conn)) await stats.ExecuteNonQueryAsync(ct);
            await using var vacuum = new NpgsqlCommand("vacuum (analyze) authority_records", conn) { CommandTimeout = 0 };
            await vacuum.ExecuteNonQueryAsync(ct);
        }
        return count;
    }

    /// <summary>Batches of at least this many records drop and rebuild the label indexes around the insert rather than maintaining them row by row. Settable for tests.</summary>
    internal int RebuildIndexesAbove { get; set; } = 500_000;

    /// <summary>Batches of at least this many records are followed by an unthrottled vacuum of the table, which folds the GIN pending lists in and clears the replaced rows.</summary>
    internal int VacuumAbove { get; set; } = 5_000;

    private static Task WriteText(NpgsqlBinaryImporter w, string? value, CancellationToken ct) => value is null ? w.WriteNullAsync(ct) : w.WriteAsync(value, NpgsqlDbType.Text, ct);
    private static Task WriteTime(NpgsqlBinaryImporter w, DateTimeOffset? value, CancellationToken ct) => value is null ? w.WriteNullAsync(ct) : w.WriteAsync(value.Value.ToUniversalTime(), NpgsqlDbType.TimestampTz, ct);

    private async Task<IReadOnlyList<AuthorityRecord>> QueryAuthoritiesAsync(string sql, Action<NpgsqlCommand> bind, CancellationToken ct)
    {
        var list = new List<AuthorityRecord>();
        await using var cmd = _db.CreateCommand(sql);
        bind(cmd);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new AuthorityRecord(r.GetString(0), r.GetString(1), Str(r, 2), r.GetFieldValue<string[]>(3), Str(r, 4), ReadLifespan(r, 5), r.GetFieldValue<string[]>(10), Str(r, 11), r.GetFieldValue<DateTimeOffset>(12), Str(r, 13)));
        return list;
    }

    // ---- runs ------------------------------------------------------------------------------------------------------

    private const string RunColumns = "r.id, r.dataset, r.manifest::text, r.dumps::text, r.started_at, r.finished_at, r.git_sha, r.counts::text, r.report";

    public async Task<Run> StartRunAsync(string dataset, string? manifestJson = null, string? dumpsJson = null, string? gitSha = null, CancellationToken ct = default)
    {
        // a run that never finished and is hours old was interrupted (the process died or was stopped); say so rather than
        // leave it looking live. Six hours is longer than any run so far; the jobs step will own run state properly.
        await using (var stale = _db.CreateCommand("update runs set report = 'interrupted' where dataset = @dataset and finished_at is null and report is null and started_at < now() - interval '6 hours'"))
        {
            Add(stale, "dataset", dataset);
            await stale.ExecuteNonQueryAsync(ct);
        }
        var id = $"run-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{IdMinter.Generate(6)}";
        await using var cmd = _db.CreateCommand("insert into runs (id, dataset, manifest, dumps, started_at, git_sha) values (@id, @dataset, @manifest, @dumps, @now, @sha)");
        Add(cmd, "id", id); Add(cmd, "dataset", dataset); AddJson(cmd, "manifest", manifestJson); AddJson(cmd, "dumps", dumpsJson); Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "sha", gitSha);
        await cmd.ExecuteNonQueryAsync(ct);
        return (await GetRunAsync(id, ct))!;
    }

    public async Task FinishRunAsync(string runId, string? countsJson, string? report, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update runs set finished_at = @now, counts = @counts, report = @report where id = @id");
        Add(cmd, "id", runId); Add(cmd, "now", DateTimeOffset.UtcNow); AddJson(cmd, "counts", countsJson); Add(cmd, "report", report);
        if (await cmd.ExecuteNonQueryAsync(ct) == 0) throw new KeyNotFoundException($"No run {runId}.");
    }

    public async Task<Run?> GetRunAsync(string runId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {RunColumns} from runs r where r.id = @id");
        Add(cmd, "id", runId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadRun(r) : null;
    }

    public async Task<IReadOnlyList<Run>> RunsAsync(string dataset, int limit = 20, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {RunColumns} from runs r where r.dataset = @dataset order by r.started_at desc limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "limit", limit);
        var list = new List<Run>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadRun(r));
        return list;
    }

    private static Run ReadRun(NpgsqlDataReader r) =>
        new(r.GetString(0), r.GetString(1), Str(r, 2), Str(r, 3), r.GetFieldValue<DateTimeOffset>(4), r.IsDBNull(5) ? null : r.GetFieldValue<DateTimeOffset>(5), Str(r, 6), Str(r, 7), Str(r, 8));

    // ---- projects, users, memberships, notes -------------------------------------------------------------------------

    public async Task UpsertProjectAsync(Project project, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            insert into projects (dataset, name, description, identifier_base, manifest, created_at, updated_at) values (@dataset, @name, @description, @base, @manifest, @now, @now)
            on conflict (dataset) do update set name = excluded.name, description = excluded.description, identifier_base = excluded.identifier_base, manifest = excluded.manifest, updated_at = excluded.updated_at
            """);
        Add(cmd, "dataset", project.Dataset); Add(cmd, "name", project.Name); Add(cmd, "description", project.Description); Add(cmd, "base", project.IdentifierBase); AddJson(cmd, "manifest", project.ManifestJson); Add(cmd, "now", DateTimeOffset.UtcNow);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private const string ProjectColumns = "p.dataset, p.name, p.description, p.identifier_base, p.manifest::text, p.created_at, p.updated_at";
    private static Project ReadProject(NpgsqlDataReader r) => new(r.GetString(0), r.GetString(1), Str(r, 2), r.GetString(3), Str(r, 4), r.GetFieldValue<DateTimeOffset>(5), r.GetFieldValue<DateTimeOffset>(6));

    public async Task<Project?> GetProjectAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {ProjectColumns} from projects p where p.dataset = @dataset");
        Add(cmd, "dataset", dataset);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? ReadProject(r) : null;
    }

    public async Task<IReadOnlyList<Project>> ListProjectsAsync(CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {ProjectColumns} from projects p order by p.name");
        var list = new List<Project>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadProject(r));
        return list;
    }

    public async Task UpsertUserAsync(string login, string? displayName, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("insert into users (login, display_name, last_seen) values (@login, @name, @now) on conflict (login) do update set display_name = coalesce(excluded.display_name, users.display_name), last_seen = excluded.last_seen");
        Add(cmd, "login", login); Add(cmd, "name", displayName); Add(cmd, "now", DateTimeOffset.UtcNow);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<User?> GetUserAsync(string login, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select login, display_name, created_at, last_seen from users where login = @login");
        Add(cmd, "login", login);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? new User(r.GetString(0), Str(r, 1), r.GetFieldValue<DateTimeOffset>(2), r.IsDBNull(3) ? null : r.GetFieldValue<DateTimeOffset>(3)) : null;
    }

    public async Task SetMembershipAsync(string dataset, string login, string role, CancellationToken ct = default)
    {
        if (!ProjectRole.All.Contains(role)) throw new ArgumentException($"Unknown role '{role}'.", nameof(role));
        await using var cmd = _db.CreateCommand("insert into memberships (dataset, login, role) values (@dataset, @login, @role) on conflict (dataset, login) do update set role = excluded.role");
        Add(cmd, "dataset", dataset); Add(cmd, "login", login); Add(cmd, "role", role);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task RemoveMembershipAsync(string dataset, string login, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from memberships where dataset = @dataset and login = @login");
        Add(cmd, "dataset", dataset); Add(cmd, "login", login);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task<IReadOnlyList<Membership>> MembershipsWhereAsync(string where, Action<NpgsqlCommand> bind, CancellationToken ct)
    {
        await using var cmd = _db.CreateCommand($"select dataset, login, role, added_at from memberships where {where} order by dataset, login");
        bind(cmd);
        var list = new List<Membership>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new Membership(r.GetString(0), r.GetString(1), r.GetString(2), r.GetFieldValue<DateTimeOffset>(3)));
        return list;
    }

    public Task<IReadOnlyList<Membership>> MembershipsAsync(string dataset, CancellationToken ct = default) => MembershipsWhereAsync("dataset = @dataset", cmd => Add(cmd, "dataset", dataset), ct);
    public Task<IReadOnlyList<Membership>> MembershipsForAsync(string login, CancellationToken ct = default) => MembershipsWhereAsync("login = @login", cmd => Add(cmd, "login", login), ct);

    public async Task<Note> AddNoteAsync(string dataset, string target, string? author, string text, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("insert into notes (dataset, target, author, text) values (@dataset, @target, @author, @text) returning id, created_at");
        Add(cmd, "dataset", dataset); Add(cmd, "target", target); Add(cmd, "author", author); Add(cmd, "text", text);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return new Note(r.GetInt64(0), dataset, target, author, text, r.GetFieldValue<DateTimeOffset>(1));
    }

    public async Task<IReadOnlyList<Note>> RecentNotesAsync(string dataset, int limit = 50, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select id, dataset, target, author, text, created_at from notes where dataset = @dataset order by created_at desc, id desc limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "limit", limit);
        var list = new List<Note>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new Note(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), r.GetString(4), r.GetFieldValue<DateTimeOffset>(5)));
        return list;
    }

    public async Task<IReadOnlyList<DecidedString>> RecentHumanDecisionsAsync(string dataset, int limit = 50, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"select {StringColumns}, {DecisionColumns} " +
            "from decisions d join source_strings s on s.id = d.source_string_id where s.dataset = @dataset and d.reviewer is not null order by d.decided_at desc, d.id desc limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "limit", limit);
        var list = new List<DecidedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new DecidedString(ReadString(r), new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19))));
        return list;
    }

    public async Task<IReadOnlyList<Note>> NotesAsync(string dataset, string target, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select id, dataset, target, author, text, created_at from notes where dataset = @dataset and target = @target order by created_at");
        Add(cmd, "dataset", dataset); Add(cmd, "target", target);
        var list = new List<Note>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new Note(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), r.GetString(4), r.GetFieldValue<DateTimeOffset>(5)));
        return list;
    }

    // ---- the records behind the strings ----------------------------------------------------------------------

    public async Task<IReadOnlyDictionary<(string Context, string Normalised), long>> StringKeysAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select id, context, normalised from source_strings where dataset = @dataset");
        Add(cmd, "dataset", dataset);
        var keys = new Dictionary<(string, string), long>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) keys[(r.GetString(1), r.GetString(2))] = r.GetInt64(0);
        return keys;
    }

    public async Task PutExamplesAsync(IReadOnlyList<StringExample> examples, CancellationToken ct = default)
    {
        if (examples.Count == 0) return;
        // the record's row first, when no collect has written it (a test, or a caller with examples alone); a collect's own row is left as it is
        const string rows = "from unnest(@s, @r, @src, @t, @d, @f, @j, @p, @ps) as x(s, r, src, t, d, f, j, p, ps) join source_strings ss on ss.id = x.s ";
        await using var batch = _db.CreateBatch();
        var records = new NpgsqlBatchCommand(
            "insert into records (dataset, system, record_id, title, date, fields) " +
            "select distinct on (ss.dataset, x.src, x.r) ss.dataset, x.src, x.r, x.t, x.d, x.j::jsonb " + rows +
            "on conflict (dataset, system, record_id) do nothing");
        var occurrences = new NpgsqlBatchCommand(
            "insert into occurrences (dataset, system, record_id, string_id, field, position, parent_string_id) " +
            "select distinct on (ss.dataset, x.src, x.r, x.s) ss.dataset, x.src, x.r, x.s, x.f, x.p, x.ps " + rows +
            "on conflict (dataset, system, record_id, string_id) do update set field = excluded.field, position = excluded.position, parent_string_id = excluded.parent_string_id");
        foreach (var cmd in new[] { records, occurrences })
        {
            cmd.Parameters.AddWithValue("s", examples.Select(e => e.StringId).ToArray());
            cmd.Parameters.AddWithValue("r", examples.Select(e => e.RecordId).ToArray());
            cmd.Parameters.AddWithValue("src", examples.Select(e => e.Source).ToArray());
            cmd.Parameters.AddWithValue("t", examples.Select(e => e.Title).ToArray());
            cmd.Parameters.AddWithValue("d", examples.Select(e => e.Date).ToArray());
            cmd.Parameters.AddWithValue("f", examples.Select(e => e.Field).ToArray());
            cmd.Parameters.AddWithValue("j", examples.Select(e => e.RecordJson).ToArray());
            cmd.Parameters.AddWithValue("p", examples.Select(e => e.Position).ToArray());
            cmd.Parameters.AddWithValue("ps", examples.Select(e => e.ParentStringId).ToArray());
            batch.BatchCommands.Add(cmd);
        }
        await batch.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> CountStringRecordsAsync(string dataset, CancellationToken ct = default)
    {
        // a string no record holds any longer counts 0; one that never had an occurrence kept (a test's, a caller's with strings alone) is left
        await using var cmd = _db.CreateCommand(
            """
            update source_strings s set occurrences = n.records
            from (select string_id, count(distinct (system, record_id))::int records from occurrences where dataset = @dataset group by 1) n
            where s.id = n.string_id and s.dataset = @dataset and s.occurrences <> n.records
            """);
        cmd.CommandTimeout = 0;
        Add(cmd, "dataset", dataset);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> ClearExamplesAsync(string dataset, string source, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from occurrences where dataset = @dataset and system = @source");
        cmd.CommandTimeout = 0;
        Add(cmd, "dataset", dataset); Add(cmd, "source", source);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private const string ExampleColumns = "o.string_id, o.record_id, o.system, r.title, r.date, o.field, r.fields::text, o.parent_string_id, o.position";
    private static StringExample ReadExample(NpgsqlDataReader r) =>
        new(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), Str(r, 4), r.GetString(5), Str(r, 6), r.IsDBNull(7) ? null : r.GetInt64(7), r.GetInt32(8));

    public async Task<IReadOnlyList<StringExample>> ExamplesForAsync(long stringId, int limit = 3, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand($"select {ExampleColumns} from occurrences o join records r using (dataset, system, record_id) where o.string_id = @id order by o.record_id limit @limit");
        Add(cmd, "id", stringId); Add(cmd, "limit", limit);
        var list = new List<StringExample>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadExample(r));
        return list;
    }

    public async Task PutRecordsAsync(string dataset, string collect, IReadOnlyList<SourceRecord> records, CancellationToken ct = default)
    {
        if (records.Count == 0) return;
        await using var cmd = _db.CreateCommand(
            "insert into records (dataset, system, record_id, title, date, fields, fingerprint, first_collect, last_collect) " +
            "select @dataset, sys, r, t, d, j::jsonb, fp, @collect, @collect from unnest(@sys, @r, @t, @d, @j, @fp) as x(sys, r, t, d, j, fp) " +
            "on conflict (dataset, system, record_id) do update set title = excluded.title, date = excluded.date, fields = excluded.fields, fingerprint = excluded.fingerprint, " +
            "first_collect = coalesce(records.first_collect, excluded.first_collect), last_collect = excluded.last_collect, gone_at = null");
        Add(cmd, "dataset", dataset); Add(cmd, "collect", collect);
        Add(cmd, "sys", records.Select(x => x.System).ToArray());
        Add(cmd, "r", records.Select(x => x.RecordId).ToArray());
        Add(cmd, "t", records.Select(x => x.Title).ToArray());
        Add(cmd, "d", records.Select(x => x.Date).ToArray());
        Add(cmd, "j", records.Select(x => x.FieldsJson).ToArray());
        Add(cmd, "fp", records.Select(x => x.Fingerprint).ToArray());
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> MarkRecordsGoneAsync(string dataset, string system, string collect, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update records set gone_at = now() where dataset = @dataset and system = @system and last_collect is distinct from @collect and gone_at is null");
        Add(cmd, "dataset", dataset); Add(cmd, "system", system); Add(cmd, "collect", collect);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>The records of a source that a dataset's strings have as candidates (in the evidence of their standing decisions) or its entities hold as identifiers.</summary>
    public async Task<IReadOnlySet<string>> CandidateUrisAsync(string dataset, string source, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select distinct m->>'uri' from decisions d join source_strings s on s.id = d.source_string_id
            cross join lateral jsonb_array_elements(case when jsonb_typeof(d.evidence->'groups') = 'array' then d.evidence->'groups' else '[]'::jsonb end) g
            cross join lateral jsonb_array_elements(g->'members') m
            where d.valid and s.dataset = @dataset and m->>'source' = @source
            union
            select q.uri from entity_equivalents q join entities e on e.id = q.entity_id where e.dataset = @dataset and q.source = @source
            """);
        cmd.CommandTimeout = 1800;
        Add(cmd, "dataset", dataset); Add(cmd, "source", source);
        var uris = new HashSet<string>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) if (!r.IsDBNull(0)) uris.Add(r.GetString(0));
        return uris;
    }

    /// <summary>Sets each record's <c>sources</c> (its source citations, as its bulk file gives them), leaving the rest of its data; returns how many records were there to take them.</summary>
    public async Task<int> PutAuthoritySourcesAsync(IEnumerable<(string Uri, IReadOnlyList<string> Sources)> rows, CancellationToken ct = default)
    {
        var written = 0;
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("update authority_records set data = coalesce(data, '{}'::jsonb) || jsonb_build_object('sources', @sources) where uri = @uri", conn);
        var uri = cmd.Parameters.Add("uri", NpgsqlDbType.Text);
        var sources = cmd.Parameters.Add("sources", NpgsqlDbType.Jsonb);
        foreach (var row in rows)
        {
            uri.Value = row.Uri; sources.Value = System.Text.Json.JsonSerializer.Serialize(row.Sources);
            written += await cmd.ExecuteNonQueryAsync(ct);
        }
        return written;
    }

    public async Task<int> ReplaceCitedElsewhereAsync(string dataset, IReadOnlyList<CitedElsewhereRow> rows, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using (var clear = new NpgsqlCommand("delete from cited_elsewhere where dataset = @dataset and dismissed_at is null", conn, tx))
        {
            clear.Parameters.AddWithValue("dataset", dataset);
            await clear.ExecuteNonQueryAsync(ct);
        }
        var written = 0;
        await using var cmd = new NpgsqlCommand(
            """
            insert into cited_elsewhere (dataset, string_id, cited_uri, entity_id, cited_label, title, citation)
            values (@dataset, @string, @uri, @entity, @label, @title, @citation) on conflict do nothing
            """, conn, tx);
        cmd.Parameters.AddWithValue("dataset", dataset);
        var str = cmd.Parameters.Add("string", NpgsqlDbType.Bigint); var uri = cmd.Parameters.Add("uri", NpgsqlDbType.Text); var entity = cmd.Parameters.Add("entity", NpgsqlDbType.Text);
        var label = cmd.Parameters.Add("label", NpgsqlDbType.Text); var title = cmd.Parameters.Add("title", NpgsqlDbType.Text); var citation = cmd.Parameters.Add("citation", NpgsqlDbType.Text);
        foreach (var row in rows)
        {
            str.Value = row.StringId; uri.Value = row.CitedUri; entity.Value = row.EntityId; label.Value = (object?)row.CitedLabel ?? DBNull.Value; title.Value = row.Title; citation.Value = row.Citation;
            written += await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return written;
    }

    public async Task<IReadOnlyList<CitedElsewhereRow>> CitedElsewhereAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select c.string_id, s.raw, s.context, c.entity_id, e.label, c.cited_uri, c.cited_label, c.title, c.citation,
                   (select count(*)::int from occurrences o where o.string_id = s.id),
                   exists (select 1 from entity_equivalents q join authority_records a on a.uri = c.cited_uri where q.entity_id = c.entity_id and q.source = a.source),
                   exists (select 1 from entity_equivalents q join authority_records a on a.uri = c.cited_uri where q.entity_id = c.entity_id and a.same_as @> array[q.uri])
                   or exists (select 1 from entity_equivalents q join authority_records a on a.uri = q.uri where q.entity_id = c.entity_id and a.same_as @> array[c.cited_uri])
            from cited_elsewhere c
            join source_strings s on s.id = c.string_id
            join decisions d on d.source_string_id = s.id and d.valid and d.entity_id = c.entity_id
            left join entities e on e.id = c.entity_id
            where c.dataset = @dataset and c.dismissed_at is null
              and not exists (select 1 from entity_equivalents q where q.entity_id = c.entity_id and q.uri = c.cited_uri)
            order by s.raw, c.cited_label
            """);
        Add(cmd, "dataset", dataset);
        var list = new List<CitedElsewhereRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new CitedElsewhereRow(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), Str(r, 4), r.GetString(5), Str(r, 6), r.GetString(7), r.GetString(8), r.GetInt32(9), r.GetBoolean(10), r.GetBoolean(11)));
        return list;
    }

    public async Task<int> DismissCitedElsewhereAsync(string dataset, long stringId, string reviewer, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update cited_elsewhere set dismissed_at = now(), dismissed_by = @reviewer where dataset = @dataset and string_id = @id and dismissed_at is null");
        Add(cmd, "dataset", dataset); Add(cmd, "id", stringId); Add(cmd, "reviewer", reviewer);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> EarlierCopiesAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            with mine as (
                select r.dataset, r.system, r.record_id, r.title, substring(r.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int as y
                from occurrences o join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
                where o.string_id = @id and length(r.title) >= 15)
            select m.system, m.record_id, min(substring(e.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int)
            from mine m join records e on e.dataset = m.dataset and lower(e.title) = lower(m.title) and (e.system, e.record_id) <> (m.system, m.record_id)
            where substring(e.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int < m.y - 1
            group by 1, 2
            """);
        Add(cmd, "id", stringId);
        var found = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetString(0) + "|" + r.GetString(1)] = r.GetInt32(2);
        return found;
    }

    public async Task<(int Records, IReadOnlyList<(string Title, string? Date)> Titles)> TitlesUnderAuthorityAsync(string dataset, string uri, long exceptStringId, int limit = 3, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("""
            with held as (
                select distinct d.source_string_id sid
                from entity_equivalents q join entities e on e.id = q.entity_id and e.dataset = @dataset and e.merged_into is null
                join decisions d on d.entity_id = q.entity_id and d.valid and d.method not in ('queued', 'minted') and d.source_string_id <> @except
                where q.uri = @uri),
            mine as (select system, record_id from occurrences where string_id = @except),
            recs as (select distinct o.system, o.record_id from held h join occurrences o on o.string_id = h.sid
                     where not exists (select 1 from mine m where m.system = o.system and m.record_id = o.record_id))
            select (select count(*) from recs), t.title, t.date from (select 1) one left join lateral (
                select distinct on (r.title) r.title, r.date from recs join records r on r.dataset = @dataset and r.system = recs.system and r.record_id = recs.record_id
                where r.title is not null order by r.title limit @limit) t on true
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "uri", uri); Add(cmd, "except", exceptStringId); Add(cmd, "limit", limit);
        var titles = new List<(string, string?)>();
        var records = 0;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            records = Convert.ToInt32(reader.GetValue(0), CultureInfo.InvariantCulture);
            if (!reader.IsDBNull(1)) titles.Add((reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetValue(2).ToString()));
        }
        return (Math.Max(records, titles.Count), titles);
    }

    public async Task<int> RecordCountAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select count(*) from occurrences where string_id = @id");
        Add(cmd, "id", stringId);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<Reconciliation.ProfiledRecord>> RecordsToProfileAsync(long stringId, int limit = 2000, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select distinct on (r.system, r.record_id) r.system, r.record_id, r.title, r.date, r.fields::text from occurrences o join records r using (dataset, system, record_id) " +
            "where o.string_id = @id order by r.system, r.record_id limit @limit");
        Add(cmd, "id", stringId); Add(cmd, "limit", limit);
        var list = new List<Reconciliation.ProfiledRecord>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var fields = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
            if (Str(r, 4) is { } json)
            {
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                    foreach (var p in doc.RootElement.EnumerateObject())
                        if (p.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                            fields[p.Name] = [.. p.Value.EnumerateArray().Where(v => v.ValueKind == System.Text.Json.JsonValueKind.String).Select(v => v.GetString()!)];
            }
            list.Add(new Reconciliation.ProfiledRecord(r.GetString(0), r.GetString(1), Str(r, 2), Str(r, 3), fields));
        }
        return list;
    }

    public async Task<IReadOnlyList<AwayRow>> QualifiedPlacesOutweighedAsync(string dataset, CancellationToken ct = default)
    {
        // each name looked up on its own (lateral, offset 0), as in the check beside it; half a second over PMC
        await using var cmd = _db.CreateCommand(
            """
            with m as materialized (
                select distinct e.id, e.label, e.status, s.normalised as key
                from entities e join decisions d on d.entity_id = e.id and d.valid and d.method <> 'human' join source_strings s on s.id = d.source_string_id
                where e.dataset = @dataset and e.class = 'Place' and e.merged_into is null and e.status <> 'confirmed' and e.label ~ '\([^)]*\)\s*$' and s.raw !~ '[,(\[?]'),
            o as materialized (
                select m.*, w.uri as item, w.descr, w.sitelinks, w.ilat, w.ilong
                from m cross join lateral (
                    select q.uri, coalesce(a.data->>'description', a.data->'pulled'->>'description') as descr, coalesce((a.data->>'sitelinks')::int, 0) as sitelinks,
                           coalesce(a.data->>'lat', a.data->'pulled'->>'lat')::double precision as ilat, coalesce(a.data->>'long', a.data->'pulled'->>'long')::double precision as ilong
                    from entity_equivalents q join authority_records a on a.uri = q.uri where q.entity_id = m.id and q.source = 'wikidata' order by 3 desc limit 1) w)
            select distinct on (o.id) o.id, coalesce(n.label, o.label), o.status, (select count(*) from decisions d where d.valid and d.entity_id = o.id), o.item, o.descr, o.sitelinks,
                   coalesce(t.uri, n.uri), coalesce(t.data->>'parentString', n.descr, ''), n.sitelinks, n.uri, false, n.descr,
                   o.ilat, o.ilong, (t.data->>'lat')::double precision, (t.data->>'long')::double precision, o.label
            from o cross join lateral (
                    select a.uri, a.label, a.same_as, coalesce((a.data->>'sitelinks')::int, 0) as sitelinks, a.data->>'description' as descr from authority_records a
                    where a.source = 'wikidata' and a.type = 'Place' and a.normalised_labels @> array[o.key]
                      and not exists (select 1 from entity_equivalents q where q.entity_id = o.id and q.uri = a.uri)
                    order by 4 desc limit 1 offset 0) n
                 left join lateral (select t.uri, t.data from authority_records t where t.uri = any(n.same_as) and t.source = 'tgn' and t.type = 'Place' limit 1 offset 0) t on true
            where n.sitelinks > 1.5 * greatest(o.sitelinks, 1)
            order by o.id, n.sitelinks desc
            """);
        Add(cmd, "dataset", dataset);
        cmd.CommandTimeout = 120;
        var list = new List<AwayRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new AwayRow(r.GetString(0), Str(r, 1) ?? "", r.GetString(2), Convert.ToInt32(r.GetInt64(3)), r.GetString(4), Str(r, 5), r.GetInt32(6), r.GetString(7), Str(r, 8) ?? "", r.GetInt32(9), Str(r, 10), r.GetBoolean(11), Str(r, 12))
            {
                ItemAt = r.IsDBNull(13) || r.IsDBNull(14) ? null : (r.GetDouble(13), r.GetDouble(14)),
                HomeAt = r.IsDBNull(15) || r.IsDBNull(16) ? null : (r.GetDouble(15), r.GetDouble(16)),
                EntityLabel = Str(r, 17),
            });
        return list;
    }

    public async Task<bool> HasImportedIdentifiersAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select exists (select 1 from entities e join entity_equivalents q on q.entity_id = e.id and q.method = 'imported' where e.dataset = @dataset)");
        Add(cmd, "dataset", dataset);
        return (bool)(await cmd.ExecuteScalarAsync(ct))!;
    }

    // the kinds of place a home may be, by TGN's place types (AAT): nations, countries (sovereign states); and for a name typed,
    // also continents, states, provinces, island groups, general regions (read off TGN's own records, 2026-12-23: the United
    // Kingdom is a nation, England a country, California a state, Ontario a province, the British Isles an island group)
    private static readonly string[] HomeListed = ["http://vocab.getty.edu/aat/300128207", "http://vocab.getty.edu/aat/300387506"];
    private static readonly string[] HomeNamed = [.. HomeListed, "http://vocab.getty.edu/aat/300128176", "http://vocab.getty.edu/aat/300000776", "http://vocab.getty.edu/aat/300000774", "http://vocab.getty.edu/aat/300386853", "http://vocab.getty.edu/aat/300387346"];

    public async Task<IReadOnlyList<(string Name, string Kind, string Within)>> HomePlacesAsync(string? named = null, CancellationToken ct = default)
    {
        // The list gives each nation and country BY THE NAME THE CHAINS WRITE ("Germany"), not the record's own first label
        // ("Deutschland"): home is looked for in a place's chain, so only the chain's word will do. The name is read off the
        // chains of the places directly within it; that reads every place of the gazetteer (some 50 s), so the caller keeps it.
        await using var cmd = _db.CreateCommand(named is null
            ? """
              with nation as materialized (
                  select t.labels, t.data->>'parentString' as within, t.data->>'placeType' as kind from authority_records t
                  where t.source = 'tgn' and t.type = 'Place' and t.data->>'placeType' = any(@kinds)),
              chain as materialized (
                  select distinct split_part(ps, ', ', 1) as name, substring(ps from position(', ' in ps) + 2) as rest
                  from (select data->>'parentString' as ps from authority_records where source = 'tgn') p where ps ~ '^[^,]+(, [^,]+){1,2}, World$')
              select distinct c.name, coalesce(k.label, ''), c.rest, lower(c.name) from chain c
              join nation n on n.within = c.rest and c.name = any(n.labels)
              left join authority_records k on k.uri = n.kind
              order by 4, 3
              """
            : """
              select distinct t.label, coalesce(k.label, ''), coalesce(t.data->>'parentString', '') from authority_records t left join authority_records k on k.uri = t.data->>'placeType'
              where t.source = 'tgn' and t.type = 'Place' and t.normalised_labels @> array[lower(@named)] and lower(t.label) = lower(@named) and t.data->>'placeType' = any(@kinds) order by 3
              """);
        cmd.CommandTimeout = 300;
        Add(cmd, "kinds", named is null ? HomeListed : HomeNamed.Except(HomeListed).ToArray());
        if (named is not null) Add(cmd, "named", named.Trim());
        var list = new List<(string, string, string)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1), r.GetString(2)));
        return list;
    }

    public async Task<IReadOnlyList<AbroadRow>> PlacesMatchedAbroadAsync(string dataset, string homePlace, CancellationToken ct = default, string? only = null)
    {
        // counted before it was built (2026-12-23, reports/q-abroad.sql): 781 such entities abroad on the largest project, 574 with a
        // string that has no qualifier, 39 with a place of the name at home, 38 where a rule and not a person decided such a string
        // (a person's decision of ANOTHER string of the entity does not take it off: "New York" is listed though someone decided
        // "New York (Madison Avenue)" onto it).
        // By record since the same day (the owner: "It may be Boston MA in one record and Boston, Lincs in another"): a string all of
        // whose records have a decision of their own has nothing left to look at, and does not list its place. A string with no
        // record of its own counts as before.
        // Each name is looked up on its own through TGN's label index, as the check of the import's places does.
        // The places at home are those the gazetteer gives the name among ITS names, not only as its first (the owner, 2026-12-23:
        // "Kingston" could not be said to be Kingston upon Thames); whether a place of exactly the name is among them, which is
        // what lists the entity, is the caller's to say.
        await using var cmd = _db.CreateCommand(
            """
            with c as materialized (
                select e.id, e.label, q.uri as matched, a.label as matched_label, a.data->>'parentString' as chain
                from entities e
                     join entity_equivalents q on q.entity_id = e.id and q.source = 'tgn'
                     join authority_records a on a.uri = q.uri
                where e.dataset = @dataset and e.class = 'Place' and e.merged_into is null and e.status = 'aligned'
                  and (@only::text is null or e.id = @only)
                  and a.data->>'parentString' is not null and a.data->>'parentString' not ilike @home
                  and exists (select 1 from decisions d join source_strings s on s.id = d.source_string_id
                              where d.valid and d.entity_id = e.id and s.raw !~ '[,(\[]' and d.method <> all(@persons)
                                and (not exists (select 1 from occurrences o where o.string_id = s.id)
                                     or exists (select 1 from occurrences o where o.string_id = s.id and not exists (
                                                  select 1 from record_decisions rd where rd.dataset = o.dataset and rd.system = o.system and rd.record_id = o.record_id
                                                                                      and rd.field = o.field and rd.normalised = s.normalised and rd.valid)))))
            select c.id, c.label, c.matched, c.matched_label, c.chain,
                   (select array_agg(s.id order by s.raw, s.id) from decisions d join source_strings s on s.id = d.source_string_id where d.valid and d.entity_id = c.id),
                   (select array_agg(s.raw order by s.raw, s.id) from decisions d join source_strings s on s.id = d.source_string_id where d.valid and d.entity_id = c.id),
                   (select array_agg(s.occurrences order by s.raw, s.id) from decisions d join source_strings s on s.id = d.source_string_id where d.valid and d.entity_id = c.id),
                   t.uri, t.label, t.data->>'parentString', coalesce(h.sitelinks, 0), hold.id, hold.label, t.names
            from c cross join lateral (select t.uri, t.label, t.data, coalesce(cardinality(t.labels), 0) as names from authority_records t where t.source = 'tgn' and t.normalised_labels @> array[lower(c.label)]
                                         and t.type = 'Place' and t.data->>'parentString' ilike @home offset 0) t
                 left join lateral (select coalesce((x.data->>'sitelinks')::int, 0) as sitelinks from authority_records x
                                    where x.source = 'wikidata' and x.same_as @> array[t.uri] order by 1 desc limit 1) h on true
                 left join lateral (select x.id, x.label from entity_equivalents qq join entities x on x.id = qq.entity_id
                                    where qq.uri = t.uri and x.dataset = @dataset and x.merged_into is null and x.id <> c.id limit 1) hold on true
            order by c.label, c.id, t.uri
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "home", Like(homePlace));
        Add(cmd, "persons", new[] { DecisionMethod.Human, DecisionMethod.Override, DecisionMethod.ByRecord, DecisionMethod.Asserted, DecisionMethod.LlmProposedThenHuman });
        cmd.Parameters.Add(new NpgsqlParameter("only", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)only ?? DBNull.Value });
        var list = new List<AbroadRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new AbroadRow(r.GetString(0), Str(r, 1), r.GetString(2), Str(r, 3), r.GetString(4), r.GetFieldValue<long[]>(5), r.GetFieldValue<string[]>(6), r.GetFieldValue<int[]>(7),
                r.GetString(8), Str(r, 9) ?? "", Str(r, 10) ?? "", r.GetInt32(11), Str(r, 12), Str(r, 13), r.GetInt32(14)));
        return list;
    }

    public async Task<IReadOnlyList<DeadBeforeRow>> DeadBeforeAsync(string dataset, IReadOnlyCollection<string> contexts, CancellationToken ct = default, string? only = null)
    {
        // counted before it was built (2026-12-23, reports/q/dead-before*.sql): on the largest project 902 people a rule decided
        // who had died before a record of theirs, 137 of them with a dated namesake alive at the first such record; of 40 read,
        // four or five were the wrong person. As built it differs in three ways, each counted (reports/q/dead2-*.sql; 128 people
        // and 234 records over that project's three fields of makers and agents):
        //  - the namesake is one of the STRING's name as written, less its brackets and dates ("perry, grayson"), and only where
        //    the string is written forename first the name of the entity's own LoC heading: by every label of the entity's record
        //    a pseudonym's real name brought thirty-eight John Williamses to "Pasquin, Anthony";
        //  - the namesake is alive and adult at the record that is listed, not only at the first late one;
        //  - a string decided by "asserted" (the record's own identifier) is a person's word and is not listed.
        // Each name is looked up on its own through the Library of Congress's label index (the source literal, lateral, offset 0),
        // as the other checks do: 2 seconds on that project with the cache warm (half of it reading the deaths), 14 the first time of a day.
        await using var cmd = _db.CreateCommand(
            """
            with st as materialized (
                select d.entity_id as eid, e.label, s.id as sid, s.raw, s.normalised,
                       btrim(regexp_replace(regexp_replace(s.normalised, '\s*(\[[^\]]*\]|\([^)]*\))', '', 'g'), '[,\s]*[0-9].*$', ''), ' ,') as nm
                from source_strings s join decisions d on d.source_string_id = s.id and d.valid
                     join entities e on e.id = d.entity_id and e.class = 'Person' and e.merged_into is null
                where s.dataset = @dataset and s.context = any(@contexts) and d.method <> all(@persons) and (@only::text is null or d.entity_id = @only)
            ), dth as materialized (
                -- a death its source states (both edges, a year or so apart), not a window an active date was widened to
                select q.entity_id as eid, min(extract(year from ar.end_latest)::int) as died,
                       (array_agg(ar.label order by ar.end_latest, ar.source, ar.uri))[1] as by_label, (array_agg(ar.source order by ar.end_latest, ar.source, ar.uri))[1] as by_source
                from entity_equivalents q join authority_records ar on ar.uri = q.uri
                where q.entity_id in (select eid from st) and ar.end_latest is not null and ar.end_earliest is not null and ar.end_latest - ar.end_earliest < interval '800 days'
                group by q.entity_id
            ), late as materialized (
                -- the strings of people with a stated death first, then each record by its key: joined plainly the planner hashed
                -- every record of the project with its fields, or merged through every occurrence: three seconds of the five (timed 2026-12-23)
                select c.eid, c.label, c.sid, c.raw, c.nm, c.system, c.record_id, c.field, c.parent_string_id, c.position, r.title, r.date, r.y, c.died, c.by_label, c.by_source
                from (select st.eid, st.label, st.sid, st.raw, st.nm, st.normalised, o.dataset, o.system, o.record_id, o.field, o.parent_string_id, o.position, dth.died, dth.by_label, dth.by_source
                      from st join dth on dth.eid = st.eid
                           cross join lateral (select o.dataset, o.system, o.record_id, o.field, o.parent_string_id, o.position from occurrences o where o.string_id = st.sid offset 0) o) c
                     cross join lateral (select r.title, r.date, substring(r.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int as y
                                         from records r where r.dataset = c.dataset and r.system = c.system and r.record_id = c.record_id offset 0) r
                where r.y > c.died
                  and not exists (select 1 from record_decisions rd where rd.dataset = c.dataset and rd.system = c.system and rd.record_id = c.record_id
                                                                      and rd.field = c.field and rd.normalised = c.normalised and rd.valid)
            ), ent as (
                select eid, sid, min(nm) as nm, min(y) as miny, max(y) as maxy from late group by eid, sid
            ), names as materialized (
                select ent.eid, ent.sid, ent.miny, ent.maxy,
                       case when ent.nm like '%,%' and ent.nm !~ '[0-9]' then array[ent.nm]
                            else (select array_agg(distinct n) from entity_equivalents q join authority_records ar on ar.uri = q.uri and ar.source = 'loc', unnest(ar.normalised_labels) n
                                  where q.entity_id = ent.eid and n !~ '[0-9]' and n like '%,%' and lower(ar.label) like replace(replace(n, '%', '\%'), '_', '\_') || '%') end as ns
                from ent
            ), other as materialized (
                select nm.sid, x.uri, x.label, x.b, x.d, hold.id as hold_id, hold.label as hold_label
                from names nm cross join lateral (
                         select x.uri, x.label, extract(year from x.begin_earliest)::int as b, extract(year from x.end_latest)::int as d
                         from authority_records x
                         where x.source = 'loc' and x.normalised_labels && nm.ns and x.type = 'Person'
                           and x.begin_earliest is not null and x.begin_latest - x.begin_earliest < interval '800 days' and coalesce(x.lifespan_text, '') !~ '^2000-?$'
                           and not exists (select 1 from entity_equivalents q2 where q2.entity_id = nm.eid and q2.uri = x.uri)
                         offset 0) x
                     left join lateral (select e2.id, e2.label from entity_equivalents qq join entities e2 on e2.id = qq.entity_id
                                        where qq.uri = x.uri and e2.dataset = @dataset and e2.merged_into is null and e2.id <> nm.eid limit 1) hold on true
                where nm.ns is not null and x.b <= nm.maxy - @young and x.b >= nm.miny - @old and (x.d is null or x.d >= nm.miny)
            )
            select l.eid, l.label, l.died, l.by_label, l.by_source, l.sid, l.raw, l.record_id, l.system, l.title, l.date, l.field, (select r.fields::text from records r where r.dataset = @dataset and r.system = l.system and r.record_id = l.record_id), l.parent_string_id, l.position, l.y,
                   exists (select 1 from st s3 join occurrences o2 on o2.string_id = s3.sid
                                join record_decisions rd on rd.dataset = o2.dataset and rd.system = o2.system and rd.record_id = o2.record_id and rd.field = o2.field and rd.normalised = s3.normalised and rd.valid
                           where s3.eid = l.eid),
                   k.uris, k.labels, k.born, k.died, k.hold_ids, k.hold_labels
            from late l cross join lateral (
                     select array_agg(o.uri order by o.b, o.uri) as uris, array_agg(coalesce(o.label, '') order by o.b, o.uri) as labels, array_agg(o.b order by o.b, o.uri) as born,
                            array_agg(coalesce(o.d, -1) order by o.b, o.uri) as died, array_agg(coalesce(o.hold_id, '') order by o.b, o.uri) as hold_ids, array_agg(coalesce(o.hold_label, '') order by o.b, o.uri) as hold_labels
                     from other o where o.sid = l.sid) k
            where k.uris is not null
            order by l.label, l.eid, l.y, l.record_id, l.sid
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "contexts", contexts.ToArray());
        Add(cmd, "young", NamesakePerson.YearsBefore); Add(cmd, "old", DeadNamesake.OldestAt);
        Add(cmd, "persons", new[] { DecisionMethod.Human, DecisionMethod.Override, DecisionMethod.ByRecord, DecisionMethod.Asserted, DecisionMethod.LlmProposedThenHuman });
        cmd.Parameters.Add(new NpgsqlParameter("only", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)only ?? DBNull.Value });
        var list = new List<DeadBeforeRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var uris = r.GetFieldValue<string[]>(17); var labels = r.GetFieldValue<string[]>(18); var born = r.GetFieldValue<int[]>(19); var died = r.GetFieldValue<int[]>(20);
            var holdIds = r.GetFieldValue<string[]>(21); var holdLabels = r.GetFieldValue<string[]>(22);
            var namesakes = uris.Select((u, i) => new DeadNamesake(u, labels[i].Length == 0 ? null : labels[i], born[i], died[i] < 0 ? null : died[i],
                holdIds[i].Length == 0 ? null : holdIds[i], holdLabels[i].Length == 0 ? null : holdLabels[i])).ToList();
            list.Add(new DeadBeforeRow(r.GetString(0), Str(r, 1), r.GetInt32(2), Str(r, 3), Str(r, 4), r.GetString(6),
                new StringExample(r.GetInt64(5), r.GetString(7), r.GetString(8), Str(r, 9), Str(r, 10), r.GetString(11), Str(r, 12), r.IsDBNull(13) ? null : r.GetInt64(13), r.GetInt32(14)),
                r.GetInt32(15), r.GetBoolean(16), namesakes));
        }
        return list;
    }

    public async Task<IReadOnlyList<AwayRow>> ImportedPlacesWithHomeNamesakesAsync(string dataset, string homePlace, CancellationToken ct = default)
    {
        // the source literal lets the lookup use TGN's own label index (schema version 5)
        // and each name is looked up on its own (lateral, offset 0): joined plainly, the planner scanned every authority record, eleven seconds
        // where this takes a quarter of one (the owner, 2026-11-15: "the checks page takes a long time to load")
        await using var cmd = _db.CreateCommand(
            """
            with c as materialized (
                -- what a pull brought says what the item is when the index has no row of its own for it ("Berwick": a hamlet in Kent)
                select e.id, e.label, e.status, q.uri as item, coalesce(w.data->>'description', w.data->'pulled'->>'description') as descr, coalesce((w.data->>'sitelinks')::int, 0) as sitelinks,
                       coalesce(w.data->>'lat', w.data->'pulled'->>'lat')::double precision as ilat, coalesce(w.data->>'long', w.data->'pulled'->>'long')::double precision as ilong,
                       (select count(*) from decisions d where d.valid and d.entity_id = e.id) as strings
                from entities e join entity_equivalents q on q.entity_id = e.id and q.source = 'wikidata' and q.method = 'imported'
                     left join authority_records w on w.uri = q.uri
                where e.dataset = @dataset and e.class = 'Place' and e.merged_into is null and e.status <> 'confirmed' and e.label !~ '[,(\[]')
            select c.id, c.label, c.status, c.strings, c.item, c.descr, c.sitelinks, t.uri, t.data->>'parentString', coalesce(h.sitelinks, 0), h.uri,
                   exists (select 1 from entity_equivalents x where x.entity_id = c.id and x.uri = t.uri),
                   (select k.label from authority_records k where k.uri = t.data->>'placeType'),
                   c.ilat, c.ilong, (t.data->>'lat')::double precision, (t.data->>'long')::double precision
            from c cross join lateral (select t.uri, t.data from authority_records t where t.source = 'tgn' and t.normalised_labels @> array[lower(c.label)]
                                         and t.label = c.label and t.data->>'parentString' like @home offset 0) t
                 left join lateral (select x.uri, coalesce((x.data->>'sitelinks')::int, 0) as sitelinks from authority_records x
                                    where x.source = 'wikidata' and x.same_as @> array[t.uri] order by 2 desc limit 1) h on true
            order by c.label, c.id
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "home", "%" + homePlace + "%");
        cmd.CommandTimeout = 120;
        var list = new List<AwayRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new AwayRow(r.GetString(0), Str(r, 1) ?? "", r.GetString(2), Convert.ToInt32(r.GetInt64(3)), r.GetString(4), Str(r, 5), r.GetInt32(6), r.GetString(7), Str(r, 8) ?? "", r.GetInt32(9), Str(r, 10), r.GetBoolean(11), Str(r, 12))
            {
                ItemAt = r.IsDBNull(13) || r.IsDBNull(14) ? null : (r.GetDouble(13), r.GetDouble(14)),
                HomeAt = r.IsDBNull(15) || r.IsDBNull(16) ? null : (r.GetDouble(15), r.GetDouble(16)),
            });
        return list;
    }

    public async Task<IReadOnlyDictionary<string, string>> NotedAsync(string dataset, IReadOnlyList<string> prefixes, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select distinct on (target) target, text from notes where dataset = @dataset and text like any(@patterns) order by target, created_at desc");
        Add(cmd, "dataset", dataset); Add(cmd, "patterns", prefixes.Select(p => p.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%").ToArray());
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetString(0)] = r.GetString(1);
        return found;
    }

    // the accented letters a catalogue of Western names carries, each with the plain letter it is searched by (one for one, as
    // translate() wants); the assistant's list
    private const string FoldFrom = "\u00e1\u00e0\u00e2\u00e4\u00e3\u00e5\u0101\u0103\u0105\u00e7\u0107\u010d\u010f\u0111\u00e9\u00e8\u00ea\u00eb\u0113\u0117\u0119\u011b\u00ed\u00ec\u00ee\u00ef\u012b\u00f1\u0144\u0148\u00f3\u00f2\u00f4\u00f6\u00f5\u00f8\u014d\u0151\u0159\u0155\u015b\u0161\u015f\u0165\u0163\u00fa\u00f9\u00fb\u00fc\u016b\u016f\u0171\u00fd\u00ff\u017e\u017a\u017c\u0142";
    private const string FoldTo   = "aaaaaaaaacccddeeeeeeeeiiiiinnnoooooooorrsssttuuuuuuuyyzzzl";
    private static string Folded(string text)
    {
        var s = text.Trim().ToLowerInvariant().Replace(';', ',');
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s) { var i = FoldFrom.IndexOf(c); sb.Append(i >= 0 ? FoldTo[i] : c); }
        return sb.ToString();
    }

    private static string Like(string text) => "%" + text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    // a project's rows, in the order they are removed: what points at a thing goes before the thing
    private static readonly (string Table, string Where)[] ProjectTables =
    [
        ("record_decisions", "dataset = @d"),
        ("cited_elsewhere", "dataset = @d"),
        ("findings", "dataset = @d"),
        ("notes", "dataset = @d"),
        ("hyphenated_names", "dataset = @d"),
        ("overrides", "dataset = @d"),
        ("work_agents", "dataset = @d"),
        ("work_lookups", "dataset = @d"),
        ("family_advice", "dataset = @d"),
        ("desk_advice", "dataset = @d"),
        ("fit_advice", "dataset = @d"),
        ("published_as", "dataset = @d"),
        ("decisions", "source_string_id in (select id from source_strings where dataset = @d)"),
        ("string_examples", "string_id in (select id from source_strings where dataset = @d)"),
        ("source_string_parts", "parent_id in (select id from source_strings where dataset = @d) or part_id in (select id from source_strings where dataset = @d)"),
        ("occurrences", "dataset = @d"),
        ("source_strings", "dataset = @d"),
        ("records", "dataset = @d"),
        ("entity_equivalents", "entity_id in (select id from entities where dataset = @d)"),
        ("entities", "dataset = @d"),
        ("runs", "dataset = @d"),
        ("memberships", "dataset = @d"),
        ("projects", "dataset = @d"),
    ];

    public async Task<ProjectRemoval> RemoveProjectAsync(string dataset, bool remove, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dataset)) throw new ArgumentException("A project is named.", nameof(dataset));
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        async Task<long> Scalar(string sql)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx) { CommandTimeout = 0 };
            Add(cmd, "d", dataset);
            return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct) ?? 0L);
        }
        var holds = new List<(string, long)>();
        foreach (var (table, where) in ProjectTables) holds.Add((table, await Scalar($"select count(*) from {table} where {where}")));
        // another project's decisions on this one's entities, or its entities merged into this one's: they would be left pointing at nothing
        var others = await Scalar(
            """
            select (select count(*) from decisions x join source_strings s on s.id = x.source_string_id join entities e on e.id = x.entity_id where e.dataset = @d and s.dataset <> @d)
                 + (select count(*) from record_decisions x join entities e on e.id = x.entity_id where e.dataset = @d and x.dataset <> @d)
                 + (select count(*) from entities x join entities e on e.id = x.merged_into where e.dataset = @d and x.dataset <> @d)
                 + (select count(*) from published_as x join entities e on e.id = x.entity_id where e.dataset = @d and x.dataset <> @d)
            """);
        if (!remove || others > 0) return new ProjectRemoval(dataset, holds, others, false);
        foreach (var (table, where) in ProjectTables)
        {
            await using var cmd = new NpgsqlCommand($"delete from {table} where {where}", conn, tx) { CommandTimeout = 0 };
            Add(cmd, "d", dataset);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return new ProjectRemoval(dataset, holds, 0, true);
    }

    public async Task<IReadOnlyDictionary<long, string>> GetFitAdviceAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select string_id, advice::text from fit_advice where dataset = @d");
        Add(cmd, "d", dataset);
        var all = new Dictionary<long, string>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) all[r.GetInt64(0)] = r.GetString(1);
        return all;
    }

    public async Task PutFitAdviceAsync(string dataset, long stringId, string adviceJson, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "insert into fit_advice (dataset, string_id, advice, asked_at) values (@d, @s, @a::jsonb, now()) on conflict (dataset, string_id) do update set advice = excluded.advice, asked_at = excluded.asked_at");
        Add(cmd, "d", dataset); Add(cmd, "s", stringId); Add(cmd, "a", adviceJson);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyDictionary<long, IReadOnlyList<(string Title, string? Date)>>> RecordTitlesOfStringsAsync(string dataset, IReadOnlyCollection<long> stringIds, CancellationToken ct = default)
    {
        var all = new Dictionary<long, IReadOnlyList<(string Title, string? Date)>>();
        if (stringIds.Count == 0) return all;
        await using var cmd = _db.CreateCommand(
            """
            select distinct o.string_id, r.title, r.date from occurrences o
            join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
            where o.dataset = @d and o.string_id = any(@ids) and r.title is not null
            order by 1, 2
            """);
        Add(cmd, "d", dataset);
        cmd.Parameters.Add(new NpgsqlParameter("ids", NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Bigint) { Value = stringIds.ToArray() });
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var id = r.GetInt64(0);
            if (!all.TryGetValue(id, out var list)) all[id] = list = new List<(string, string?)>();
            ((List<(string, string?)>)list).Add((r.GetString(1), Str(r, 2)));
        }
        return all;
    }

    public async Task<IReadOnlyDictionary<string, string>> AuthorityDataAsync(IReadOnlyCollection<string> uris, CancellationToken ct = default)
    {
        var all = new Dictionary<string, string>(StringComparer.Ordinal);
        if (uris.Count == 0) return all;
        await using var cmd = _db.CreateCommand("select uri, data::text from authority_records where uri = any(@uris) and data is not null");
        cmd.Parameters.Add(new NpgsqlParameter("uris", NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Text) { Value = uris.ToArray() });
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) all[r.GetString(0)] = r.GetString(1);
        return all;
    }

    public async Task<string?> GetDeskAdviceAsync(string dataset, long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select advice::text from desk_advice where dataset = @d and string_id = @s");
        Add(cmd, "d", dataset); Add(cmd, "s", stringId);
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    public async Task PutDeskAdviceAsync(string dataset, long stringId, string adviceJson, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "insert into desk_advice (dataset, string_id, advice, asked_at) values (@d, @s, @a::jsonb, now()) on conflict (dataset, string_id) do update set advice = excluded.advice, asked_at = excluded.asked_at");
        Add(cmd, "d", dataset); Add(cmd, "s", stringId); Add(cmd, "a", adviceJson);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<string?> GetFamilyAdviceAsync(string dataset, string family, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select advice::text from family_advice where dataset = @d and family = @f");
        Add(cmd, "d", dataset); Add(cmd, "f", family);
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    public async Task<IReadOnlyList<(string Family, string AdviceJson)>> FamilyAdviceHoldingAsync(string dataset, string text, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select family, advice::text from family_advice where dataset = @d and position(@t in advice::text) > 0");
        Add(cmd, "d", dataset); Add(cmd, "t", "\"" + text + "\"");
        var list = new List<(string, string)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1)));
        return list;
    }

    public async Task PutFamilyAdviceAsync(string dataset, string family, string adviceJson, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "insert into family_advice (dataset, family, advice, asked_at) values (@d, @f, @a::jsonb, now()) on conflict (dataset, family) do update set advice = excluded.advice, asked_at = excluded.asked_at");
        Add(cmd, "d", dataset); Add(cmd, "f", family); Add(cmd, "a", adviceJson);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<(long Id, string Field, string Raw, int Records)>> StringsWithRecordsAsync(string dataset, IReadOnlyList<string> contexts, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id, s.context, s.raw, coalesce(n.records, 0)
            from source_strings s left join (select string_id, count(distinct (system, record_id)) records from occurrences where dataset = @dataset group by 1) n on n.string_id = s.id
            where s.dataset = @dataset and s.context = any(@contexts)
            """);
        cmd.CommandTimeout = 300;
        Add(cmd, "dataset", dataset); Add(cmd, "contexts", contexts.ToArray());
        var list = new List<(long, string, string, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetInt64(0), r.GetString(1), r.GetString(2), (int)r.GetInt64(3)));
        return list;
    }

    public async Task<IReadOnlyList<string>> StringTextsAsync(string dataset, IReadOnlyList<string> contexts, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select s.raw from source_strings s where s.dataset = @dataset and s.context = any(@contexts)");
        Add(cmd, "dataset", dataset); Add(cmd, "contexts", contexts.ToArray());
        var list = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(r.GetString(0));
        return list;
    }

    public async Task<IReadOnlyDictionary<long, int>> UnsettledWithRecordsAsync(string dataset, IReadOnlyList<string> fields, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id, count(distinct (o.system, o.record_id))
            from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method in ('queued', 'minted')
                 left join occurrences o on o.string_id = s.id
            where s.dataset = @dataset and s.context = any(@fields) group by s.id
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "fields", fields.ToArray());
        var found = new Dictionary<long, int>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetInt64(0)] = (int)r.GetInt64(1);
        return found;
    }

    public async Task<IReadOnlyList<(string Place, string? Chain, int Records)>> PlacesOfRecordsAsync(long stringId, string placeField, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select ps.raw, (select a.label || ', ' || (a.data->>'parentString')
                            from decisions d join entities e0 on e0.id = d.entity_id join entity_equivalents q on q.entity_id = coalesce(e0.merged_into, e0.id) and q.source = 'tgn'
                                 join authority_records a on a.uri = q.uri
                            where d.source_string_id = ps.id and d.valid and d.method not in ('queued', 'minted') and a.data->>'parentString' is not null limit 1),
                   count(distinct (o.system, o.record_id))
            from occurrences o join occurrences p on p.dataset = o.dataset and p.system = o.system and p.record_id = o.record_id and p.field = @field
                 join source_strings ps on ps.id = p.string_id
            where o.string_id = @id group by ps.id, ps.raw order by 3 desc limit 60
            """);
        Add(cmd, "id", stringId); Add(cmd, "field", placeField);
        var list = new List<(string, string?, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), Str(r, 1), (int)r.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyDictionary<long, (int First, int Last)>> YearsOfRecordsAsync(IReadOnlyList<long> stringIds, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select x.string_id, min(x.y), max(x.y) from (
                select o.string_id, substring(r.date from '(?:1[0-9]|20)[0-9]{2}')::int y
                from occurrences o join records r using (dataset, system, record_id) where o.string_id = any(@ids)) x
            where x.y is not null group by 1
            """);
        cmd.CommandTimeout = 300;
        Add(cmd, "ids", stringIds.ToArray());
        var found = new Dictionary<long, (int, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetInt64(0)] = (r.GetInt32(1), r.GetInt32(2));
        return found;
    }

    public async Task<IReadOnlyList<(long StringId, string Value, int Records)>> FieldOfRecordsAsync(IReadOnlyList<long> stringIds, string field, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select x.string_id, x.value, count(*) from (
                select distinct o.string_id, o.system, o.record_id,
                       coalesce((select string_agg(v, ' · ') from jsonb_array_elements_text(case when jsonb_typeof(r.fields->@f) = 'array' then r.fields->@f else '[]'::jsonb end) v), '') value
                from occurrences o join records r using (dataset, system, record_id) where o.string_id = any(@ids)) x
            group by 1, 2
            """);
        cmd.CommandTimeout = 300;
        Add(cmd, "ids", stringIds.ToArray()); Add(cmd, "f", field);
        var list = new List<(long, string, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetInt64(0), r.GetString(1), (int)r.GetInt64(2)));
        return list;
    }

    public async Task<IReadOnlyList<StringHit>> SearchStringsAsync(string dataset, string text, int limit = 30, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, d.method, d.entity_id,
                   (select count(*) from occurrences o where o.string_id = s.id)
            from source_strings s left join decisions d on d.source_string_id = s.id and d.valid
            -- an archive writes "Surname; Forename (dates)" where a library writes "Surname, Forename": one search finds both. And a
            -- string is found without its accents, and by its name said the other way round ("Cordoba" for "Córdoba", "Stephen Reiss"
            -- for "Reiss, Stephen (introduction by)": a user's run of 2026-12-01, where the entities beside them on the page were found
            -- and the strings were not). A match at the start of a word stands before one inside a word ("Erni" before "Modernism").
            where s.dataset = @dataset and translate(lower(replace(s.raw, ';', ',')), @from, @to) like any(@patterns)
            order by (lower(s.raw) = lower(@text)) desc, (translate(lower(replace(s.raw, ';', ',')), @from, @to) ~ @word) desc, length(s.raw), s.raw, s.context limit @limit
            """);
        var typed = Folded(text);
        // the name as typed, and turned round where it is two or three plain words ("stephen reiss" as "reiss, stephen")
        var patterns = new List<string> { Like(typed) };
        var words = typed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!typed.Contains(',') && words.Length is 2 or 3 && words.All(w => w.All(char.IsLetter))) patterns.Add(Like($"{words[^1]}, {string.Join(' ', words[..^1])}"));
        Add(cmd, "dataset", dataset); Add(cmd, "patterns", patterns.ToArray()); Add(cmd, "text", text); Add(cmd, "limit", limit);
        Add(cmd, "from", FoldFrom); Add(cmd, "to", FoldTo);
        Add(cmd, "word", @"\m" + System.Text.RegularExpressions.Regex.Replace(typed, @"[.*+?^${}()|\[\]\\]", m => "\\" + m.Value));
        var list = new List<StringHit>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new StringHit(ReadString(r), Str(r, 9), Str(r, 10), Convert.ToInt32(r.GetInt64(11))));
        return list;
    }

    public async Task<IReadOnlyList<LongerForm>> LongerFormsAsync(long stringId, int limit = 8, CancellationToken ct = default)
    {
        // whole words at the head or the tail, compared without "like" so that a "%" in a string is only a "%"
        await using var cmd = _db.CreateCommand(
            """
            select t.id, t.raw, (select count(*) from occurrences o where o.string_id = t.id) as records, d.entity_id, e.label
            from source_strings s
            join source_strings t on t.dataset = s.dataset and t.context = s.context and t.id <> s.id and length(t.raw) > length(s.raw) + 1
                 and (left(lower(t.raw), length(s.raw) + 1) = lower(s.raw) || ' '
                      -- at the tail, not after a comma: "St Ives, Huntingdon, Cambs." is St Ives, and "Huntingdon, Cambs." is its qualifier
                      or (right(lower(t.raw), length(s.raw) + 1) = ' ' || lower(s.raw) and substr(t.raw, length(t.raw) - length(s.raw) - 1, 1) <> ','))
            join decisions d on d.source_string_id = t.id and d.valid and d.method not in ('queued', 'minted') and d.entity_id is not null
            join entities e on e.id = d.entity_id
            where s.id = @id and length(s.raw) >= 4
            order by records desc, t.raw limit @limit
            """);
        Add(cmd, "id", stringId); Add(cmd, "limit", limit);
        var list = new List<LongerForm>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new LongerForm(r.GetInt64(0), r.GetString(1), Convert.ToInt32(r.GetInt64(2)), r.GetString(3), Str(r, 4)));
        return list;
    }

    public async Task<IReadOnlyDictionary<string, Standing>> StandingOnAsync(string dataset, IReadOnlyCollection<string> uris, CancellationToken ct = default)
    {
        var found = new Dictionary<string, Standing>(StringComparer.Ordinal);
        if (uris.Count == 0) return found;
        await using var cmd = _db.CreateCommand(
            """
            select q.uri, e.id, e.label, count(distinct d.source_string_id), count(distinct (o.system, o.record_id))
            from entity_equivalents q join entities e on e.id = q.entity_id and e.dataset = @dataset
            join decisions d on d.entity_id = e.id and d.valid and d.method not in ('queued', 'minted')
            left join occurrences o on o.string_id = d.source_string_id
            where q.uri = any(@uris) group by q.uri, e.id, e.label order by 5
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "uris", uris.ToArray());
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetString(0)] = new Standing(r.GetString(1), Str(r, 2), Convert.ToInt32(r.GetInt64(3)), Convert.ToInt32(r.GetInt64(4))); // the most used last, and kept
        return found;
    }

    /// <summary>TGN's chain of parents without the continent and the world; any other description as it is.</summary>
    private static string? About(string? text) =>
        text is null ? null : string.Join(", ", text.Split(',').Select(x => x.Trim()).Where(x => x is not ("Europe" or "World" or "North and Central America" or "Asia" or "Africa" or "South America" or "Oceania" or "")));

    // ---- decisions for one record -------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<(string System, string RecordId, string Field, IReadOnlyList<string> Values)>> RecordsOfStringWithAsync(long stringId, string field, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select o.system, o.record_id, o.field, coalesce((select array_agg(v) from jsonb_array_elements_text(case when jsonb_typeof(r.fields->@f) = 'array' then r.fields->@f else '[]'::jsonb end) v), '{}'::text[]) " +
            "from occurrences o join records r using (dataset, system, record_id) where o.string_id = @id order by o.record_id");
        Add(cmd, "id", stringId); Add(cmd, "f", field);
        var list = new List<(string, string, string, IReadOnlyList<string>)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1), r.GetString(2), r.GetFieldValue<string[]>(3)));
        return list;
    }

    public async Task<IReadOnlyList<(string System, string RecordId, string Field)>> RecordsOfStringAsync(long stringId, string? byField = null, string? value = null, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(byField is null
            ? "select o.system, o.record_id, o.field from occurrences o where o.string_id = @id order by o.record_id"
            : "select o.system, o.record_id, o.field from occurrences o join records r using (dataset, system, record_id) where o.string_id = @id " +
              "and (select string_agg(v, ' · ') from jsonb_array_elements_text(case when jsonb_typeof(r.fields->@by) = 'array' then r.fields->@by else '[]'::jsonb end) v) = @value order by o.record_id");
        Add(cmd, "id", stringId);
        if (byField is not null) { Add(cmd, "by", byField); Add(cmd, "value", value ?? ""); }
        var list = new List<(string, string, string)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1), r.GetString(2)));
        return list;
    }

    public async Task PutRecordDecisionAsync(string dataset, string system, string recordId, string field, string normalised, string? entityId, string method, string? evidenceJson, string? reviewer, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        long? superseded;
        await using (var cmd = new NpgsqlCommand("update record_decisions set valid = false, closed_at = @now, closed_why = 'superseded' where dataset = @dataset and system = @system and record_id = @record and field = @field and normalised = @normalised and valid returning id", conn, tx))
        {
            Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "dataset", dataset); Add(cmd, "system", system); Add(cmd, "record", recordId); Add(cmd, "field", field); Add(cmd, "normalised", normalised);
            superseded = (long?)await cmd.ExecuteScalarAsync(ct);
        }
        await using (var cmd = new NpgsqlCommand(
            "insert into record_decisions (dataset, system, record_id, field, normalised, entity_id, method, evidence, reviewer, decided_at, valid, supersedes) " +
            "values (@dataset, @system, @record, @field, @normalised, @entity, @method, @evidence, @reviewer, @now, true, @supersedes)", conn, tx))
        {
            Add(cmd, "dataset", dataset); Add(cmd, "system", system); Add(cmd, "record", recordId); Add(cmd, "field", field); Add(cmd, "normalised", normalised); Add(cmd, "entity", entityId);
            Add(cmd, "method", method); AddJson(cmd, "evidence", evidenceJson); Add(cmd, "reviewer", reviewer); Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "supersedes", superseded);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<EntityRecord>> RecordDecisionsForEntityAsync(string entityId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select d.id, d.system, d.record_id, d.field, s.id, s.raw, d.reviewer, d.decided_at
            from record_decisions d
                 left join lateral (select s.id, s.raw from occurrences o join source_strings s on s.id = o.string_id
                                    where o.dataset = d.dataset and o.system = d.system and o.record_id = d.record_id and o.field = d.field and s.normalised = d.normalised limit 1) s on true
            where d.valid and d.entity_id = @id order by s.raw, d.record_id
            """);
        Add(cmd, "id", entityId);
        var list = new List<EntityRecord>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new EntityRecord(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.IsDBNull(4) ? null : r.GetInt64(4), Str(r, 5), Str(r, 6), r.GetFieldValue<DateTimeOffset>(7)));
        return list;
    }

    public async Task<PublishedMatch> MatchPublishedAsync(string dataset, string fromDataset, CancellationToken ct = default)
    {
        if (dataset == fromDataset) throw new ArgumentException("A project is not matched to itself.");
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        // identifiers that are a source's, not another project's or a cluster of everything: VIAF and LUX join namesakes too readily to
        // say two entities are one thing by themselves, but they are what many imported entities have, so they count
        const string pairs =
            """
            create temp table published_pairs on commit drop as
            with x as (select d.entity_id as x, s.context, s.normalised from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.entity_id is not null where s.dataset = @dataset),
                 p as (select coalesce(m.merged_into, d.entity_id) as p, s.context, s.normalised
                       from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.entity_id is not null
                       join entities m on m.id = d.entity_id where s.dataset = @from),
                 shared as (select x.x, p.p, count(*)::int as n from x join p on p.context = x.context and p.normalised = x.normalised group by 1, 2)
            select sh.x, sh.p, sh.n,
                   exists (select 1 from entity_equivalents a join entity_equivalents b on b.uri = a.uri where a.entity_id = sh.x and b.entity_id = sh.p) as same_id,
                   exists (select 1 from entity_equivalents a where a.entity_id = sh.x) as x_ids,
                   exists (select 1 from entity_equivalents b where b.entity_id = sh.p) as p_ids
            from shared sh join entities ex on ex.id = sh.x join entities ep on ep.id = sh.p
            where ex.merged_into is null and ep.merged_into is null and ex.class = ep.class
            """;
        await using (var cmd = new NpgsqlCommand(pairs, conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("dataset", dataset); cmd.Parameters.AddWithValue("from", fromDataset);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        const string write =
            """
            delete from published_as where dataset = @dataset;
            with ok as (select *, case when same_id then 'identifier' else 'strings' end as how from published_pairs where same_id or not x_ids or not p_ids),
                 best as (select *, row_number() over (partition by p order by same_id desc, n desc, x) as rp,
                                    row_number() over (partition by x order by same_id desc, n desc, p) as rx from ok)
            insert into published_as (entity_id, dataset, uri, from_dataset, how, shared_strings)
            select x, @dataset, p, @from, how, n from best where rp = 1 and rx = 1;
            """;
        await using (var cmd = new NpgsqlCommand(write, conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("dataset", dataset); cmd.Parameters.AddWithValue("from", fromDataset);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        const string count =
            """
            select (select count(*) from published_as where dataset = @dataset and how = 'identifier'),
                   (select count(*) from published_as where dataset = @dataset and how = 'strings'),
                   (select count(distinct (x, p)) from published_pairs where not same_id and x_ids and p_ids),
                   (select count(*) from entities e where e.dataset = @dataset and e.merged_into is null
                      and exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
                      and not exists (select 1 from published_as a where a.entity_id = e.id)),
                   (select count(*) from entities e where e.dataset = @from and e.merged_into is null
                      and exists (select 1 from decisions d where d.entity_id = e.id and d.valid)
                      and not exists (select 1 from published_as a where a.dataset = @dataset and a.uri = e.id))
            """;
        PublishedMatch result;
        await using (var cmd = new NpgsqlCommand(count, conn, tx) { CommandTimeout = 0 })
        {
            cmd.Parameters.AddWithValue("dataset", dataset); cmd.Parameters.AddWithValue("from", fromDataset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            result = new PublishedMatch(Convert.ToInt32(r.GetInt64(0)), Convert.ToInt32(r.GetInt64(1)), Convert.ToInt32(r.GetInt64(2)), Convert.ToInt32(r.GetInt64(3)), Convert.ToInt32(r.GetInt64(4)));
        }
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<PublishedAs?> PublishedAsAsync(string entityId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select uri, from_dataset, how, shared_strings from published_as where entity_id = @id");
        Add(cmd, "id", entityId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? new PublishedAs(r.GetString(0), r.GetString(1), r.GetString(2), r.GetInt32(3)) : null;
    }

    public async Task<IReadOnlyList<long>> StringsWithRecordDecisionsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select distinct s.id
            from record_decisions d join occurrences o on o.dataset = d.dataset and o.system = d.system and o.record_id = d.record_id and o.field = d.field
                 join source_strings s on s.id = o.string_id and s.normalised = d.normalised
            where d.dataset = @dataset and d.valid order by 1
            """);
        Add(cmd, "dataset", dataset);
        var list = new List<long>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(r.GetInt64(0));
        return list;
    }

    public async Task<IReadOnlyList<RecordDecision>> RecordDecisionsForStringAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select d.id, d.system, d.record_id, d.field, coalesce(m.merged_into, d.entity_id), e.label, d.reviewer, d.decided_at
            from occurrences o join source_strings s on s.id = o.string_id
                 join record_decisions d on d.dataset = o.dataset and d.system = o.system and d.record_id = o.record_id and d.field = o.field and d.normalised = s.normalised and d.valid
                 left join entities m on m.id = d.entity_id
                 left join entities e on e.id = coalesce(m.merged_into, d.entity_id)
            where o.string_id = @id order by d.record_id
            """);
        Add(cmd, "id", stringId);
        var list = new List<RecordDecision>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new RecordDecision(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), Str(r, 4), Str(r, 5), Str(r, 6), r.GetFieldValue<DateTimeOffset>(7)));
        return list;
    }

    public async Task<IReadOnlyList<Reconciliation.PersonDecidedOnNamed>> PersonDecidedOnNamedAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select distinct s.id, s.raw, s.context, d.entity_id, e.label, d.reviewer, d.decided_at, wa.agent_uri, coalesce(ar.label, wa.agent_label), rc.title, wa.work_title,
                   case when jsonb_typeof(ar.data->'sources') = 'array' then array(select jsonb_array_elements_text(ar.data->'sources')) else '{}'::text[] end
            from decisions d join source_strings s on s.id = d.source_string_id and s.dataset = @dataset
                 join occurrences o on o.string_id = s.id and o.dataset = s.dataset
                 join work_agents wa on wa.dataset = o.dataset and wa.system = o.system and wa.record_id = o.record_id
                 join records rc on rc.dataset = wa.dataset and rc.system = wa.system and rc.record_id = wa.record_id
                 join entity_equivalents q on q.entity_id = d.entity_id and q.uri = wa.agent_uri
                 left join authority_records ar on ar.uri = wa.agent_uri
                 left join entities e on e.id = d.entity_id
            where d.valid and d.method = @method
            order by 7 desc, 1
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "method", DecisionMethod.Human);
        var list = new List<Reconciliation.PersonDecidedOnNamed>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), Str(r, 4), Str(r, 5), r.GetFieldValue<DateTimeOffset>(6), r.GetString(7), Str(r, 8), Str(r, 9), Str(r, 10), r.GetFieldValue<string[]>(11)));
        return list;
    }

    public async Task<IReadOnlyList<Reconciliation.RuleDecided>> DecidedByMethodAsync(string dataset, string method, long? stringId = null, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id, s.raw, s.context, d.entity_id, e.label, null::bigint, null::text, null::text, d.evidence::text, d.decided_at
            from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method = @method
                 left join entities e on e.id = d.entity_id
            where s.dataset = @dataset and (@string is null or s.id = @string)
            union all
            select distinct s.id, s.raw, s.context, coalesce(m.merged_into, d.entity_id), e.label, d.id, d.system, d.record_id, d.evidence::text, d.decided_at
            from record_decisions d join occurrences o on o.dataset = d.dataset and o.system = d.system and o.record_id = d.record_id and o.field = d.field
                 join source_strings s on s.id = o.string_id and s.normalised = d.normalised
                 left join entities m on m.id = d.entity_id
                 left join entities e on e.id = coalesce(m.merged_into, d.entity_id)
            where d.dataset = @dataset and d.valid and d.method = @method and (@string is null or s.id = @string)
            order by 10 desc, 1
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "method", method);
        cmd.Parameters.Add(new NpgsqlParameter("string", NpgsqlTypes.NpgsqlDbType.Bigint) { Value = (object?)stringId ?? DBNull.Value });
        var list = new List<Reconciliation.RuleDecided>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), Str(r, 4), r.IsDBNull(5) ? null : r.GetInt64(5), Str(r, 6), Str(r, 7), Str(r, 8), r.GetFieldValue<DateTimeOffset>(9)));
        return list;
    }

    public async Task<bool> RevertRecordDecisionAsync(string dataset, long id, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("update record_decisions set valid = false, closed_at = @now, closed_why = 'undone' where id = @id and dataset = @dataset and valid");
        Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "id", id); Add(cmd, "dataset", dataset);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<IReadOnlyList<(string Id, string Label, int Records)>> LabelsNearAsync(string dataset, string text, IReadOnlyCollection<EntityClass> classes, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select e.id, e.label, (select count(*) from decisions d join occurrences o on o.string_id = d.source_string_id where d.valid and d.entity_id = e.id)::int
            from entities e
            where e.dataset = @dataset and e.merged_into is null and e.status <> 'provisional' and e.class = any(@classes) and e.label is not null
              and lower(left(e.label, 2)) = lower(left(@text, 2)) and length(e.label) between length(@text) - 1 and length(@text) + 1 and lower(e.label) <> lower(@text)
            limit 400
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "text", text); Add(cmd, "classes", classes.Select(c => c.ToString()).ToArray());
        var list = new List<(string, string, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), r.GetString(1), r.GetInt32(2)));
        return list;
    }

    public async Task<IReadOnlyList<ParkedString>> ParkedStringsAsync(string dataset, int limit = 500, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select s.id, s.context, s.raw, d.method, s.skipped_at, (select count(*) from occurrences o where o.string_id = s.id)::int, n.text, n.author
            from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method in ('queued', 'minted')
                 left join lateral (select x.text, x.author from notes x where x.dataset = s.dataset and x.target = 'string:' || s.id order by x.created_at desc, x.id desc limit 1) n on true
            where s.dataset = @dataset and s.skipped_at is not null
            order by s.skipped_at desc limit @limit
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "limit", limit);
        var list = new List<ParkedString>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new ParkedString(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetFieldValue<DateTimeOffset>(4), r.GetInt32(5), Str(r, 6), Str(r, 7)));
        return list;
    }

    // ---- findings ---------------------------------------------------------------------------------------------------

    public async Task<int> RaiseFindingsForStringAsync(long stringId, string kind, string? value, string? suggestion, string? why, string? raisedBy, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            insert into findings (dataset, system, record_id, field, value, kind, suggestion, why, string_id, raised_by)
            select o.dataset, o.system, o.record_id, o.field, @value, @kind, @suggestion, @why, o.string_id, @by
            from occurrences o
            where o.string_id = @string
              -- a name with a record of its own (an archive's authority record, whose title is the name) is wrong there, not in
              -- every file that refers to it: one slip in "Birley; Sir; Robert (1903-1922)" was listed eleven times (2026-11-29)
              and (not exists (select 1 from occurrences o2 join records r2 on r2.dataset = o2.dataset and r2.system = o2.system and r2.record_id = o2.record_id
                               where o2.string_id = @string and r2.title = @value)
                   or exists (select 1 from records r where r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id and r.title = @value))
              and not exists (select 1 from findings f where f.dataset = o.dataset and f.system = o.system and f.record_id = o.record_id
                                and f.string_id = o.string_id and f.kind = @kind and f.status in ('open', 'sent'))
            """);
        Add(cmd, "string", stringId); Add(cmd, "kind", kind); Add(cmd, "value", value); Add(cmd, "suggestion", suggestion); Add(cmd, "why", why); Add(cmd, "by", raisedBy);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> RemoveOpenFindingsForStringAsync(long stringId, string kind, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("delete from findings where string_id = @string and kind = @kind and status = 'open'");
        Add(cmd, "string", stringId); Add(cmd, "kind", kind);
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private const string FindingColumns = "f.id, f.dataset, f.system, f.record_id, f.field, f.value, f.kind, f.suggestion, f.why, f.string_id, f.raised_by, f.raised_at, f.status, f.status_by, f.status_at, f.note";

    private static Finding ReadFinding(NpgsqlDataReader r, bool withRecord) => new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), Str(r, 4), Str(r, 5), r.GetString(6), Str(r, 7), Str(r, 8),
        r.IsDBNull(9) ? null : r.GetInt64(9), Str(r, 10), r.GetFieldValue<DateTimeOffset>(11), r.GetString(12), Str(r, 13), r.IsDBNull(14) ? null : r.GetFieldValue<DateTimeOffset>(14), Str(r, 15),
        withRecord ? Str(r, 16) : null, withRecord ? Str(r, 17) : null);

    public async Task<IReadOnlyList<Finding>> FindingsForStringAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"""
            select distinct on (f.kind, coalesce(f.suggestion, ''), f.status) {FindingColumns}
            from findings f where f.string_id = @id and f.status in ('open', 'sent')
            order by f.kind, coalesce(f.suggestion, ''), f.status, f.raised_at desc
            """);
        Add(cmd, "id", stringId);
        var list = new List<Finding>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadFinding(r, false));
        return list;
    }

    public async Task<IReadOnlyList<Finding>> FindingsAsync(string dataset, string? status = null, int limit = 500, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"""
            select {FindingColumns}, r.title, r.date
            from findings f left join records r on r.dataset = f.dataset and r.system = f.system and r.record_id = f.record_id
            where f.dataset = @dataset and (@status::text is null or f.status = @status)
            order by max(f.raised_at) over (partition by f.system, f.record_id) desc, f.system, f.record_id, f.id
            limit @limit
            """);
        Add(cmd, "dataset", dataset); cmd.Parameters.Add(new NpgsqlParameter("status", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)status ?? DBNull.Value }); Add(cmd, "limit", limit);
        var list = new List<Finding>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(ReadFinding(r, true));
        return list;
    }

    public async Task<IReadOnlyDictionary<string, int>> FindingCountsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select status, count(*)::int from findings where dataset = @dataset group by status");
        Add(cmd, "dataset", dataset);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) counts[r.GetString(0)] = r.GetInt32(1);
        return counts;
    }

    public async Task<bool> SetFindingStatusAsync(string dataset, long id, string status, string? by, string? note = null, CancellationToken ct = default)
    {
        if (!Finding.Statuses.Contains(status)) throw new ArgumentException($"No such status: {status}.");
        await using var cmd = _db.CreateCommand("update findings set status = @status, status_by = @by, status_at = @now, note = coalesce(@note, note) where id = @id and dataset = @dataset");
        Add(cmd, "status", status); Add(cmd, "by", by); Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "id", id); Add(cmd, "dataset", dataset);
        cmd.Parameters.Add(new NpgsqlParameter("note", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)note ?? DBNull.Value });
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<IReadOnlyList<Finding>> SendOpenFindingsAsync(string dataset, string? by, CancellationToken ct = default)
    {
        var open = await FindingsAsync(dataset, Finding.Open, int.MaxValue, ct);
        if (open.Count == 0) return open;
        await using var cmd = _db.CreateCommand("update findings set status = 'sent', status_by = @by, status_at = @now where dataset = @dataset and id = any(@ids) and status = 'open'");
        Add(cmd, "by", by); Add(cmd, "now", DateTimeOffset.UtcNow); Add(cmd, "dataset", dataset); Add(cmd, "ids", open.Select(f => f.Id).ToArray());
        await cmd.ExecuteNonQueryAsync(ct);
        return open;
    }

    public async Task<IReadOnlyList<(string Offered, string Held, string Item)>> JoinedThroughWikidataAsync(IReadOnlyCollection<string> held, IReadOnlyCollection<string> offered, CancellationToken ct = default)
    {
        var found = new List<(string, string, string)>();
        if (held.Count == 0 || offered.Count == 0) return found;
        // each record looked up on its own through the index of what items name (lateral, offset 0), as the sitelinks beside it are
        await using var cmd = _db.CreateCommand(
            """
            select u.uri, h.uri, w.uri from unnest(@offered) as u(uri)
            cross join lateral (select a.uri, a.same_as from authority_records a where a.source = 'wikidata' and a.same_as @> array[u.uri] offset 0) w
            join unnest(@held) as h(uri) on w.same_as @> array[h.uri]
            order by 1, 2, 3
            """);
        Add(cmd, "offered", offered.Distinct(StringComparer.Ordinal).ToArray()); Add(cmd, "held", held.Distinct(StringComparer.Ordinal).ToArray());
        cmd.CommandTimeout = 120;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found.Add((r.GetString(0), r.GetString(1), r.GetString(2)));
        return found;
    }

    public async Task<IReadOnlyDictionary<string, int>> SitelinksOfAsync(IReadOnlyCollection<string> uris, CancellationToken ct = default)
    {
        var found = new Dictionary<string, int>(StringComparer.Ordinal);
        if (uris.Count == 0) return found;
        // each record looked up on its own through the index of what items name (lateral, offset 0), as the checks beside it do
        await using var cmd = _db.CreateCommand(
            """
            select u.uri, w.sitelinks from unnest(@uris) as u(uri)
            cross join lateral (select max(coalesce((a.data->>'sitelinks')::int, 0)) as sitelinks from authority_records a
                                where a.source = 'wikidata' and a.same_as @> array[u.uri] offset 0) w
            where w.sitelinks > 0
            """);
        Add(cmd, "uris", uris.Distinct(StringComparer.Ordinal).ToArray());
        cmd.CommandTimeout = 120;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) found[r.GetString(0)] = r.GetInt32(1);
        return found;
    }

    public async Task<IReadOnlyList<ThinPlaceRow>> ThinPlacesAsync(string dataset, string dismissedPrefix, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select e.id, e.label, e.normalised_labels,
                   coalesce((select array_agg(distinct q.source order by q.source) from entity_equivalents q where q.entity_id = e.id), '{}'),
                   (select count(*) from decisions d where d.entity_id = e.id and d.valid)::int
            from entities e
            where e.dataset = @dataset and e.class = 'Place' and e.merged_into is null and e.status in ('aligned', 'confirmed')
              and not exists (select 1 from entity_equivalents q where q.entity_id = e.id and q.source in ('tgn', 'wikidata'))
              and not exists (select 1 from notes n where n.dataset = @dataset and n.target = e.id and n.text like @prefix)
            order by 5 desc, e.label
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "prefix", dismissedPrefix.Replace("%", "\\%").Replace("_", "\\_") + "%");
        var list = new List<ThinPlaceRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new ThinPlaceRow(r.GetString(0), Str(r, 1), r.GetFieldValue<string[]>(2), r.GetFieldValue<string[]>(3), r.GetInt32(4)));
        return list;
    }

    public async Task<IReadOnlyList<NotNameEntity>> NotNameEntitiesAsync(string dataset, string pattern, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select e.id, e.label, e.class, array_agg(s.id order by s.id), array_agg(s.raw order by s.id),
                   coalesce(sum((select count(*) from occurrences o where o.string_id = s.id)), 0)::int, count(*) filter (where d.method = 'queued')::int
            from entities e join decisions d on d.entity_id = e.id and d.valid join source_strings s on s.id = d.source_string_id
            where e.dataset = @dataset and e.merged_into is null and e.status = 'provisional'
              -- a person, a body or a place only: among concepts a number is a date subdivision of a heading ("1837-1901"), rightly an entity
              and e.class in ('Person', 'Group', 'Place')
              and not exists (select 1 from entity_equivalents q where q.entity_id = e.id)
            group by e.id, e.label, e.class
            having bool_and(s.raw ~* @pattern)
            order by 6 desc, e.label
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "pattern", pattern);
        cmd.CommandTimeout = 120;
        var list = new List<NotNameEntity>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new NotNameEntity(r.GetString(0), Str(r, 1), r.GetString(2), r.GetFieldValue<long[]>(3), r.GetFieldValue<string[]>(4), r.GetInt32(5), r.GetInt32(6)));
        return list;
    }

    public async Task<IReadOnlyList<string>> RecordFieldValuesAsync(long stringId, string field, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select distinct v from occurrences o
            join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
            cross join lateral jsonb_array_elements_text(case when jsonb_typeof(r.fields->@field) = 'array' then r.fields->@field else '[]'::jsonb end) v
            where o.string_id = @id order by v
            """);
        Add(cmd, "id", stringId); Add(cmd, "field", field);
        var list = new List<string>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(r.GetString(0));
        return list;
    }

    public async Task<(int First, int Last, int Latest)?> RecordYearsAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select min(y), max(y), max(latest) from (
                select substring(r.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int as y,
                       (select max(m[1]::int) from regexp_matches(r.date, '(1[4-9][0-9]{2}|20[0-2][0-9])', 'g') m) as latest
                from occurrences o join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
                where o.string_id = @id) x
            """);
        Add(cmd, "id", stringId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) && !r.IsDBNull(0) ? (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)) : null;
    }

    public async Task<IReadOnlyList<NamesakePerson>> NamesakePeopleAsync(string dataset, string rightPrefix, CancellationToken ct = default, string? only = null, IReadOnlyCollection<string>? actorContexts = null)
    {
        // counted before it was built (2026-11-27, reports/i1.sql): 56 persons with a birth after the first record, 105 with one fewer
        // than fifteen years before it. A birth of exactly 2000 written "2000-" is a source's "twentieth century" read as a year (the
        // Library of Congress and Wikidata both; some twenty of the 105) and is not counted against the entity.
        await using var cmd = _db.CreateCommand(
            $$"""
            with st as (
                select d.entity_id as eid, s.id as sid, s.raw, (@actors::text[] is null or s.context = any(@actors)) as actor
                from source_strings s join decisions d on d.source_string_id = s.id and d.valid
                join entities e on e.id = d.entity_id and e.class = 'Person' and e.merged_into is null
                where s.dataset = @dataset and (@only::text is null or d.entity_id = @only)
            ), ry as (
                select st.eid, min(case when st.actor then substring(r.date from '(1[4-9][0-9]{2}|20[0-2][0-9])')::int
                                        else (select max(m[1]::int) from regexp_matches(r.date, '(1[4-9][0-9]{2}|20[0-2][0-9])', 'g') m) end) as y
                from st join occurrences o on o.string_id = st.sid
                join records r on r.dataset = o.dataset and r.system = o.system and r.record_id = o.record_id
                group by st.eid
            ), ids as (
                select q.entity_id as eid, q.uri, q.source, ar.label,
                       -- a birth its source states (both edges, a year or so apart), not a window an active date was widened to
                       case when ar.lifespan_text ~ '^2000-?$' or ar.begin_latest is null or ar.begin_latest - ar.begin_earliest > interval '800 days' then null
                            else extract(year from ar.begin_earliest)::int end as b
                from entity_equivalents q left join authority_records ar on ar.uri = q.uri
                where q.entity_id in (select eid from ry where y is not null)
            )
            select e.id, e.label, ry.y,
                   (select array_agg(st.sid order by st.raw) from st where st.eid = e.id),
                   (select array_agg(st.raw order by st.raw) from st where st.eid = e.id),
                   array_agg(ids.uri order by ids.source, ids.uri), array_agg(ids.source order by ids.source, ids.uri),
                   array_agg(coalesce(ids.label, '') order by ids.source, ids.uri), array_agg(coalesce(ids.b, -1) order by ids.source, ids.uri)
            from ry join ids on ids.eid = ry.eid join entities e on e.id = ry.eid
            where not exists (select 1 from notes n where n.dataset = @dataset and n.target = e.id and n.text like @prefix || '%' escape '\')
            group by e.id, e.label, ry.y
            having max(ids.b) > ry.y - {{NamesakePerson.YearsBefore}}
            order by max(ids.b) - ry.y desc, e.label
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "prefix", rightPrefix.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_"));
        cmd.Parameters.Add(new NpgsqlParameter("only", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)only ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("actors", NpgsqlTypes.NpgsqlDbType.Array | NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)actorContexts?.ToArray() ?? DBNull.Value });
        var list = new List<NamesakePerson>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var uris = r.GetFieldValue<string[]>(5); var sources = r.GetFieldValue<string[]>(6); var labels = r.GetFieldValue<string[]>(7); var born = r.GetFieldValue<int[]>(8);
            // the birth a heading itself carries is believed before its source's date field; a row none of whose identifiers is then too late is not listed
            var person = new NamesakePerson(r.GetString(0), Str(r, 1), r.GetInt32(2), r.GetFieldValue<long[]>(3), r.GetFieldValue<string[]>(4),
                uris.Select((u, i) => new NamesakeIdentifier(u, sources[i], labels[i].Length == 0 ? null : labels[i], NamesakePerson.BirthInHeading(labels[i]) ?? (born[i] < 0 ? null : born[i]))).ToList());
            if (person.Identifiers.Any(person.BornTooLate)) list.Add(person);
        }
        return list;
    }

    public async Task<IReadOnlyList<LoneJoinRow>> LoneJoinsAsync(string dataset, string rightPrefix, CancellationToken ct = default, string? only = null)
    {
        // counted before it was built (2026-12-14): 3,446 strings of one project decided on LoC's one record joined to ULAN's dated
        // one and 139 the other way; 37 of the 139 written with a role, and 27 of the 139 refused by the rule as changed that day
        await using var cmd = _db.CreateCommand(
            """
            -- the decisions that could hold such a join are found by their evidence as text first: expanding every decision's
            -- groups and members to look took 20 s on a project of 90,000 decisions, this 1.5 s (timed 2026-12-14)
            with c as materialized (
                select s.id, s.raw, d.entity_id, d.evidence
                from decisions d join source_strings s on s.id = d.source_string_id
                where d.valid and s.dataset = @dataset and d.entity_id is not null and (@only::text is null or d.entity_id = @only)
                  and d.evidence::text like '%' || @phrase || '%'
                  and (s.raw ~ @role or d.evidence::text like '%dates not comparable%')
            )
            select distinct c.id, c.raw, c.entity_id, e.label, m->>'uri', m->>'source', m->>'label', o.o->>'uri', o.o->>'source', o.o->>'label'
            from c
            join entities e on e.id = c.entity_id and e.merged_into is null
            cross join lateral jsonb_array_elements(c.evidence->'groups') g
            cross join lateral jsonb_array_elements(g->'members') m
            join entity_equivalents q on q.entity_id = c.entity_id and q.uri = m->>'uri'
            left join lateral (select o from jsonb_array_elements(g->'members') o
                               where o->>'source' = (regexp_match(m->>'reason', @phrase || '(\w+) dates'))[1] limit 1) o on true
            where m->>'reason' like '%' || @phrase || '%'
              and (c.raw ~ @role or m->>'reason' like '%dates not comparable%')
              and not exists (select 1 from notes n where n.dataset = @dataset and n.target = e.id and n.text like @prefix || '%' escape '\')
            order by 4, 3, 2
            """);
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "prefix", rightPrefix.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_"));
        Add(cmd, "phrase", LinkedArtNet.Alignment.Reconciliation.Reconciler.LoneJoinPhrase); Add(cmd, "role", LinkedArtNet.Alignment.Reconciliation.Reconciler.WrittenRolePattern);
        cmd.Parameters.Add(new NpgsqlParameter("only", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)only ?? DBNull.Value });
        var list = new List<LoneJoinRow>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new LoneJoinRow(r.GetInt64(0), r.GetString(1), r.GetString(2), Str(r, 3), r.GetString(4), r.GetString(5), Str(r, 6), Str(r, 7), Str(r, 8), Str(r, 9)));
        return list;
    }

    public async Task<IReadOnlyList<PossibleDuplicate>> PossibleDuplicatesAsync(string dataset, string twoThingsPrefix, CancellationToken ct = default)
    {
        // counted before it was built (2026-11-20, reports/q-dup1.sql): 74 pairs linked by their records, 76 of one label and class,
        // 4 of one label across classes. The records on each are counted for the pairs only: counted for every entity it took 26 s
        await using var cmd = _db.CreateCommand(
            """
            with live as materialized (
                select e.id, e.class, e.label, lower(regexp_replace(coalesce(e.label, ''), '[^[:alnum:]]', '', 'g')) as k
                from entities e where e.dataset = @dataset and e.merged_into is null
                  and ((e.status in ('aligned', 'confirmed') and exists (select 1 from entity_equivalents q where q.entity_id = e.id))
                    -- or the project's OWN: no identifier, and a string decided as it (the owner, 2026-12-22: a plain project's own
                    -- people made twice are where it most needs this check). Not the entity a waiting string stands on: counted
                    -- first, those are 2,750 pairs of one label on the large project, and these 54.
                    or exists (select 1 from decisions d where d.entity_id = e.id and d.valid and d.method <> 'queued'))),
            a as (select distinct least(q1.entity_id, q2.entity_id) as x, greatest(q1.entity_id, q2.entity_id) as y
                  from live l1 join entity_equivalents q1 on q1.entity_id = l1.id join authority_records r on r.uri = q1.uri
                  cross join lateral unnest(r.same_as) as sa(u) join entity_equivalents q2 on q2.uri = sa.u join live l2 on l2.id = q2.entity_id where q1.entity_id <> q2.entity_id),
            b as (select l1.id as x, l2.id as y from live l1 join live l2 on l2.k = l1.k and l1.id < l2.id where length(l1.k) >= 4),
            p as (select x, y, bool_or(linked) as linked, bool_or(not linked) as same_label
                  from (select x, y, true as linked from a union all select x, y, false from b) u group by x, y),
            n as (select e.id, (select count(distinct (o.system, o.record_id)) from decisions d join occurrences o on o.string_id = d.source_string_id
                                where d.entity_id = e.id and d.valid and d.method not in ('queued', 'minted')) as records,
                         -- what tells it from its pair: where TGN puts a place, or else what a source says the thing is, or its heading
                         coalesce((select r.data->>'parentString' from entity_equivalents q join authority_records r on r.uri = q.uri where q.entity_id = e.id and q.source = 'tgn' and r.data ? 'parentString' limit 1),
                                  (select coalesce(r.data->>'description', r.data->'pulled'->>'description') from entity_equivalents q join authority_records r on r.uri = q.uri
                                    where q.entity_id = e.id and q.source = 'wikidata' and coalesce(r.data->>'description', r.data->'pulled'->>'description') is not null limit 1),
                                  (select r.source || ': ' || r.label from entity_equivalents q join authority_records r on r.uri = q.uri
                                    where q.entity_id = e.id and q.source in ('loc', 'lcsh', 'ulan', 'aat') and r.label is not null order by q.source limit 1),
                                  -- nothing in the index says what it is (an item not pulled): its identifiers, to be opened
                                  (select 'identifiers: ' || string_agg(q.source || ' ' || regexp_replace(q.uri, '^.*/', ''), ', ' order by q.source) from entity_equivalents q where q.entity_id = e.id)) as about
                  from (select x as id from p union select y from p) e)
            select p.x, l1.label, l1.class, n1.records, p.y, l2.label, l2.class, n2.records, p.linked, p.same_label, n1.about, n2.about
            from p join live l1 on l1.id = p.x join live l2 on l2.id = p.y join n n1 on n1.id = p.x join n n2 on n2.id = p.y
            where not exists (select 1 from notes t where t.dataset = @dataset
                              and ((t.target = p.x and t.text like @prefix || '%' and position(p.y in t.text) > 0)
                                or (t.target = p.y and t.text like @prefix || '%' and position(p.x in t.text) > 0)))
            order by n1.records + n2.records desc, l1.label
            """);
        // 16 s on the large project with the store warm, and past the usual 30 s just after a start (2026-12-23: the summary of
        // checks failed twice then). The pairs linked by their records were 12 s of it: each record's links are now unnested and
        // looked up by the index of identifiers (4 s, the same 36 pairs), and the whole is 8 s; the longer limit stays for a cold store
        cmd.CommandTimeout = 120;
        Add(cmd, "dataset", dataset); Add(cmd, "prefix", twoThingsPrefix.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_"));
        var list = new List<PossibleDuplicate>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            list.Add(new PossibleDuplicate(r.GetString(0), Str(r, 1), r.GetString(2), Convert.ToInt32(r.GetInt64(3)), r.GetString(4), Str(r, 5), r.GetString(6), Convert.ToInt32(r.GetInt64(7)), r.GetBoolean(8), r.GetBoolean(9), About(Str(r, 10)), About(Str(r, 11))));
        return list;
    }

    public async Task<IReadOnlyList<RecordHit>> SearchRecordsAsync(string dataset, string text, int limit = 15, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            """
            select r.system, r.record_id, r.title, r.date,
                   (select string_agg(x, chr(31)) from (select o.string_id || chr(30) || s.context || chr(30) || s.raw as x
                        from occurrences o join source_strings s on s.id = o.string_id
                        where o.dataset = r.dataset and o.system = r.system and o.record_id = r.record_id order by o.field, o.position limit 12) z)
            from records r where r.dataset = @dataset and r.gone_at is null and (r.title ilike @pattern or r.record_id = @text)
            order by (r.record_id = @text) desc, length(r.title), r.title limit @limit
            """);
        Add(cmd, "dataset", dataset); Add(cmd, "pattern", Like(text)); Add(cmd, "text", text); Add(cmd, "limit", limit);
        var list = new List<RecordHit>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var strings = (Str(r, 4) ?? "").Split((char)31, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split((char)30)).Where(x => x.Length == 3)
                .Select(x => (long.Parse(x[0], CultureInfo.InvariantCulture), x[1], x[2])).ToList();
            list.Add(new RecordHit(r.GetString(0), r.GetString(1), Str(r, 2), Str(r, 3), strings));
        }
        return list;
    }

    public async Task<(string Uri, string? Description, int Sitelinks)?> BestKnownNamesakeAsync(string label, string? exceptUri, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select a.uri, a.data->>'description', coalesce((a.data->>'sitelinks')::int, 0) from authority_records a " +
            "where a.source = 'wikidata' and a.normalised_labels @> array[lower(@label)] and a.label = @label and a.type = 'Place' and a.uri <> @except order by 3 desc, a.uri limit 1");
        Add(cmd, "label", label); Add(cmd, "except", exceptUri ?? "");
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? (r.GetString(0), Str(r, 1), r.GetInt32(2)) : null;
    }

    public async Task<IReadOnlyList<(string Value, int Records)>> FieldValuesWhereAsync(string dataset, string whereField, string whereValue, string field, int limit = 40, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            "select v, count(*) from records r, jsonb_array_elements_text(case when jsonb_typeof(r.fields->@field) = 'array' then r.fields->@field else '[]'::jsonb end) v " +
            "where r.dataset = @dataset and r.gone_at is null and jsonb_typeof(r.fields->@where) = 'array' and r.fields->@where ? @value group by v order by count(*) desc, v limit @limit");
        Add(cmd, "dataset", dataset); Add(cmd, "where", whereField); Add(cmd, "value", whereValue); Add(cmd, "field", field); Add(cmd, "limit", limit);
        var list = new List<(string, int)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), Convert.ToInt32(r.GetInt64(1))));
        return list;
    }

    public async Task<IReadOnlyList<RecordGroup>> RecordGroupsAsync(long stringId, string byField, int groups = 8, int perGroup = 3, CancellationToken ct = default)
    {
        // the field's values joined as the export orders them; a record without the field is in the group of none
        await using var cmd = _db.CreateCommand(
            "with o as (select " + ExampleColumns + ", (select string_agg(v, ' · ') from jsonb_array_elements_text(case when jsonb_typeof(r.fields->@by) = 'array' then r.fields->@by else '[]'::jsonb end) v) as val, " +
            // a record a library's work was found by comes first: what the card says of the work names that record's title (the owner, 2026-12-12: the title was behind "and 1 more")
            "           exists (select 1 from work_agents w where w.dataset = r.dataset and w.system = r.system and w.record_id = r.record_id) as hasw " +
            "           from occurrences o join records r using (dataset, system, record_id) where o.string_id = @id), " +
            "g as (select val, count(*) as n from o group by val order by count(*) desc, val nulls last limit @groups), " +
            "ranked as (select o.*, g.n, row_number() over (partition by o.val order by o.hasw desc, o.record_id) as rn from o join g on g.val is not distinct from o.val) " +
            "select string_id, record_id, system, title, date, field, fields, parent_string_id, position, val, n from ranked where rn <= @per order by n desc, val nulls last, rn");
        Add(cmd, "id", stringId); Add(cmd, "by", byField); Add(cmd, "groups", groups); Add(cmd, "per", perGroup);
        var list = new List<(string? Value, int N, List<StringExample> First)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var value = Str(r, 9);
            if (list.Count == 0 || list[^1].Value != value) list.Add((value, Convert.ToInt32(r.GetInt64(10)), []));
            list[^1].First.Add(ReadExample(r));
        }
        return list.Select(g => new RecordGroup(g.Value, g.N, g.First)).ToList();
    }

    public async Task<IReadOnlyList<(string System, int Records, int Gone, string? LastCollect)>> RecordSystemsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select system, count(*), count(*) filter (where gone_at is not null), max(last_collect) from records where dataset = @dataset group by system order by system");
        Add(cmd, "dataset", dataset);
        var list = new List<(string, int, int, string?)>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add((r.GetString(0), Convert.ToInt32(r.GetInt64(1)), Convert.ToInt32(r.GetInt64(2)), Str(r, 3)));
        return list;
    }

    public async Task<DecidedString?> DecidedStringAsync(long stringId, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand(
            $"select s.id, s.dataset, s.context, s.raw, s.normalised, s.parsed::text, s.first_seen, s.last_seen, s.occurrences, {DecisionColumns} " +
            "from source_strings s join decisions d on d.source_string_id = s.id and d.valid where s.id = @id order by d.decided_at desc limit 1");
        Add(cmd, "id", stringId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var s = ReadString(r);
        var d = new Decision(r.GetInt64(9), r.GetInt64(10), Str(r, 11), r.GetString(12), Str(r, 13), Str(r, 14), r.GetFieldValue<DateTimeOffset>(15), Str(r, 16), Str(r, 17), r.GetBoolean(18), r.IsDBNull(19) ? null : r.GetInt64(19));
        return new DecidedString(s, d);
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, ((long, long, long, long, long, long) Key, long Records, long Naming, long Identified)> StandingRecords = new(StringComparer.Ordinal);

    public async Task<ProjectStanding> StandingAsync(string dataset, int days = 8, CancellationToken ct = default)
    {
        // timed on a project of 86,000 names in 75,000 records, 2026-12-14: the four together under a second
        long records = 0, naming = 0, identified = 0, rules = 0, people = 0, own = 0, waiting = 0;
        await using (var cmd = _db.CreateCommand(
            """
            select case when d.method = 'queued' then 'waiting' when d.method = 'minted' then 'own' when d.reviewer is not null then 'people' else 'rules' end, count(*)
            from decisions d join source_strings s on s.id = d.source_string_id where d.valid and s.dataset = @dataset group by 1
            """))
        {
            Add(cmd, "dataset", dataset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
                switch (r.GetString(0)) { case "waiting": waiting = r.GetInt64(1); break; case "own": own = r.GetInt64(1); break; case "people": people = r.GetInt64(1); break; default: rules = r.GetInt64(1); break; }
        }
        // the records are counted again only when the names' own figures have moved: asked by the program the count takes two seconds
        // and more (0.4 s by hand, not explained, 2026-12-14), and nothing changes it that does not change those figures
        // a record decided for itself (one spelling, different things in different records) is settled there though its name still
        // waits: found by a usability run, 2026-12-15, whose 473 records decided one by one moved nothing on the front page
        long byRecord = 0, loaded = 0;
        await using (var cmd = _db.CreateCommand("select (select count(*) from record_decisions where dataset = @dataset and valid), (select count(*) from records where dataset = @dataset)"))
        {
            Add(cmd, "dataset", dataset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) { byRecord = r.GetInt64(0); loaded = r.GetInt64(1); }
        }
        // and when records were added that name nothing new: a file added to a project left "600 records" on the front page beside
        // "612" in the settings (a usability run, 2026-12-23)
        var key = (rules, people, own, waiting, byRecord, loaded);
        if (StandingRecords.TryGetValue(dataset, out var kept) && kept.Key == key) (records, naming, identified) = (kept.Records, kept.Naming, kept.Identified);
        else
        await using (var cmd = _db.CreateCommand(
            """
            select (select count(*) from records where dataset = @dataset), count(*), count(*) filter (where not unsettled) from (
                select o.system, o.record_id, bool_or((d.method is null or d.method in ('queued', 'minted')) and rd.id is null) unsettled
                from occurrences o join source_strings s on s.id = o.string_id
                     left join decisions d on d.source_string_id = o.string_id and d.valid
                     left join record_decisions rd on rd.dataset = o.dataset and rd.system = o.system and rd.record_id = o.record_id and rd.field = o.field and rd.normalised = s.normalised and rd.valid
                where o.dataset = @dataset group by 1, 2) x
            """))
        {
            Add(cmd, "dataset", dataset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) { records = r.GetInt64(0); naming = r.GetInt64(1); identified = r.GetInt64(2); }
            StandingRecords[dataset] = (key, records, naming, identified);
        }
        // by field, the names that wait for the next person at the desk: one set aside with a question waits for an answer and is
        // counted apart (a usability run, 2026-12-23: the front page's desk said 2 where the desk had none)
        var fields = new List<WaitingField>();
        await using (var cmd = _db.CreateCommand(
            """
            select s.context, count(distinct s.id), count(distinct (o.system, o.record_id))
            from source_strings s join decisions d on d.source_string_id = s.id and d.valid and d.method = 'queued'
                 left join occurrences o on o.string_id = s.id
            where s.dataset = @dataset
            """ + NotSetAside + " group by 1 order by 2 desc"))
        {
            Add(cmd, "dataset", dataset);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) fields.Add(new WaitingField(r.GetString(0), r.GetInt64(1), r.GetInt64(2)));
        }
        var work = new List<DayOfWork>();
        await using (var cmd = _db.CreateCommand(
            """
            with nm as (select (d.decided_at at time zone 'UTC')::date as day, d.reviewer, d.source_string_id sid
                        from decisions d join source_strings s on s.id = d.source_string_id
                        where d.valid and s.dataset = @dataset and d.reviewer is not null and d.method not in ('queued', 'minted')),
                 rd as (select (d.decided_at at time zone 'UTC')::date as day, d.reviewer, d.system, d.record_id
                        from record_decisions d where d.valid and d.dataset = @dataset and d.reviewer is not null),
                 keys as (select day, reviewer from nm union select day, reviewer from rd),
                 top as (select k.day, k.reviewer, (select count(*) from nm where nm.day = k.day and nm.reviewer = k.reviewer) decided,
                                (select count(distinct (rd.system, rd.record_id)) from rd where rd.day = k.day and rd.reviewer = k.reviewer) one
                         from keys k order by 1 desc, 3 desc limit @days)
            select t.day, t.reviewer, t.decided,
                   (select count(*) from (select o.system, o.record_id from nm join occurrences o on o.string_id = nm.sid where nm.day = t.day and nm.reviewer = t.reviewer
                                          union select rd.system, rd.record_id from rd where rd.day = t.day and rd.reviewer = t.reviewer) u), t.one
            from top t order by 1 desc, 3 desc
            """))
        {
            Add(cmd, "dataset", dataset); Add(cmd, "days", days);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) work.Add(new DayOfWork(DateOnly.FromDateTime(r.GetDateTime(0)), r.GetString(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4)));
        }
        return new ProjectStanding(records, naming, identified, rules, people, own, waiting, fields, work);
    }

    public async Task<IReadOnlyList<ContextMethodCount>> QueueCountsAsync(string dataset, string method, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select s.context, d.method, count(*) from source_strings s join decisions d on d.source_string_id = s.id and d.valid where s.dataset = @dataset and d.method = @method" + NotSetAside + " group by s.context, d.method order by s.context");
        Add(cmd, "dataset", dataset); Add(cmd, "method", method);
        var list = new List<ContextMethodCount>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new ContextMethodCount(r.GetString(0), r.GetString(1), r.GetInt64(2)));
        return list;
    }

    public async Task<string?> UnfoldPlaceholderAsync(string placeholderId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        string? survivor = null; string? label = null; string[] labels = [];
        await using (var cmd = new NpgsqlCommand("select merged_into, label, labels from entities where id = @id and status = 'merged' for update", conn, tx))
        {
            Add(cmd, "id", placeholderId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) { survivor = Str(r, 0); label = Str(r, 1); labels = r.IsDBNull(2) ? [] : r.GetFieldValue<string[]>(2); }
        }
        if (survivor is null) return null;
        await using (var cmd = new NpgsqlCommand("update entities set status = 'provisional', merged_into = null, updated_at = now() where id = @id", conn, tx)) { Add(cmd, "id", placeholderId); await cmd.ExecuteNonQueryAsync(ct); }
        // the strings still waiting that had stood on the placeholder went across with it: they come back
        await using (var cmd = new NpgsqlCommand(
            """
            update decisions d set entity_id = @id where d.valid and d.method in ('queued', 'minted') and d.entity_id = @survivor
              and exists (select 1 from source_strings s where s.id = d.source_string_id and s.raw = any(@names))
            """, conn, tx)) { Add(cmd, "id", placeholderId); Add(cmd, "survivor", survivor); Add(cmd, "names", labels.Append(label).OfType<string>().Distinct(StringComparer.Ordinal).ToArray()); await cmd.ExecuteNonQueryAsync(ct); }
        // and the spellings it brought are no longer the other entity's names (its own label stays whatever it is)
        await using (var cmd = new NpgsqlCommand(
            """
            update entities set labels = (select coalesce(array_agg(l), '{}') from unnest(labels) l where l = label or not (l = any(@gone))),
                                normalised_labels = (select coalesce(array_agg(n), '{}') from unnest(normalised_labels) n where n = any(@keep)),
                                updated_at = now()
            where id = @survivor
            """, conn, tx))
        {
            var gone = labels.Append(label).OfType<string>().Distinct(StringComparer.Ordinal).ToArray();
            // the keys that stay are those of the names that stay: read the survivor's names, drop the placeholder's, key the rest
            string? sLabel = null; string[] sLabels = [];
            await using (var read = new NpgsqlCommand("select label, labels from entities where id = @survivor", conn, tx))
            {
                Add(read, "survivor", survivor);
                await using var r = await read.ExecuteReaderAsync(ct);
                if (await r.ReadAsync(ct)) { sLabel = Str(r, 0); sLabels = r.IsDBNull(1) ? [] : r.GetFieldValue<string[]>(1); }
            }
            var staying = sLabels.Where(l => l == sLabel || !gone.Contains(l, StringComparer.Ordinal)).Append(sLabel).OfType<string>();
            Add(cmd, "gone", gone); Add(cmd, "keep", staying.SelectMany(StringKey.Variants).Distinct(StringComparer.Ordinal).ToArray()); Add(cmd, "survivor", survivor);
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        return survivor;
    }

    public async Task<Decision?> RevertDecisionAsync(long stringId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await using (var cmd = new NpgsqlCommand("select 1 from source_strings where id = @s for update", conn, tx)) { cmd.Parameters.AddWithValue("s", stringId); if (await cmd.ExecuteScalarAsync(ct) is null) return null; }
        long? latest = null, supersedes = null;
        await using (var cmd = new NpgsqlCommand("select id, supersedes from decisions where source_string_id = @s and valid order by id desc limit 1", conn, tx))
        {
            cmd.Parameters.AddWithValue("s", stringId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct)) { latest = r.GetInt64(0); supersedes = r.IsDBNull(1) ? null : r.GetInt64(1); }
        }
        if (latest is null) return null;
        // exactly the decision this one replaced comes back; a decision made before supersedes was recorded falls back to the one before it
        long? behind;
        await using (var cmd = new NpgsqlCommand(supersedes is null
            ? "select id from decisions where source_string_id = @s and id < @latest and entity_id is not null order by id desc limit 1"
            : "select id from decisions where id = @supersedes and source_string_id = @s", conn, tx))
        {
            cmd.Parameters.AddWithValue("s", stringId); cmd.Parameters.AddWithValue("latest", latest.Value); cmd.Parameters.AddWithValue("supersedes", (object?)supersedes ?? DBNull.Value);
            behind = await cmd.ExecuteScalarAsync(ct) as long?;
        }
        // NOTHING STANDS BEHIND IT (the string's first decision, a run's): it is left as it is. It used to be taken back all the same,
        // and the string, with no decision at all, was in no list of the desk until the next run (found 2026-12-11 by the desk's API test).
        if (behind is null) return null;
        await using (var cmd = new NpgsqlCommand("update decisions set valid = false where id = @id", conn, tx)) { cmd.Parameters.AddWithValue("id", latest.Value); await cmd.ExecuteNonQueryAsync(ct); }
        await using (var cmd = new NpgsqlCommand("update decisions set valid = true where id = @id", conn, tx)) { cmd.Parameters.AddWithValue("id", behind.Value); await cmd.ExecuteNonQueryAsync(ct); }
        await tx.CommitAsync(ct);
        return await DecisionForAsync(stringId, ct);
    }

    // ---- overview --------------------------------------------------------------------------------------------------

    /// <summary>
    /// Vacuums and analyses the store's tables, unthrottled, each as a command of its own: the housekeeping a load does for itself at
    /// its end, for the dead rows that come otherwise (the pulls rewrite a record's data; a run taken back leaves its decisions' and
    /// entities' rows). The owner, 2026-11-14: <c>authority_records</c> last vacuumed on 2026-10-18, 2.26 million dead rows, and the
    /// project's home page timing out on a cold scan of it. Returns each table with the dead rows the statistics counted before.
    /// </summary>
    public async Task<IReadOnlyList<(string Table, long DeadBefore)>> VacuumAsync(IProgress<string>? progress = null, CancellationToken ct = default)
    {
        string[] tables = ["authority_records", "decisions", "source_strings", "entities", "entity_equivalents"];
        await using var conn = await _db.OpenConnectionAsync(ct);
        var done = new List<(string, long)>();
        foreach (var table in tables)
        {
            long dead;
            await using (var count = new NpgsqlCommand("select coalesce(n_dead_tup, 0) from pg_stat_user_tables where relname = @t", conn))
            {
                count.Parameters.AddWithValue("t", table);
                dead = await count.ExecuteScalarAsync(ct) is long n ? n : 0;
            }
            progress?.Report($"{table}: {dead:N0} dead rows; vacuuming");
            await using var vacuum = new NpgsqlCommand($"vacuum (analyze) {table}", conn) { CommandTimeout = 0 };
            await vacuum.ExecuteNonQueryAsync(ct);
            done.Add((table, dead));
        }
        return done;
    }

    // The authority records are counted from what the loaders wrote per source (authority_sources.records), never by scanning the table: nineteen
    // million rows read cold took longer than the command's thirty seconds and the project's home page failed with a timeout (the owner, 2026-11-14)
    public async Task<StoreCounts> CountsAsync(string? dataset = null, CancellationToken ct = default)
    {
        var where = dataset is null ? "" : " where dataset = @dataset";
        await using var cmd = _db.CreateCommand(
            $"""
            select
              (select count(*) from entities{where}),
              (select count(*) from source_strings{where}),
              (select count(*) from source_strings s where exists (select 1 from decisions d where d.source_string_id = s.id and d.valid and d.entity_id is not null){(dataset is null ? "" : " and s.dataset = @dataset")}),
              (select count(*) from source_strings s where not exists (select 1 from decisions d where d.source_string_id = s.id and d.valid and d.entity_id is not null){(dataset is null ? "" : " and s.dataset = @dataset")}),
              (select count(*) from overrides{where}),
              (select coalesce(sum(records), 0)::bigint from authority_sources),
              (select count(*) from runs{where})
            """);
        if (dataset is not null) Add(cmd, "dataset", dataset);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);
        return new StoreCounts(r.GetInt64(0), r.GetInt64(1), r.GetInt64(2), r.GetInt64(3), r.GetInt64(4), r.GetInt64(5), r.GetInt64(6));
    }

    // ---- helpers ---------------------------------------------------------------------------------------------------

    private static void Add(NpgsqlCommand cmd, string name, object? value) => cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

    private static void AddJson(NpgsqlCommand cmd, string name, string? json) =>
        cmd.Parameters.Add(new NpgsqlParameter(name, NpgsqlDbType.Jsonb) { Value = json is null ? DBNull.Value : json });

    private static void AddLifespan(NpgsqlCommand cmd, Lifespan? l)
    {
        Add(cmd, "b1", l?.BeginEarliest?.ToUniversalTime()); Add(cmd, "b2", l?.BeginLatest?.ToUniversalTime());
        Add(cmd, "e1", l?.EndEarliest?.ToUniversalTime()); Add(cmd, "e2", l?.EndLatest?.ToUniversalTime());
        Add(cmd, "ltext", l?.Text);
    }

    private static Lifespan? ReadLifespan(NpgsqlDataReader r, int first)
    {
        DateTimeOffset? At(int i) => r.IsDBNull(i) ? null : r.GetFieldValue<DateTimeOffset>(i);
        var l = new Lifespan(At(first), At(first + 1), At(first + 2), At(first + 3), Str(r, first + 4));
        return l.IsEmpty && l.Text is null ? null : l;
    }

    private static string? Str(NpgsqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    private static string Status(EntityStatus s) => s.ToString().ToLowerInvariant();

    public async Task<IReadOnlyList<EntityCount>> EntityCountsAsync(string dataset, CancellationToken ct = default)
    {
        await using var cmd = _db.CreateCommand("select status, class, count(*) from entities where dataset = @dataset and merged_into is null group by status, class");
        Add(cmd, "dataset", dataset);
        var list = new List<EntityCount>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new EntityCount(Enum.Parse<EntityStatus>(r.GetString(0), true), Enum.Parse<EntityClass>(r.GetString(1), true), r.GetInt64(2)));
        return list;
    }

    /// <summary>The lookup keys for a set of labels (<see cref="StringKey.Variants"/>): normalised, folded, bare and canonical forms, so "Dürer" is found by "Durer" and "Thos. Agnew &amp; Sons Ltd" by "Thomas Agnew &amp; Sons".</summary>
    private static string[] NormalisedLabels(string? label, IEnumerable<string> labels) =>
        labels.Prepend(label ?? "").SelectMany(StringKey.Variants).Distinct(StringComparer.Ordinal).ToArray();
}
