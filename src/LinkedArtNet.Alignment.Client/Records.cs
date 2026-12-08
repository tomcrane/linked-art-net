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

/// <summary>The person a request is made for.</summary>
/// <param name="Login">Their login.</param>
/// <param name="Owner">Whether they own the back end: every project is theirs, and they may make one.</param>
public sealed record Person(string Login, bool Owner);

/// <summary>A set of rules a project may start from.</summary>
/// <param name="Name">Its name, given when making a project or replacing its rules.</param>
/// <param name="About">What it knows.</param>
public sealed record StartingRules(string Name, string About);

/// <summary>A project to make.</summary>
/// <param name="Project">Its key: lower-case letters, digits and hyphens. It never changes.</param>
/// <param name="Name">Its name, for people.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Description">What it is, in a sentence.</param>
/// <param name="StartFrom">The set of starting rules it begins with; "none" when left out.</param>
public sealed record NewProject(string Project, string Name, string Base, string? Description = null, string? StartFrom = null);

/// <summary>A project, with how much it holds and what waits for a person.</summary>
/// <param name="Project">The project's key.</param>
/// <param name="Name">Its name, for a person.</param>
/// <param name="Description">What it is, in a sentence, where one has been given.</param>
/// <param name="Base">The address its entities are minted under.</param>
/// <param name="Role">The person's role in it.</param>
/// <param name="RulesSaved">Whether rules have been saved for it.</param>
/// <param name="CreatedAt">When it was made.</param>
/// <param name="UpdatedAt">When the project or its rules last changed.</param>
/// <param name="Figures">How much it holds.</param>
/// <param name="Queue">How many names wait at the desk, context by context; empty when none wait.</param>
public sealed record ProjectDetail(string Project, string Name, string? Description, string Base, string Role, bool RulesSaved, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    ProjectFigures Figures, IReadOnlyList<QueueCount> Queue);

/// <summary>How much a project holds.</summary>
/// <param name="Entities">Its entities: the people, bodies, places and subjects its names have been found to mean.</param>
/// <param name="Strings">Its strings: each distinct piece of text in a field that names something.</param>
/// <param name="OnAnEntity">Strings that stand on an entity (a name left for a person stands on one of its own meanwhile).</param>
/// <param name="OnNone">Strings on no entity yet: not yet matched.</param>
/// <param name="Overrides">Strings a rule of the project decides by name.</param>
/// <param name="Runs">How many times its names have been matched automatically.</param>
/// <param name="AuthorityRecords">Authority records loaded in the back end: shared by every project.</param>
public sealed record ProjectFigures(long Entities, long Strings, long OnAnEntity, long OnNone, long Overrides, long Runs, long AuthorityRecords);

/// <summary>How many names of one context wait at the desk.</summary>
/// <param name="Context">The context: the kind of field the names were found in.</param>
/// <param name="Count">How many wait.</param>
public sealed record QueueCount(string Context, long Count);

/// <summary>A project's rules.</summary>
/// <param name="Rules">The rules, whole: how its records are read and its names matched.</param>
/// <param name="Saved">Whether these were saved for the project; false when it has none and these are the empty rules.</param>
/// <param name="UpdatedAt">When the project or its rules last changed.</param>
/// <param name="ComparedWith">The set of starting rules they were compared with, when one was asked for.</param>
/// <param name="Differences">How they differ from it, each in words; empty when they are the same; null when no comparison was asked for.</param>
public sealed record ProjectRules(JsonElement Rules, bool Saved, DateTimeOffset UpdatedAt, string? ComparedWith, IReadOnlyList<string>? Differences);

/// <summary>A change to a project's rules: one of the two.</summary>
/// <param name="Rules">The rules, whole, to save in place of the project's.</param>
/// <param name="StartFrom">Or the name of a set of starting rules to replace them with.</param>
public sealed record RulesChange(JsonElement? Rules = null, string? StartFrom = null);

