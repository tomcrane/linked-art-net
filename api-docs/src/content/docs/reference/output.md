---
title: Output
description: What a project wrote as Linked Art, to look through - a folder's documents, one document as written, and what points at it.
sidebar:
  order: 11
---

The job [`write-output`](../job-kinds/write-output/) writes a project's Linked Art into a folder of the back end's,
one file a document. These four requests let a client **look through what was written** before it is served
anywhere: the folders, what one holds, one document exactly as it was written, and the documents that point at it.
They read the folders and change nothing. All need a `reviewer`.

The files alone say what each document points *to*. What points *at* a document (a set's members, the records about
a person) comes from an **index** of the links between the documents of a folder, kept beside them as the file
`_index.tsv`. `write-output` makes it as its step `index`. A folder that has none, or was written since its index
was made, has it made in the background by the first request that needs it; until then the folder's `state` is
`making`.

## List the outputs

```http
GET /v1/projects/{project}/output
```

The project's output folders, the latest written first.

| Field | |
| --- | --- |
| `name` | the folder, as `write-output` was given it |
| `written` | when a writer last wrote there; `null` when none recorded a run |
| `indexed` | the index is made |
| `stale` | the index is older than the documents: it is made again when the folder is next asked for |
| `making` | the index is being made now |

## One output

```http
GET /v1/projects/{project}/output/{folder}?q=&type=
```

| Field | |
| --- | --- |
| `state` | `ready`, or `making` while the index is being made: everything below is then empty; ask again shortly |
| `identifierBase` | the start of every address of the project's |
| `made` | when the index was made |
| `documents`, `links` | how many documents, and links between them |
| `missingLinks` | links to an address of the project's that no document of the folder has |
| `kinds` | how many documents of each Linked Art class: `type`, `count` |
| `tops` | the sets that have members and are in nothing themselves: places to begin (40 at most) |
| `found` | with `q`: the documents whose label holds every one of those words, in any order ("John Constable" finds "Constable, John"), those that begin with what was asked first; of one class with `type`; 60 at most |

A document is named throughout by `address`, `path` (its file below the folder), `type` and `label`.

## One document

```http
GET /v1/projects/{project}/output/{folder}/document?id=
```

`id` is the document's address, or its path below the folder (`person/abc123`). An address just below a document's
own (a group's `.../formation`, written inside the group's document) answers with the document that holds it.

| Field | |
| --- | --- |
| `document` | which document this is |
| `json` | the document exactly as it was written |
| `trail` | what it is in, and what that is in, nearest first: by `member_of`, else `part_of` |
| `inbound` | the documents that point at it, in groups, the largest first |
| `missing` | the addresses of the project's it points to that have no document |

Each group of `inbound` has `by` (the properties from the pointing document's top to the link, as
`produced_by/carried_out_by`), `type` (the class of the pointing documents), `count`, and `first`: the first twelve,
in order.

`409` while the folder's index is being made.

## The documents that point at one

```http
GET /v1/projects/{project}/output/{folder}/pointing?id=&by=&type=&offset=&limit=
```

A page of one group of a document's `inbound`: the documents of class `type` that point at `id` by `by`, **in
order**: by a sort value where they have one (an identifier classified as AAT 300456575), else by label. `limit`
is 100 unless said, 500 at most. Answers `document`, `by`, `type`, `count`, `offset` and `items`.

`409` while the folder's index is being made.

## What a document links to

```http
GET /v1/projects/{project}/output/{folder}/pulled?id=
```

Every address the document points at, one step out (sixty at most; `more` says how many were left), so that a document
is read with the people, places and concepts around it, and a link that brings the wrong thing shows. Each of `links`
has `by` (the property that first reaches it), `address`, `label`, `type`, and:

- `own` true: a document of this output, said from what it holds in `says` (its other names, its dates, what it is part
  of, what it is the same as, the first thing said of it), with `latitude` and `longitude` for a place that has a point;
