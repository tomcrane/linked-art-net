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
| `archive` | `true` where the system is an archive's descriptions (EAD): it is written by its levels and has no table of fields, so `rows` is empty and nothing is undecided |
| `archives` | the project's systems that are an archive's descriptions |
| `recordIs` | for a system read [as a person confirmed](../readings/): what a record of it is, `text` (a work and its copies), `image` or `object` (one object each); `null` for any other system |
| `others` | the project's other systems read as a person confirmed, which a writing of this system writes too: for each, `system`, `recordIs`, `fields` (the rows of its own profile) and `undecided` (those nobody has decided). Empty for an archive |

A row's `as` is `null` while undecided, and `nothing` when a person has left it out, which needs a `reason`.

Three kinds a row can become say what a record is to **another thing of the project**, and are `offered` for any
system written by its fields:

| `as` | |
| --- | --- |
| `link` | the field's value is the **number of another record of the project** (a library's record, a description of an archive, a row of another file). The two documents are linked: the record gets an attribute assignment named "Related record" that points at the other's document. A number no record of the project's other sources has is kept as a note under the field's name, and counted at every writing. Several numbers in one value are divided by the mark the source's [reading](../readings/) gives the field |
| `shown` | for a row of names: what a picture shows. Written for a source whose records are images: the image's visual work `represents` each. For any other source the names are counted as not placed |
| `made-at` | for a row of places: where it was made, on the record's production (`took_place_at`). Written for a source whose records are images or other objects; for a text, counted as not placed |

These, too, are `offered` for any system written by its fields; a table is drafted with one only by
[a confirmed reading](../readings/#what-else-a-field-can-be) that said so:

| `as` | |
| --- | --- |
| `location` | where it is kept. Of a text: a copy for each value, at the place the profile's table of places gives for the value; for a source read as a person confirmed, a value the table does not have names the place itself, written at `<system>/place/<name>`. Of an image or another object: its `current_location` (one; a second value is counted as not placed) |
| `series` | the collection or series it belongs to. Of a text: the series is a text of its own and the work `part_of` it. Of an image or another object: the collection is a `Set` at `<system>/set/<name>` and the object `member_of` it. A row with a second field for the number in the series stays the profile file's |
| `language` | the language of a text, by the profile's table of languages; for a source read as a person confirmed, a value the table does not have is looked up by its name or its code among the languages linked.art publishes a term for. Of an image or another object, counted as not placed |
| `material` | for a row of names: what it is made of (`made_of`). Written for a source whose records are images or other objects; for a text, counted as not placed |
| `technique` | for a row of names: how it was made, the `technique` of the record's production. Written for a source whose records are images or other objects; for a text, counted as not placed |
| `iiif-manifest`, `iiif-image`, `image-file`, `web-page` | the field's value is a web address of the record's digital form: a IIIF manifest of it, a IIIF image service of it, an image file of it, a web page about it. Said of the object (of a text, of each copy), [as linked.art's examples say each](../readings/#in-the-output). A value that is not an address on the web is kept as a note named by its field, and counted. No request is made to any address |

An `identifier` row with a `label` writes the label as the identifier's `_label`: so another number of a record
is called what its field is called. The label stays while the row is an identifier. `access` (an online copy of
a text, with its note) and `medium` (a table of kinds of thing) are as they were, and are set in the profile's file.

For a source whose records are **images or other objects**, `maker` is who carried out the record's production,
`year` its time span, and `subject` (of an image) what its visual work is `about`; what is said only of a text
and its copies (a publisher, a language) is counted as not placed.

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
| `label` | for a statement: a display name written beside it. An identifier keeps the label its row has, whatever is given |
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

## Descriptions of an archive that are not written

An archive's descriptions have no table of fields: they are written by their levels. What a project decides of
them is which are NOT written (a file that is closed, a draft): a list of rules kept with the project's rules
(`archiveLeaveOut`), each looking at one field of a description. Everything that sits beneath a description left
out is left out with it. One list serves every source of the project that is an archive's descriptions.

```http
GET /v1/projects/{project}/output-leave-out
```

For a reviewer. The rules in their order, with what they leave out now.

| Field | Meaning |
|---|---|
| `sources` | the project's sources that are an archive's descriptions and were read for the counts |
| `unread` | archive sources whose export the back end could not read: they are not counted |
| `descriptions` | how many descriptions the sources read hold |
| `leftOut` | how many the rules leave out now, those beneath among them; `null` where nothing could be read |
| `rules[]` | `index`, `rule` (as below; `null` for a rule that says more than one set here can, which a command set), `field`, `text` (the rule in words, without its reason), `fieldName` (the field's heading, where it has one), `reason`, `itself` (descriptions the rule holds for), `beneath` (more that go with those) |
| `fields[]` | the fields the descriptions have: `field`, `name`, `descriptions` (how many have a value of it) |

The counts are made by the code that writes the output, over each source's export read again: what this says is
what the next writing does. A description two rules hold for is counted under the first.

```http
POST /v1/projects/{project}/output-leave-out/try
Content-Type: application/json

{ "field": "accessrestrict", "test": "starts", "value": "Closed", "reason": "closed to readers" }
```

For a reviewer. A dry run: **nothing is saved**. The rule is tried as if it were the project's only rule.

| Field of the rule | Meaning |
|---|---|
| `field` | the field, by the name the archive's export gives it (for EAD the reader's: `level`, `accessrestrict`, `date`) |
| `test` | `is` (a value is exactly `value`), `starts` (a value starts with it), `blank` (no value of the field), `is-not` (no value is exactly it: a description without the field is left out too) |
| `value` | what the field is compared with, exactly as written; not given for `blank` |
| `reason` | why such a description is not written; needed: every writing counts what it left out under it |

The answer has `text` (the rule in words), `descriptions`, `itself`, `beneath`, `alreadyLeftOut` (how many of
those the rules in force leave out already), `top` (the rule holds for a description with no level above it: a
whole archive would go), `moreThanHalf`, and `rows`: the descriptions left out, the first 200, each with `source`,
`reference`, `level`, `title`, `matched` (the value the rule held for) and, for one that goes with another,
`under` (that one's reference). `more` counts those not listed. Neither `top` nor `moreThanHalf` is refused.
`400` where the rule cannot stand, and where the project has no archive the back end can read.

```http
PUT /v1/projects/{project}/output-leave-out
Content-Type: application/json

{ "add": { "field": "accessrestrict", "test": "starts", "value": "Closed", "reason": "closed to readers" } }
```

For an operator. One change: `add` a rule (at the end of the list), or `remove` one by its `index` with
`removing`, its `text` as read (`409` where the rule at that place is no longer that one). Every other rule is
left exactly as it is, those set by a command among them. Nothing already written changes, and matching is not
affected: the next `write-output` reads the rules as they then stand and counts in its report what each reason
left out. Removing a rule is how it is taken back. Answers the rules as they now stand.
