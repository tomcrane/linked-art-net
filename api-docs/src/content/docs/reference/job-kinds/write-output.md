---
title: write-output
description: A project's Linked Art output written into a folder, and kept as a version when asked.
sidebar:
  order: 6
---

Writes a project's Linked Art output into a folder: the records of an export as works and their copies, by the
project's saved output profile, the records of each other source that is read [as a person confirmed](../../readings/)
by its own profile, the descriptions of each source of the project that is an archive's (EAD) as sets and
objects, then the project's entities. With `keep`, the folder is then kept as a version that a
later one can be compared with.

| | |
| --- | --- |
| Nature | `reads`: it reads the store and changes nothing in it |
| Role | `operator` |
| Of a project | yes |
| Steps | `records` (not where `system` is itself an archive's descriptions), `archive` (where the project has a source that is an archive's descriptions as EAD, or with `archive`: the descriptions as sets and objects, written after the records so that a description links only to a record that was written), `entities`, `index` (the links between the documents, for [looking through them](../../output/)), `keep` (only with `keep`) |

A guide: [Write a project's output](../../../guides/write-an-output/).

**Links between records.** A row of a profile that is `link` holds the number of another record of the project.
Before a source's records are written, the records it may point at are found: those of the project's other
sources that are written by their fields (only those with a written document, where the folder already holds
them; the lines say how many, or that it was not checked), and the descriptions of its archives, each at the
address the `archive` step then writes it at, less what the project's rules leave out. A number found is written
as a link named "Related record"; one not found is kept as a note under the field's name. The lines say
`links to the project's other records: N; numbers no record has: M`.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `export` | string | needed | the export file to read, by its name below the back end's folder of exports |
| `archive` | string | no | an export of an archive's descriptions to write too, as sets and objects, by its name below the same folder; a description that points at one of the records just written is linked to it; a description the project's rules leave out (a draft, one not open: the rules' `archiveLeaveOut`) is not written and is no level above another |
| `folder` | string | needed | the folder to write into: a name of letters, digits, dots, hyphens and underscores. It is made below the project's own folder of output, and what a run finds there it writes over |
| `system` | string | | which of the project's saved output profiles to write by, when it has more than one (`library`) |
| `use` | string | | `full` (the default) or `discovery` |
| `limit` | integer | | write only this many records and entities: a run to look at, which cannot be kept |
| `keep` | boolean | | keep the folder as a version when it is written; not with `limit` |
| `note` | string | | a note kept with the version |

## Result

```json
{
  "folder": "2026-12",
  "use": "full",
  "system": "library",
  "records":  { "read": 1220, "written": 1220, "copies": 1221, "leftOut": 0, "notPlaced": 310 },
  "entities": { "written": 2331, "withIdentifier": 270,
                "byClass": { "Group": 375, "Period": 2, "Person": 1797, "Place": 27, "Type": 130 },
                "relations": 0, "waiting": 428 },
  "version": "met-auction-20261208-093239.version.json"
}
```

| Field | |
| --- | --- |
| `folder`, `use`, `system` | as asked, with what was assumed filled in |
| `records.read` | records read from the export |
| `records.written` | records written as a work; for a source whose records are images or other objects ([how a file is read](../../readings/#what-a-record-is)), as one object each |
| `records.copies` | copies written (on a shelf, or online); 0 for a source whose records are images or other objects |
| `records.links`, `records.noRecord` | for a profile with a row that is `link`: values written as a link to another record of the project, and values that are the number of no record (kept as a note). 0 otherwise |
| `records.leftOut` | records left out whole by a rule of the profile |
| `records.notPlaced` | values the profile has no decided place for; listed by kind in the lines |
| `otherRecords[]` | where the project has other sources read as a person confirmed: for each, its `system` and the same counts (`read`, `written`, `copies`, `leftOut`, `notPlaced`, `links`, `noRecord`); a record with no number, or with a number an earlier record of the file has, is among those left out. Otherwise null |
| `archive.read`, `archive.sets`, `archive.items`, `archive.leftOut` | where an archive's descriptions were written (a source of the project's that is EAD, or with `archive`), over all of them: descriptions written, as sets and as objects, and how many the project's rules left out; otherwise null |
| `entities.written` | entity documents written |
| `entities.withIdentifier` | of them, those with at least one shared identifier |
| `entities.byClass` | how many of each class |
| `entities.relations` | documents that say a relation a person kept between bodies |
| `entities.waiting` | documents that say the entity waits for a person's decision |
| `version` | the kept version's file name; `null` when not kept |

## It fails when

The job ends `failed`, with the reason in `error`, when:

- the project has no saved output profile, or has several that are written by their fields and `system` does not say which;
- `export` is not a file below the folder of exports;
- `folder` is not a plain name;
- `keep` is asked with a `limit`;
- the back end has not been told where exports, output or versions are kept.
