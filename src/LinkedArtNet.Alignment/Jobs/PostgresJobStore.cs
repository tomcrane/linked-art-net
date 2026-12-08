using System.Security.Cryptography;
using Npgsql;

namespace LinkedArtNet.Alignment.Jobs;

/// <summary>Jobs kept in the alignment store's database (its tables <c>jobs</c> and <c>job_lines</c>, schema 23).</summary>
public sealed class PostgresJobStore(NpgsqlDataSource db) : IJobStore
{
    private const string Columns = "id, kind, dataset, arguments::text, asked_by, client, state, asked_at, started_at, ended_at, step, result::text, error, stop_asked, lines, step_started_at, progress_done, progress_total, progress_unit, progress_at";

    private static Job Read(NpgsqlDataReader r) => new(r.GetString(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2), r.GetString(3), r.GetString(4),
        r.IsDBNull(5) ? null : r.GetString(5), r.GetString(6), r.GetFieldValue<DateTimeOffset>(7), r.IsDBNull(8) ? null : r.GetFieldValue<DateTimeOffset>(8),
        r.IsDBNull(9) ? null : r.GetFieldValue<DateTimeOffset>(9), r.IsDBNull(10) ? null : r.GetString(10), r.IsDBNull(11) ? null : r.GetString(11),
        r.IsDBNull(12) ? null : r.GetString(12), r.GetBoolean(13), r.GetInt32(14),
        r.IsDBNull(15) ? null : r.GetFieldValue<DateTimeOffset>(15), r.IsDBNull(16) ? null : r.GetInt64(16), r.IsDBNull(17) ? null : r.GetInt64(17),
        r.IsDBNull(18) ? null : r.GetString(18), r.IsDBNull(19) ? null : r.GetFieldValue<DateTimeOffset>(19));

    private static async Task<Job?> OneAsync(NpgsqlCommand cmd, CancellationToken ct)
    {
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Read(r) : null;
    }

