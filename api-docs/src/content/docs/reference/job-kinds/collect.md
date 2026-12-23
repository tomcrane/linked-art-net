---
title: collect
description: An export read into a project, its names and the records they are found in.
sidebar:
  order: 3
---

Reads an export into a project. The names, places and subjects its records carry become the project's **strings**,
each with the records it is found in. Nothing is matched yet: that is [`reconcile`](../reconcile/).

| | |
| --- | --- |
| Nature | `writes`: it runs beside no other job of the same project |
| Role | `operator` |
| Of a project | yes |
| Steps | `collect` |

How the export is read is told from the file:

- a **MARC** export (binary MARC or MARCXML) is read by MARC's own rules, with any readings the project's rules add;
- **any other** export is read by the project's own rules, which must say which field names a record and which
  fields are gathered.

What was collected of the same `system` before is cleared and read again. Decisions already made are not touched.

## Several files as one export

Because a collect clears its system first, the files of one system are read in **one** collect. They are named by
a **set**: a text file in the folder of exports whose name ends `.exports`, with the name of one file to a line
(names alone, of files in the same folder), in the order to read them. Give the set as `export` wherever an export
is named. A record whose number an earlier record had is passed over and counted in `repeated`: the first stands.
Only MARC files are read as a set. The back end writes a set itself (`<project>-<system>.exports`) when a project
is [started from several files](../../projects/#start-a-project-from-an-export) of one system, or one is added.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `export` | string | needed | the export file to read, by its name below the back end's folder of exports |
| `system` | string | | the source system the export is of, as the project names it; `library` when left out |
| `collect` | string | | a name for this reading of the export, kept with each record; the export's file name when left out |
| `create` | boolean | | make the strings the export yields that the project lacks |

**With `create`**: a first collect, or a newer export. **Without**: only strings the project already has gain their
records. That is the collect to run again after a reconcile, which makes new strings of its own (the parts of a
heading it divided) that have no records yet.

## Result

```json
{
  "system": "library",
  "collect": "2026-12",
  "rules": "marc",
  "cleared": 0,
  "records": 1220,
  "repeated": 0,
  "stringsMade": 3984,
  "occurrences": 9120,
  "stringsCovered": 3984,
  "namesWithIdentifier": 212,
  "byContext": { "person": 1797, "organisation": 402, "subject": 1630, "place": 155 }
}
```

| Field | |
| --- | --- |
| `system`, `collect` | as asked, with what was assumed filled in |
| `rules` | `marc`, or `own` for an export read by the project's own rules |
| `cleared` | occurrences of the system removed before it was read again |
| `records` | records read |
| `repeated` | records passed over because their identifier had already been read |
| `stringsMade` | strings made (none without `create`) |
| `occurrences` | occurrences written: a string found in a record |
| `stringsCovered` | strings that gained at least one record |
| `namesWithIdentifier` | names the export gave an authority identifier for |
| `byContext` | strings made, by the context each was found in |

(The figures in the example are made up to show the shape.)

## It fails when

- `export` is not a file below the folder of exports;
- the export is not MARC and the project's rules do not say how to read it;
- the back end has not been told where exports are kept.
