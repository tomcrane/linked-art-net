---
title: Projects
description: The projects a person may see, one project's figures, rules, members, runs and recent changes, and making a project.
sidebar:
  order: 3
---

Every request here names a person (`X-Acting-For`) except the list of starting rules. What the person may do is
their role in the project: `reviewer`, `operator` or `owner`, each including the one before. An owner of the back
end owns every project.

**A project the person has no role in is answered `404`, as if it were not there.** The back end does not say that
a project exists to someone with no part in it.

| Method | Address | Least role | |
| --- | --- | --- | --- |
| `GET` | [`/v1/me`](#the-person) | | the person a request is made for |
| `GET` | [`/v1/projects`](#list-projects) | | the projects a person may see |
| `POST` | [`/v1/projects`](#make-a-project) | owner of the back end | make a project |
| `GET` | [`/v1/starting-rules`](#starting-rules) | | the sets of rules a project may start from |
| `GET` | [`/v1/home-places`](#home-places) | | the places a project may call home |
| `GET` | [`/v1/projects/{project}`](#a-project) | reviewer | a project, its figures, what waits for a person |
| `GET` | [`/v1/projects/{project}/rules`](#a-projects-rules) | reviewer | its rules |
| `PUT` | [`/v1/projects/{project}/rules`](#save-a-projects-rules) | operator | save its rules |
| `GET` | [`/v1/projects/{project}/members`](#members) | owner | its members |
| `PUT` | [`/v1/projects/{project}/members/{login}`](#give-a-role) | owner | give a person a role |
| `DELETE` | [`/v1/projects/{project}/members/{login}`](#take-a-role-away) | owner | take a person's role away |
| `GET` | [`/v1/projects/{project}/runs`](#runs) | reviewer | each time its names were matched |
| `GET` | [`/v1/projects/{project}/standing`](#where-a-project-stands) | reviewer | where it stands: its names by how they were settled, its records, what waits |
| `GET` | [`/v1/projects/{project}/changes`](#recent-changes) | reviewer | what people have lately changed |

## The person

### `GET /v1/me`

```json
{ "login": "ada", "owner": false }
```

| Field | Type | |
| --- | --- | --- |
| `login` | string | the person named in `X-Acting-For` |
| `owner` | boolean | whether they own the back end: every project is theirs, and they may make one |

The back end records the person the first time it is asked. A front end asks this when someone signs in.

## List projects

### `GET /v1/projects`

Every project the person has a role in, with that role. Given whole, as an array; empty if they have none.

```json
[
  {
    "project": "pmc",
    "name": "PMC for LUX",
    "description": "Transformation of Paul Mellon Centre records for import to LUX",
    "base": "https://data.paul-mellon-centre.ac.uk/",
    "role": "owner"
  }
]
```

| Field | Type | |
| --- | --- | --- |
| `project` | string | the project's key, used in every address and request that names it |
| `name` | string | its name, for a person |
| `description` | string or `null` | what it is, in a sentence, where one has been given |
| `base` | string | the address its entities are minted under |
| `role` | string | the person's role |

## Make a project

### `POST /v1/projects`

For an owner of the back end.

```json
{
  "project": "wellcome",
  "name": "Wellcome Collection",
  "base": "https://data.example.org/wellcome/",
  "description": "The library's printed books",
  "startFrom": "marc"
}
```

| Field | Type | |
| --- | --- | --- |
| `project` | string | its key: lower-case letters, digits and hyphens, beginning with a letter or a digit, 41 characters at most. **It never changes** |
| `name` | string | its name, for people |
| `base` | string | the address its entities are minted under: an absolute `http` or `https` address |
| `description` | string, optional | what it is, in a sentence |
| `startFrom` | string, optional | the [starting rules](#starting-rules) it begins with; `none` when left out |

Answers `201` with the project as in the list, and its address in `Location`. It has no members but the owners of
the back end until some are [added](#give-a-role).

| Status | When |
| --- | --- |
| `201` | made |
| `400` | not a key, no name, `base` not an address, or no such starting rules |
| `403` | the person is not an owner of the back end |
| `409` | there is already a project with that key |

## Starting rules

### `GET /v1/starting-rules`

The sets of rules a project may start from. Needs the client's key; no person.

```json
[
  { "name": "none", "about": "No rules: a name from any field may be a person, a body, a place or a subject, no field is read as made of parts, and every authority file loaded is asked." },
  { "name": "marc", "about": "MARC bibliographic records: which fields name people, bodies, meetings, places and subjects, and how each is read. Nothing of any one collection." },
  { "name": "pmc-library", "about": "The Paul Mellon Centre library's own export: its fields and its conventions. One library's rules, kept as the worked example they were written for." }
]
```

Use the `name` in `startFrom` when making a project or [replacing its rules](#save-a-projects-rules), and in
`compareWith` when [reading them](#a-projects-rules).

## A project

### `GET /v1/projects/{project}`

With `?figures=false` the counting is skipped: `figures` is then all 0 and `queue` empty, and the answer is quick. A client that wants only the project's name and the person's role should ask this way; on a large project the figures take most of a second.

```json
{
  "project": "pmc",
  "name": "PMC for LUX",
  "description": "Transformation of Paul Mellon Centre records for import to LUX",
  "base": "https://data.paul-mellon-centre.ac.uk/",
  "role": "reviewer",
  "rulesSaved": true,
  "createdAt": "2026-10-19T09:09:43.111177+00:00",
  "updatedAt": "2026-11-29T11:34:49.991488+00:00",
  "figures": {
    "entities": 67810,
    "strings": 84131,
    "onAnEntity": 83396,
    "onNone": 735,
    "overrides": 127,
    "runs": 111,
    "authorityRecords": 21414885
  },
  "queue": [
    { "context": "corpauthor", "count": 149 },
    { "context": "persauthorfull", "count": 793 },
    { "context": "publisher", "count": 430 }
  ]
}
```

| Field | Type | |
| --- | --- | --- |
| `project`, `name`, `description`, `base`, `role` | | as in [the list](#list-projects) |
| `rulesSaved` | boolean | whether rules have been saved for it |
| `createdAt` | time | when it was made |
| `updatedAt` | time | when the project or its rules last changed |
| `figures.entities` | integer | its entities: the people, bodies, places and subjects its names have been found to mean |
| `figures.strings` | integer | its strings: each distinct piece of text in a field that names something |
| `figures.onAnEntity` | integer | strings that stand on an entity. A name left for a person stands on an entity of its own meanwhile, so this is **not** "decided for good" |
| `figures.onNone` | integer | strings on no entity yet: not yet matched |
| `figures.overrides` | integer | strings a rule of the project decides by name |
| `figures.runs` | integer | how many times its names have been matched automatically |
| `figures.authorityRecords` | integer | authority records loaded in the back end. Shared by every project: the same in each |
| `queue[]` | array | how many names **wait for a person**, by context (the kind of field they were found in). Empty when none wait |

## A project's rules

### `GET /v1/projects/{project}/rules`

How the project's records are read and its names matched: its manifest, whole.

| Query | |
| --- | --- |
| `compareWith` | optional: the name of a set of [starting rules](#starting-rules). The answer then says how the project's rules differ from it |

```json
{
  "rules": { "contexts": { "…": "…" }, "sources": ["…"], "…": "…" },
  "saved": true,
  "updatedAt": "2026-11-29T11:34:49.991488+00:00",
  "comparedWith": "pmc-library",
  "differences": ["the house rules (0 against 1)"]
}
```

| Field | Type | |
| --- | --- | --- |
| `rules` | object | the rules, whole. Send them back as they came, changed, to [save](#save-a-projects-rules) |
| `saved` | boolean | `false` when the project has none of its own and these are the empty rules |
| `updatedAt` | time | when the project or its rules last changed |
| `comparedWith` | string or `null` | the starting rules they were compared with |
| `differences` | array or `null` | how they differ, each in words for a person; empty when they are the same; `null` when no comparison was asked for |

`400` when `compareWith` names no starting rules.

## Save a project's rules

### `PUT /v1/projects/{project}/rules`

For an operator. One of two bodies:

```json
{ "rules": { "…": "the rules, whole" } }
```

```json
{ "startFrom": "marc" }
```

With `startFrom`, the project's rules are replaced by that set, and what a person has said of the project is kept:
its families of names, its output, and the shape of its addresses.

The rules hold for what is read and matched **from then on**. Nothing already decided is changed. Answers `200` with
the rules as saved, in the shape above.

**Where home is.** `homePlace` in the rules names the country, or part of the world, most of the collection's places
are in. A place name several countries have is read as the one at home, and the
[check of places matched outside it](/reference/checks/) lists against it. It is looked for as a word in the
gazetteer's chain of a place ("Lincolnshire, England, United Kingdom, Europe, World"), so it must be written as the
gazetteer writes it: a new `homePlace` is refused with `400` unless it is one of the [home places](#home-places), or a
continent, state, province, island group or general region of the gazetteer by its own name. "UK" is refused. The
name is saved in the gazetteer's own spelling. Nothing is checked when no gazetteer is loaded.

### Home places

`GET /v1/home-places`

The nations of the gazetteer (the Getty Thesaurus of Geographic Names) and the countries within them, for a list to
choose a project's home from.

```json
[
  { "name": "England", "kind": "countries (sovereign states)", "within": "United Kingdom, Europe, World" },
  { "name": "Germany", "kind": "nations", "within": "Europe, World" }
]
```

`name` is the name the chains of the gazetteer's places write, which is not always the first label of the nation's
own record ("Germany", where the record begins "Deutschland"). The list is empty when no gazetteer is loaded, and
for a minute after the back end first starts, while it is read. The back end then keeps it in a file on its own
machine for 90 days (`Api:HomePlacesFile` says where; by default the user's local data folder), since the list
changes only with a new edition of the gazetteer; delete the file to have it read afresh.

| Status | When |
| --- | --- |
| `200` | saved |
| `400` | neither body, both at once, rules that are not an object or cannot be read, or no such starting rules |
| `403` | the person is not an operator of the project |

## Members

### `GET /v1/projects/{project}/members`

For the project's owners. The owners of the back end own every project and are **not** listed.

```json
[
  { "login": "ada", "role": "reviewer", "addedAt": "2026-11-17T10:02:11.5+00:00" }
]
```

### Give a role

`PUT /v1/projects/{project}/members/{login}` with `{ "role": "reviewer" }`. Adds the person with the role, or
changes the role of one who is a member. The person need not have signed in yet. Answers `200` with the member.
`400` for a role there is not, or a login longer than 60 characters.

### Take a role away

`DELETE /v1/projects/{project}/members/{login}`. Answers `204`. What the person decided stays, with their name on
it. Removing someone who is not a member changes nothing and is not an error.

## Runs

### `GET /v1/projects/{project}/runs`

Each time the project's names were matched automatically, or a dry run of the rules was made, the latest first. `limit` is 20 unless said, 200 at most.

```json
[
  {
    "id": "run-20261129-175254-cp8rsb",
    "startedAt": "2026-11-29T17:52:54.915744+00:00",
    "finishedAt": "2026-11-29T17:53:04.751517+00:00",
    "report": "considered 215: …",
    "dry": false
  }
]
```

| Field | Type | |
| --- | --- | --- |
| `id` | string | the run's name |
| `startedAt` | time | when it began |
| `finishedAt` | time or `null` | when it ended; `null` while it runs, and for a run that was cut short |
| `report` | string or `null` | what it did, in words; may be several lines |
| `dry` | boolean | a dry run of the rules: it said what matching would decide and decided nothing |

A run is not a [job](../jobs/): a job is work asked for through the API, and one job may make a run.

## Where a project stands

### `GET /v1/projects/{project}/standing`

For a project's front page. Every distinct name is in exactly one of four:

| Field | The names |
| --- | --- |
| `byRules` | matched by the rules |
| `byPeople` | decided by a person |
| `own` | nothing was found for: kept as the project's own, and not looked at |
| `waiting` | waiting for a person at the desk |

With them:

- `records`, `recordsNaming`, `recordsIdentified`: the project's records, those that name anything, and those in which every name is of the first two kinds.
- `waitingByField`: the waiting names by field (`context`, `field` as named for a person, `strings`, `records`), most first.
- `families`: `total`, `spoken` (a person has said something of them), `waiting`, and the `waitingNames` and `waitingRecords` of those; of those, `worth`, how many would each settle as much as ten desk cards or more (null while not counted), `worthRecords`, the records they would settle between them, and `line`, the records ten desk cards settle by the project's own average (see [what a family would settle](../families/#what-a-family-would-settle)). **Null while the families are being found** behind the answer, which takes some seconds the first time: ask again.
- `days`: what each person decided on the last days anyone did (`day` in UTC, `who`, `decided`, `records`: the records those names are in, with the records decided one by one; `oneByOne`: how many of them were decided record by record). Decisions that stand today. A record counts as identified when each name in it is settled for the name or for that record.

- `since`: what has happened since the names were last matched automatically, each a reason to match them again: `lastRun` (the last run that decided: a dry run of the rules is not one), `familiesSaid`, `rulesSaved` (where the rules were saved after the last family was spoken of), `authoritiesLoaded` (the sources loaded since, of those the project asks), and `anyReason`.

The records are counted again only when the four figures of names have moved.

## Recent changes

### `GET /v1/projects/{project}/changes`

What people have lately changed by hand, newest first: decisions at the desk, and changes to an entity's label,
class and identifiers, merges and reopenings. `limit` is 30 unless said, 200 at most.

```json
[
  {
    "at": "2026-11-29T13:54:21.483078+00:00",
    "who": "ada",
    "what": "\"John Donald\" (publisher) decided: human",
    "about": "string",
    "id": "5956",
    "label": "John Donald"
  }
]
```

| Field | Type | |
| --- | --- | --- |
| `at` | time | when |
| `who` | string or `null` | who (a login); `null` where it was not recorded |
| `what` | string | what was done, in words. A note a person wrote is given as they wrote it |
| `about` | string | `string` or `entity`: what it was done to |
| `id` | string | that string's number, or that entity's address |
| `label` | string or `null` | its text or label, where known |

## Statuses these share

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For` |
| `401` | no known client key |
| `403` | the person has a role in the project, and it is not enough |
| `404` | no such project, **or the person has no role in it** |