    // a job's name: "j" and ten letters and digits with no vowels or look-alikes, so it reads no word and is said aloud without doubt
    private static string NewId()
    {
        const string alphabet = "23456789bcdfghjkmnpqrstvwxz";
        return "j" + string.Concat(Enumerable.Range(0, 10).Select(_ => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]));
    }

    public async Task<Job> AddAsync(string kind, string? dataset, string argumentsJson, string askedBy, string? client, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand($"insert into jobs (id, kind, dataset, arguments, asked_by, client) values (@id, @k, @d, @a::jsonb, @by, @c) returning {Columns}");
        cmd.Parameters.AddWithValue("id", NewId()); cmd.Parameters.AddWithValue("k", kind); cmd.Parameters.AddWithValue("d", (object?)dataset ?? DBNull.Value);
        cmd.Parameters.AddWithValue("a", argumentsJson); cmd.Parameters.AddWithValue("by", askedBy); cmd.Parameters.AddWithValue("c", (object?)client ?? DBNull.Value);
        return (await OneAsync(cmd, ct))!;
    }

    public async Task<Job?> GetAsync(string id, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand($"select {Columns} from jobs where id = @id");
        cmd.Parameters.AddWithValue("id", id);
        return await OneAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<Job>> ListAsync(IReadOnlyCollection<string>? datasets, bool withNoProject, string? state, DateTimeOffset? before, int limit, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand($"""
            select {Columns} from jobs
            where (@all or dataset = any(@ds) or (@none and dataset is null))
              and (@s::text is null or state = @s) and (@b::timestamptz is null or asked_at < @b)
            order by asked_at desc, id limit @n
            """);
        cmd.Parameters.AddWithValue("all", datasets is null);
        cmd.Parameters.AddWithValue("ds", (datasets ?? []).ToArray());
        cmd.Parameters.AddWithValue("none", withNoProject);
        cmd.Parameters.Add(new NpgsqlParameter("s", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)state ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("b", NpgsqlTypes.NpgsqlDbType.TimestampTz) { Value = before is { } b ? b.ToUniversalTime() : DBNull.Value });
        cmd.Parameters.AddWithValue("n", limit);
        var list = new List<Job>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Read(r));
        return list;
    }

    public async Task<Job?> ClaimNextAsync(Func<IReadOnlyList<Job>, IReadOnlyList<Job>, string?> choose, CancellationToken ct = default)
    {
        await using var connection = await db.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        // one chooser at a time: what may start depends on what is running, so two must not look at once
        await using (var locking = new NpgsqlCommand("select pg_advisory_xact_lock(7203112024)", connection, tx)) await locking.ExecuteNonQueryAsync(ct);
        var running = new List<Job>(); var waiting = new List<Job>();
        await using (var cmd = new NpgsqlCommand($"""
            (select {Columns} from jobs where state = 'running')
            union all
            (select {Columns} from jobs where state = 'waiting' order by asked_at, id limit 500)
            order by 8, 1
            """, connection, tx))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct)) { var job = Read(r); (job.State == JobState.Running ? running : waiting).Add(job); }
        if (waiting.Count == 0 || choose(running, waiting) is not { } id) return null;
        Job? taken;
        await using (var take = new NpgsqlCommand($"update jobs set state = 'running', started_at = now() where id = @id and state = 'waiting' returning {Columns}", connection, tx))
        {
            take.Parameters.AddWithValue("id", id);
            taken = await OneAsync(take, ct);
        }
        await tx.CommitAsync(ct);
        return taken;
    }

    public async Task<int> AppendLineAsync(string id, string? step, string text, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("""
            with numbered as (update jobs set lines = lines + 1, step = coalesce(@s, step),
                                  step_started_at = case when @s::text is null then step_started_at else now() end,
                                  progress_done = case when @s::text is null then progress_done end, progress_total = case when @s::text is null then progress_total end,
                                  progress_unit = case when @s::text is null then progress_unit end, progress_at = case when @s::text is null then progress_at end
                              where id = @id returning lines)
            insert into job_lines (job_id, n, step, text) select @id, lines, @s, @t from numbered returning n
            """);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.Add(new NpgsqlParameter("s", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)step ?? DBNull.Value });
        cmd.Parameters.AddWithValue("t", text);
        return await cmd.ExecuteScalarAsync(ct) is int n ? n : 0;
    }

    public async Task<IReadOnlyList<JobLine>> LinesAsync(string id, int after, int limit, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("select n, at, step, text from job_lines where job_id = @id and n > @after order by n limit @n");
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("after", after); cmd.Parameters.AddWithValue("n", limit);
        var list = new List<JobLine>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new(r.GetInt32(0), r.GetFieldValue<DateTimeOffset>(1), r.IsDBNull(2) ? null : r.GetString(2), r.GetString(3)));
        return list;
    }

    public async Task ProgressAsync(string id, long done, long? total, string? unit, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("update jobs set progress_done = @d, progress_total = @t, progress_unit = @u, progress_at = now() where id = @id and state = 'running'");
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("d", done);
        cmd.Parameters.Add(new NpgsqlParameter("t", NpgsqlTypes.NpgsqlDbType.Bigint) { Value = (object?)total ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("u", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)unit ?? DBNull.Value });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<JobStepTime>> StepTimesAsync(string id, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("""
            select l.step, l.at, extract(epoch from coalesce(lead(l.at) over (order by l.n), j.ended_at) - l.at)::float8
            from job_lines l join jobs j on j.id = l.job_id where l.job_id = @id and l.step is not null order by l.n
            """);
        cmd.Parameters.AddWithValue("id", id);
        var list = new List<JobStepTime>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(new(r.GetString(0), r.GetFieldValue<DateTimeOffset>(1), r.IsDBNull(2) ? null : r.GetDouble(2)));
        return list;
    }

    // what does not change how long a job takes is left out of "the same arguments": a note, the names things are kept under
    private static readonly string[] NotOfTheWork = ["note", "collect", "folder", "version"];

    public async Task<JobTypical> TypicalAsync(Job like, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("""
            with past as (
                select id, started_at, ended_at from jobs
                where kind = @k and dataset is not distinct from @d and state = 'done' and id <> @id and started_at is not null and ended_at is not null
                  and coalesce(result->>'completed', 'true') <> 'false' and (arguments - @not) = (@a::jsonb - @not)
                order by ended_at desc limit 3),
            steps as (
                select l.step, extract(epoch from coalesce(lead(l.at) over (partition by l.job_id order by l.n), p.ended_at) - l.at)::float8 as seconds
                from job_lines l join past p on p.id = l.job_id where l.step is not null)
            select null::text, avg(extract(epoch from ended_at - started_at))::float8, count(*)::int from past
            union all
            select step, avg(seconds)::float8, 0 from steps group by step
            """);
        cmd.Parameters.AddWithValue("k", like.Kind); cmd.Parameters.AddWithValue("id", like.Id);
        cmd.Parameters.Add(new NpgsqlParameter("d", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)like.Dataset ?? DBNull.Value });
        cmd.Parameters.AddWithValue("a", like.ArgumentsJson); cmd.Parameters.AddWithValue("not", NotOfTheWork);
        double seconds = 0; var basedOn = 0; var steps = new Dictionary<string, double>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            if (r.IsDBNull(0)) { basedOn = r.GetInt32(2); seconds = r.IsDBNull(1) ? 0 : r.GetDouble(1); }
            else if (!r.IsDBNull(1)) steps[r.GetString(0)] = r.GetDouble(1);
        }
        return basedOn == 0 ? JobTypical.None : new(seconds, steps, basedOn);
    }

    public async Task FinishAsync(string id, string state, string? resultJson, string? error, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("update jobs set state = @s, ended_at = now(), result = @r::jsonb, error = @e where id = @id");
        cmd.Parameters.AddWithValue("id", id); cmd.Parameters.AddWithValue("s", state);
        cmd.Parameters.Add(new NpgsqlParameter("r", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)resultJson ?? DBNull.Value });
        cmd.Parameters.Add(new NpgsqlParameter("e", NpgsqlTypes.NpgsqlDbType.Text) { Value = (object?)error ?? DBNull.Value });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> AskStopAsync(string id, CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("""
            update jobs set stop_asked = true,
                            state = case when state = 'waiting' then 'stopped' else state end,
                            ended_at = case when state = 'waiting' then now() else ended_at end
            where id = @id and state in ('waiting', 'running')
            """);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<int> InterruptRunningAsync(CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("update jobs set state = 'interrupted', ended_at = now(), error = 'The back end stopped while this job was running.' where state = 'running'");
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> CountsByStateAsync(CancellationToken ct = default)
    {
        await using var cmd = db.CreateCommand("select state, count(*)::int from jobs group by state");
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) counts[r.GetString(0)] = r.GetInt32(1);
        return counts;
    }
}