- `own` false: a record of an authority file, said from the copy the store holds (`source` names the file); `known`
  false where the store does not hold it, and only the address is given.

Nothing is asked of an outside service. `409` while the folder's index is being made.

## The output profile

What each field of the project's export becomes when its Linked Art is written: a table with a row for each field
(for a MARC export, each subfield or group of subfields). [`build-project`](../job-kinds/build-project/) drafts it
from the export where the project has none, filling in what MARC itself settles; the rest is **undecided**. An
undecided row's values are written nowhere, and every writing counts them as not placed. It is kept with the
project's rules (`output` in [the rules](../projects/)).

```http
GET /v1/projects/{project}/output-profile?system=library
```

For a `reviewer`. `system` chooses among several profiles; the only one, or the library's, when left out. A system
that is an archive's descriptions is passed over when none is named and the project has another.

| Field | |
| --- | --- |
| `saved` | `false` where the project has no profile yet; the rest is then empty |
| `system`, `systems` | the source system the profile is of, and those the project has a profile for |
| `export` | the export the output is written from, by its name below the back end's folder of exports; `null` where no build recorded one |
| `exportState` | whether `write-output` can be asked for with that name: `ready`; `no-name` (the profile names no export); `no-folder` (the back end has not been told where exports are kept); `missing` (the folder holds no file of that name); `none` (no profile) |
| `records` | how many records the export had when the profile was drafted |
| `undecided` | how many rows nobody has decided |
| `rows` | each row: `index`, `field`, `code`, `name` (the field in plain words, where known), `records`, `values`, `sample`, `as`, `kind`, `label`, `on` (`work` or `copy`), `administrative`, `reason`, `changeable`, `matches`, `then` |
| `kinds` | what a row can become: `as`, `means`, `offered` (a row may be changed to it by the request below), and `kinds`, the concepts to choose among where it needs one |
| `credit` | where the profile's first decisions came from |
| `archive` | `true` where the system is an archive's descriptions (EAD): it is written by its levels and has no table of fields, so `rows` is empty and nothing is undecided. Its descriptions are not written to the output yet |
| `archives` | the project's systems that are an archive's descriptions |

A row's `as` is `null` while undecided, and `nothing` when a person has left it out, which needs a `reason`.

```http
PUT /v1/projects/{project}/output-profile
```

For an `operator`. Decides the rows given; the others are untouched. Answers the profile as it then stands.

```json
{ "system": "library",
  "rows": [ { "index": 7, "field": "245", "code": "c", "as": "statement",
              "kind": "http://vocab.getty.edu/aat/300027200", "on": "work" },
            { "index": 3, "field": "008", "code": null, "as": "nothing", "reason": "the dates are read from the imprint" } ] }
```

| Field | |
| --- | --- |
| `index`, `field`, `code` | the row, as the profile was read. If the row at `index` is no longer that field and code, the whole request is refused: read the profile again |
| `as` | one of the `kinds` that are `offered`; `null` makes the row undecided again |
| `kind` | for a `statement` (needed), an `identifier` or a `name`: the `id` of one of that kind's `kinds` |
| `label` | for a statement: a display name written beside it |
| `on` | `work` or `copy`; as it was when left out |
| `administrative` | housekeeping, written only for the use `full`; as it was when left out |
| `reason` | why it is left out (needed with `nothing`), or a note on the decision |

Refused with `400`, and nothing saved, when a row cannot stand. A row whose `changeable` is `false` is written by a
rule this request does not change: a kind that is not `offered` (a table of codes, a second field written with it,
names as the matching decided them), or a rule for only some of the field's values (`matches`). Those are changed in
the profile's file (`Align output-profile --take`, `--put`). Nothing already written changes: the next
`write-output` reads the profile as it then stands.

To write the output a client asks for [`write-output`](../job-kinds/write-output/) with `export` the profile's
`export`, where `exportState` is `ready`, and a `folder` that is not one of the project's outputs already.