/// <summary>A member of a project.</summary>
/// <param name="Login">Their login.</param>
/// <param name="Role">Their role: "reviewer", "operator" or "owner".</param>
/// <param name="AddedAt">When they were added.</param>
public sealed record Member(string Login, string Role, DateTimeOffset AddedAt);

/// <summary>The role to give a member.</summary>
/// <param name="Role">"reviewer", "operator" or "owner".</param>
public sealed record MemberRole(string Role);

/// <summary>One time a project's names were matched automatically.</summary>
/// <param name="Id">The run's name.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="FinishedAt">When it ended; null while it runs, and for a run that was cut short.</param>
/// <param name="Report">What it did, in a sentence.</param>
public sealed record Run(string Id, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, string? Report);

/// <summary>Something a person changed in a project.</summary>
/// <param name="At">When.</param>
/// <param name="Who">Who (a login); null where it was not recorded.</param>
/// <param name="What">What was done, in words.</param>
/// <param name="About">"string" or "entity": what it was done to.</param>
/// <param name="Id">That string's number, or that entity's address.</param>
/// <param name="Label">Its text or label, where known.</param>
public sealed record Change(DateTimeOffset At, string? Who, string What, string About, string Id, string? Label);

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
/// <param name="Progress">How far the step it is in has got, while it runs; null before it begins, after it ends, and when the step has reported nothing to count.</param>
/// <param name="Estimate">When it is expected to end, while it runs; null when nothing supports an estimate.</param>
/// <param name="StepTimes">Its steps as they went, each with when it began and how long it took. Given when one job is asked for; null in a list of jobs.</param>
public sealed record Job(string Id, string Kind, string? Project, JsonElement Arguments, string AskedBy, string? Client, string State,
    DateTimeOffset AskedAt, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt, string? Step, int Lines, JsonElement? Result, string? Error, bool StopAsked,
    JobProgress? Progress = null, JobEstimate? Estimate = null, IReadOnlyList<JobStepTime>? StepTimes = null)
{
    /// <summary>Whether the job has ended, however it ended.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Ended => State is "done" or "failed" or "stopped" or "interrupted";
}

/// <summary>How far the step a running job is in has got.</summary>
/// <param name="Step">The step.</param>
/// <param name="StepStartedAt">When the step began.</param>
/// <param name="StepNumber">Which of the kind's steps it is, counted from 1; null when the kind does not list it.</param>
/// <param name="StepCount">How many steps the kind has.</param>
/// <param name="Done">The step's latest count: how many done. Null when the step has reported none.</param>
/// <param name="Total">Of how many, where the step knows; null where it does not (a file read to its end).</param>
/// <param name="Unit">Of what ("records", "triples"), where the step says.</param>
/// <param name="PerSecond">How many a second, over the step so far.</param>
/// <param name="At">When that count was reported.</param>
public sealed record JobProgress(string? Step, DateTimeOffset? StepStartedAt, int? StepNumber, int StepCount, long? Done, long? Total, string? Unit, double? PerSecond, DateTimeOffset? At);

/// <summary>When a running job is expected to end. An estimate, not a promise: it is given only where something supports it.</summary>
/// <param name="End">When the whole job is expected to end; null when nothing says.</param>
/// <param name="StepEnd">When the step it is in is expected to end; null when nothing says.</param>
/// <param name="Basis">What it is based on: "rate" (how fast the step's count is rising towards its total), "history" (how long earlier jobs like it took) or "rate and history".</param>
/// <param name="TypicalSeconds">How long earlier jobs of the same kind, project and arguments took, on average; null when there are none.</param>
/// <param name="BasedOn">How many earlier jobs that is drawn from (the last three at most).</param>
public sealed record JobEstimate(DateTimeOffset? End, DateTimeOffset? StepEnd, string? Basis, int? TypicalSeconds, int BasedOn);

/// <summary>One step of a job as it went.</summary>
/// <param name="Step">The step.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="Seconds">How long it took; null for the step a running job is still in.</param>
public sealed record JobStepTime(string Step, DateTimeOffset StartedAt, double? Seconds);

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
