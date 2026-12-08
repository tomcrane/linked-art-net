---
title: Write a project's output
description: A collection written out as Linked Art, to look at or to keep.
sidebar:
  order: 3
---

A project's **output** is its collection as Linked Art documents, one file each: the records of an export as works and
their copies, and the people, organisations, places and concepts they name as entities. It is written by the job kind
[`write-output`](../../reference/job-kinds/write-output/).

## Before you start

- The project has a **saved output profile**: the table that says what each field of the export becomes. (Saving one
  is not in the API yet; it is done from the terminal.)
- The export file is **below the back end's folder of exports**. You name it relative to that folder.
- The person asking is at least an **operator** in the project.

## A run to look at

Give a `limit` to write only the first records and entities. It is quick, and it cannot be kept as a version.

```json
{
  "kind": "write-output",
  "project": "met-auction",
  "arguments": { "export": "met-auction/catalogues.mrc", "folder": "look", "limit": 50 }
}
```

## A run to keep

Leave out `limit` and set `keep`. When everything is written, the job makes a **version**: a record of every
document, by which a later version can say what was added, removed and changed.

```json
{
  "kind": "write-output",
  "project": "met-auction",
  "arguments": {
    "export": "met-auction/catalogues.mrc",
    "folder": "2026-12",
    "keep": true,
    "note": "after the names were loaded again"
  }
}
```

## Where it goes

The back end writes into `‹its folder of output›/‹project›/‹folder›`. Writing into a folder that already has documents
writes over them. A kept version goes into `‹its folder of versions›/‹project›/`.

Fetching the documents themselves is not in the API yet: they are read from the back end's disk.

## What the result says

```json
{
  "folder": "look",
  "use": "full",
  "system": "library",
  "records":  { "read": 50, "written": 50, "copies": 50, "leftOut": 0, "notPlaced": 1933 },
  "entities": { "written": 50, "withIdentifier": 21, "byClass": { "Type": 50 }, "relations": 0, "waiting": 4 },
  "version": null
}
```

Nothing is lost by accident. A record **left out** whole was left out by a rule of the profile, and a value **not
placed** is one the profile has no decided row for. Both are counted here and listed in the job's lines, kind by kind,
with an example of each.

## Two uses

`use` chooses how much is written:

| `use` | Writes |
| --- | --- |
| `full` (the default) | everything the profile places; every entity of the project; a note on each entity that still waits for a person's decision |
| `discovery` | what the profile marks as administrative left out; only the entities the records name, and those their documents point at; no waiting notes |
