using System.Text.Json;

namespace LinkedArtNet.Alignment.Client;

// THE API'S RECORDS: what the back end sends and takes, as JSON with camelCase names. One definition, used by the back end
// to answer and by a client to read, and described for everyone else in the OpenAPI document the back end serves
// (/v1/openapi.json) and the documentation site (api-docs/). What is said of each field here is what that document says.

/// <summary>A list, a page at a time: the same shape for every list of the API that is paged.</summary>
/// <param name="Items">This page's items.</param>
/// <param name="Next">What to give as <c>before</c> for the page after this one; null when this is the last.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, string? Next);

/// <summary>What the back end is doing now.</summary>
/// <param name="Version">The API's version ("v1").</param>
/// <param name="Schema">The version of the store's schema.</param>
/// <param name="Maintenance">Set while the back end can answer but must not be given work that matches or builds (an authority file is loading); null otherwise.</param>
/// <param name="Jobs">How many jobs are waiting and running.</param>
public sealed record BackendState(string Version, int Schema, Maintenance? Maintenance, JobCounts Jobs);

/// <summary>Why the back end is in maintenance.</summary>
/// <param name="What">What is being done, in words for a person ("loading the Library of Congress names").</param>
/// <param name="Since">When it began.</param>
/// <param name="Job">The job doing it, to follow.</param>
public sealed record Maintenance(string What, DateTimeOffset Since, string? Job);

/// <summary>How many jobs have not ended.</summary>
/// <param name="Waiting">Asked for and not yet taken.</param>
/// <param name="Running">Being done now.</param>
public sealed record JobCounts(int Waiting, int Running);

/// <summary>A project the person acted for may see, with their role in it.</summary>
/// <param name="Project">The project's key, used in every address and request that names it.</param>
/// <param name="Name">The project's name, for a person.</param>
/// <param name="Description">What the project is, in a sentence, where one has been given.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Role">The person's role in it: "reviewer", "operator" or "owner", each including the one before.</param>
public sealed record ProjectSummary(string Project, string Name, string? Description, string Base, string Role);

/// <summary>A kind of job the back end can do.</summary>
/// <param name="Kind">Its name, given when asking for a job.</param>
/// <param name="About">What it does.</param>
/// <param name="Nature">"reads" (the store is only read), "writes" (a project's part of the store is changed) or "loads" (an authority file: runs alone, the back end in maintenance).</param>
/// <param name="Role">The least role in the project a person needs to ask for it.</param>
/// <param name="NeedsProject">Whether it is a job of one project.</param>
/// <param name="Arguments">The arguments it takes.</param>
/// <param name="Steps">The steps it goes through, in order, as its lines name them.</param>
public sealed record JobKind(string Kind, string About, string Nature, string Role, bool NeedsProject, IReadOnlyList<JobKindArgument> Arguments, IReadOnlyList<string> Steps);

/// <summary>One argument of a kind of job.</summary>
/// <param name="Name">The argument's name in the request's <c>arguments</c>.</param>
/// <param name="Type">"string", "integer" or "boolean".</param>
/// <param name="Required">Whether a request without it is refused.</param>
/// <param name="About">What it is, and what is assumed when it is left out.</param>
public sealed record JobKindArgument(string Name, string Type, bool Required, string About);

/// <summary>A request for a job.</summary>
/// <param name="Kind">One of the back end's kinds (GET /v1/job-kinds).</param>
/// <param name="Project">The project it is of, for a kind that needs one.</param>
/// <param name="Arguments">The kind's arguments, an object of names and values.</param>
public sealed record JobRequest(string Kind, string? Project, JsonElement? Arguments);

/// <summary>A job: asked for, taken in turn, followed by its lines.</summary>
/// <param name="Id">The job's name, to follow it by.</param>
/// <param name="Kind">The kind of job it is.</param>
/// <param name="Project">The project it is of; null for a job of no one project.</param>
/// <param name="Arguments">What was asked, as the kind's arguments.</param>
/// <param name="AskedBy">The person it was asked for.</param>
/// <param name="Client">The client that asked on their behalf.</param>
/// <param name="State">"waiting", "running", "done", "failed", "stopped" (a person asked) or "interrupted" (the back end stopped while it ran).</param>
/// <param name="AskedAt">When it was asked for.</param>
/// <param name="StartedAt">When the runner took it; null while it waits.</param>
/// <param name="EndedAt">When it ended, however it ended; null until then.</param>
/// <param name="Step">The step it is in, or ended in.</param>
/// <param name="Lines">How many lines it has said so far (GET /v1/jobs/{id}/lines).</param>
/// <param name="Result">What it did, in a few figures, when done; its shape is the kind's.</param>
/// <param name="Error">Why it failed, stopped or was interrupted, in words for a person.</param>
/// <param name="StopAsked">A person has asked for it to stop and it has not yet.</param>
public sealed record Job(string Id, string Kind, string? Project, JsonElement Arguments, string AskedBy, string? Client, string State,
    DateTimeOffset AskedAt, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Step, int Lines, JsonElement? Result, string? Error, bool StopAsked)
{
    /// <summary>Whether the job has ended, however it ended.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Ended => State is "done" or "failed" or "stopped" or "interrupted";
}

/// <summary>One line a job said. Lines are numbered from 1 in the order said.</summary>
/// <param name="Number">The line's number: ask for the lines after the last number seen.</param>
/// <param name="At">When it was said.</param>
/// <param name="Step">The step's name, on the line that begins a step; null on every other line.</param>
/// <param name="Text">What was said.</param>
public sealed record JobLine(int Number, DateTimeOffset At, string? Step, string Text);

/// <summary>The API's one shape for an error (RFC 9457 problem details).</summary>
/// <param name="Type">An address that names the kind of problem, where there is one.</param>
/// <param name="Title">The problem in a few words.</param>
/// <param name="Status">The HTTP status, repeated.</param>
/// <param name="Detail">What is wrong, in words for a person, and what would put it right.</param>
public sealed record Problem(string? Type, string? Title, int? Status, string? Detail);
