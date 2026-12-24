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
- **an archive's descriptions as EAD** (EAD 2002 or EAD3) are read by what is known of EAD: see
  [below](#an-archives-descriptions-ead);
- **any other** export (delimited text with a row of column names, or XML of another make) is read by the rules
  of its source system, [as a person confirmed them](../../readings/); where the system has none, by the rules at
  the top of the project's own, which must say which field names a record and which fields are gathered.

What was collected of the same `system` before is cleared and read again. Decisions already made are not touched.

## Several files as one export

Because a collect clears its system first, the files of one system are read in **one** collect. They are named by
a **set**: a text file in the folder of exports whose name ends `.exports`, with the name of one file to a line
(names alone, of files in the same folder), in the order to read them. Give the set as `export` wherever an export
is named. A record whose number an earlier record had is passed over and counted in `repeated`: the first stands.
The files of a set are all MARC, or all EAD. The back end writes a set itself (`<project>-<system>.exports`) when a project
is [started from several files](../../projects/#start-a-project-from-an-export) of one system, or one is added.

## An archive's descriptions (EAD)

A file whose root element is `ead` (EAD 2002, with or without its DTD or in its schema's namespace; or EAD3) is
read without rules from the project. A DTD the file names is never fetched.

- **Each description is a record**: the top one (`archdesc`) and every component below it (`c`, `c01` to `c12`), to
  any depth. A record is named by its reference code (`unitid`) as written; a component that has none, or repeats
  one the file already has, is named by its parent and its place among the parent's parts (`TP/1/[3]`).
- A record keeps its title, its date as written and the date's `normal` form, its level, the record it is a part
  of (`parent`), its extent, and its prose as text (scope and content, biography or history, conditions of access
  and use, custodial history, acquisition, arrangement, related material, notes).
- **Its names are those the description tags**, each where it is written: who the material came from
  (`origination`, kept under `creator`), its index terms (`controlaccess`, under `names`), and names marked in its
  title and prose (under `text`). Prose that tags nothing is not read for names, and a name said of a series is
  not repeated on the files and items below it.
- An identifier on a name (`authfilenumber` with `source`, or EAD3's `identifier`) is kept as the cataloguer's
  decision where it is a full address, or a number of the Library of Congress's names or subjects (`lcnaf`, `naf`,
  `lcsh`), the Getty vocabularies (`ulan`, `tgn`, `aat`), VIAF or Wikidata.

The names are gathered in contexts of their own, apart from a library's: `archperson`, `archfamily`, `archbody`,
`archplace`, `archsubject` (a heading kept whole) and `archgenre`. A project's saved rules are given these, and the
system's entry among its source systems ("Archive catalogue"), where they lack them, before the file is read;
nothing else of the rules changes.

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
| `rules` | `marc`; `ead` for an archive's descriptions; `source` for an export read by its source system's own rules, as a person confirmed them; `own` for one read by the rules at the top of the project's |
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
- the export is neither MARC nor EAD and neither its source system's rules nor the project's say how to read it;
- the back end has not been told where exports are kept.
