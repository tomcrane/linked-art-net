---
title: build-project
description: A project built from an export end to end, as one job.
sidebar:
  order: 5
---

Builds a project from an export end to end, by the project's saved rules. It is [`collect`](../collect/) and
[`reconcile`](../reconcile/) with the steps between and after them, in the order they must be done.

| | |
| --- | --- |
| Nature | `writes`: it runs beside no other job of the same project |
| Role | `operator` |
| Of a project | yes |

The project must exist, with its rules saved, before it is built.

## Steps

| Step | What it does |
| --- | --- |
| `collect` | reads the export, making the project's strings (as [`collect`](../collect/) with `create`); with `more`, each system's export in turn |
| `output-profile` | for each system: drafts the project's first [output profile](../../output/#the-output-profile) from the export (what MARC itself settles filled in, for a MARC export) and records the export's name with it, for the writing of the output. A project that has a profile for the system keeps it as it is: only the export's name is recorded |
| `families` | reads what a person has said of the project's **families of names**. If nothing has been said, **the build stops here**: see below |
| `reconcile` | decides the strings (as [`reconcile`](../reconcile/)) |
| `house-rules` | decides, record by record, the names the project's rules give to different bodies by each record's place |
| `families-divide` | divides an entity that holds two things a person kept as different |
| `families-join` | brings the names of each thing a person kept as one onto one entity |
| `families-join-again` | the same again: names the divide and the first join freed may now follow their thing |
| `families-check` | says where the families stand: what is still to join, to decide, to part. Changes nothing |
| `work-records` | where the project's manifest names fields in `byWorkRecord`: decides a waiting name as the one a library's record of its own book names, under the guards the [`work` check](../../checks/) describes, and lists what it decided there. Says so and does nothing otherwise |
| `collect-again` | reads each system's export again, without making strings: the strings the reconcile made gain their records. Each system is read from the export its output profile names **now**, so a build taken up again after a file was [added](../../projects/#the-exports-a-project-is-read-from) reads the added file too |
| `find-cited` | makes the list of names that may stand on the wrong one of two people of the same name, from the books each record cites. Passed over where no export of the project is MARC |
| `counts` | the project's figures |

With `families` `"none"`, the five family steps are left out.

## It stops for a person

A recurring name (a firm that traded under ten names over two centuries) is better settled once, by a person, before
the names are matched than ten times afterwards. So when nothing has yet been said of a project's families, the build
collects the strings and **ends there**, as `done`, with a result that says it is not complete:

```json
{ "completed": false, "waitingFor": "families", "next": "reconcile", "collect": { "records": 1220, "stringsMade": 348, "…": "…" } }
```

The result also has `outputProfile` when that step ran: `{ "drafted": true, "system": "library", "rows": 28, "undecided": 2 }`
(`drafted` is `false` where the project had a profile already).

A client shows this as a step waiting for a person, not as a failure. When the families that matter have been kept,
ask for the build again with `"from": "reconcile"`. To build without them, ask with `"families": "none"`.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `export` | string | needed | the export file to read, by its name below the back end's folder of exports |
| `system` | string | | the source system the export is of, as the project names it; `library` when left out |
| `collect` | string | | a name for this reading of the export, kept with each record; today's date when left out |
| `more` | string | | the project's further source systems, each read from an export of its own in the same build: `system=export` for each, with `\|` between (`archive=library-papers.xml`). Several files of **one** system are one export: a [set](../collect/#several-files-as-one-export) |
| `families` | string | | `kept` (the default) or `none` |
| `from` | string | | take the build up again from this step, passing over those before it |

Give the same `export`, `system`, `more` and `collect` when taking a build up again as when it began; a system
[added since](../../projects/#the-exports-a-project-is-read-from) is given in `more` with the rest.

With several systems, `collect` and `collectAgain` in the result are the sums over them, with `repeated` (records
passed over because their number was already read) and `systems`, each system's own figures.

## Result

```json
{
  "completed": true,
  "waitingFor": null,
  "next": null,
  "collect": { "rules": "marc", "cleared": 0, "records": 1220, "stringsMade": 348, "occurrences": 7985, "stringsCovered": 348 },
  "reconcile": { "run": "run-20261208-101112-b7k2xq", "considered": 348, "matchedInStore": 0, "accepted": 121,
                 "queued": 64, "minted": 163, "deferred": 0, "skipped": 0 },
  "families": {
    "houseRules": { "strings": 2, "recordsDecided": 210 },
    "divide": { "identifiersMoved": 0, "entitiesMade": 0, "stringsFollowed": 0, "decidedAgain": 0 },
    "join": { "entitiesMerged": 3, "stringsMoved": 5, "stringsDecided": 11 },
    "check": { "toJoin": 0, "toDecide": 0, "toPart": 0 }
  },
  "collectAgain": { "rules": "marc", "cleared": 7985, "records": 1220, "stringsMade": 0, "occurrences": 9120, "stringsCovered": 512 },
  "cited": { "rows": 4, "strings": 4, "written": 4 },
  "counts": { "entities": 301, "strings": 512, "onAnEntity": 512, "onNone": 0, "runs": 1 }
}
```

| Field | |
| --- | --- |
| `completed` | `false` when the build stopped for a person |
| `waitingFor`, `next` | what it waits for, and the step to ask for it again from; `null` when complete |
| `collect`, `collectAgain` | as the result of [`collect`](../collect/), in brief |
| `reconcile` | as the result of [`reconcile`](../reconcile/), in brief |
| `byWorkRecord` | `names`, `whole` and `records` decided by a work's record; `null` when the project does not ask for it |
| `families` | what each family step did; `null` when built without the families. `houseRules` is `null` when the project has no such rules |
| `cited` | rows found, the strings they are of, and rows written; `null` when passed over |
| `counts` | the project's entities and strings, how many strings stand on an entity and how many on none, and its runs. How many names were left for a person is `reconcile.queued`: a queued name stands on an entity of its own until a person decides |

A step passed over with `from` has `null` for its part of the result. (The figures in the example are made up to show
the shape.)

## It fails when

- `export` is not a file below the folder of exports;
- the export is neither MARC nor EAD and the project's rules do not say how to read it;
- `families` is neither `kept` nor `none`;
- `from` is not one of the build's steps.

If a step fails, the steps before it stand. Ask again with `from` set to the step that failed.
