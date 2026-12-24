---
title: add-export
description: A source system read whole from its export, after a file was added to a project.
sidebar:
  order: 6
---

Reads one source system of a project whole from its export: after a file was added to the system, or as a system
new to the project. It is asked for by the back end when a file is
[added to a project](../../projects/#post-v1projectsprojectexports); a client seldom asks for it itself.

| | |
| --- | --- |
| Nature | `writes`: it runs beside no other job of the same project |
| Role | `operator` |
| Of a project | yes |
| Steps | `collect`, `output-profile`, `counts` |

The records of every file of the system are read (as [`collect`](../collect/) with `create`): a record whose
number an earlier one had is passed over and counted, and the names, places and subjects the project did not have
are made, **undecided**. No name is matched and no decision already made is touched. The system's
[output profile](../../output/#the-output-profile) is drafted where it has none, and keeps the export's name
either way: that name is what a later writing, and a build taken up again, read the system from. A system that
is [an archive's descriptions as EAD](../collect/#an-archives-descriptions-ead) has no table of fields: its entry
holds the export's name and no rows, and `rules` in the result is `ead`. A system read
[as a person confirmed](../../readings/) has `rules` `source`, and its profile is drafted with what the reading
settles already decided. The job is also asked for when [such a reading is changed](../../readings/#put-v1projectsprojectsourcessystemreading).

[`match-new`](../match-new/) then decides the new names.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `export` | string | needed | the system's export, by its name below the folder of exports: one file, or a [set](../collect/#several-files-as-one-export) of them |
| `system` | string | | the source system the export is of; `library` when left out |
| `collect` | string | | a name for this reading, kept with each record; today's date when left out |

## Result

```json
{
  "system": "library",
  "export": "library-library.exports",
  "files": 2,
  "rules": "marc",
  "cleared": 7985,
  "records": 1260,
  "repeated": 12,
  "recordsAdded": 388,
  "stringsMade": 31,
  "occurrences": 8240,
  "profileDrafted": false,
  "strings": 379,
  "onAnEntity": 284
}
```

`recordsAdded` is how many records the project holds that it did not hold before (`records` is all the system now holds); `stringsMade` is how many names are new to the project; `repeated` how many records were passed over because
their number was already read; `onAnEntity` is as it was before the job.
