---
title: How a file is read
description: A file that is neither MARC nor EAD, described field by field, a reading of it tried, and the reading a source is read by seen and changed.
sidebar:
  order: 3.5
---

MARC says what its fields are, and so does EAD. A spreadsheet saved as CSV does not, nor does XML of some other
make. Such a file is read as **a person confirms**: which field is the record's number, which its title and its
date, and which hold names, of which kind. Nothing of it is read into a project before that.

The order of things:

1. the file is sent to the person's incoming folder ([`POST /v1/incoming`](../projects/#post-v1incoming));
2. it is **described** ([`GET /v1/incoming/reading`](#get-v1incomingreading)): its fields, counted, with samples,
   and choices to start from;
3. a reading is **tried** ([`POST /v1/incoming/reading/try`](#post-v1incomingreadingtry)), as often as wanted.
   Nothing is saved;
4. the reading is **given with the request** that starts a project from the file
   ([`POST /v1/projects/from-export`](../projects/#post-v1projectsfrom-export)) or adds it to one
   ([`POST /v1/projects/{project}/exports`](../projects/#post-v1projectsprojectexports)). Without it the file is
   refused, and the refusal says where a reading is made.

The reading becomes the **source system's own rules** in the project's saved rules, and can be
[seen and changed](#a-source-that-is-read-this-way) afterwards. No model is asked anything in any of this.

## What files

- **Delimited text** with a first row that names the columns: fields divided by commas or by tabs (told from the
  first row), a field in double quotes where it holds a comma, a line break or a quote (a quote within it written
  twice). UTF-8, with or without a byte order mark; where the bytes are not UTF-8 they are read as Windows-1252.
  Each row after the first is a record, each column a field named by its heading. A column with no heading, or a
  heading used before, is named by its place: `column 4`.
- **XML** that is neither MARC nor EAD: the element that repeats is the record, and each element or attribute
  within it a field, named by its path.

A file of this kind is **one file to a source system**, and a system of its own: it is not read together with
other files, nor added as more of a system the project already has.

## A reading

```json
{
  "fields": [
    { "field": "Number", "is": "number" },
    { "field": "Title", "is": "title" },
    { "field": "Date", "is": "date" },
    { "field": "Photographer", "is": "person", "names": "surname-first" },
    { "field": "Sitters", "is": "person", "names": "surname-first", "separator": ";" },
    { "field": "Place", "is": "place" },
    { "field": "Notes", "is": "note" }
  ]
}
```

A field not named is not read.

| Field | | |
| --- | --- | --- |
| `field` | string | the field, by its name as the description gives it |
| `is` | string | what it is: `number` (the record's number), `title`, `date`, `person`, `body`, `place`, `subject`, `genre` (a kind of thing), `note` |
| `names` | string | for `person` and `body`, how names are written: `plain` (as spoken, forename first; assumed when left out) or `surname-first` |
| `separator` | string | for a field of names, the mark that divides several names in one value: `;`, a bar, a comma, ` and `, `\n` for a line break, or any other text. Left out, a value is one name |

**Exactly one** field is the number; **at most one** is the title and one the date; a field is named once. A
record with nothing in its number is not read, and of two records with the same number the first stands.

The names of each kind are gathered in a **context of the source's own**, named from the system's name (its
letters) and the kind: for a system `photographs`, `photographsperson`, `photographsbody`, `photographsplace`,
`photographssubject`, `photographsgenre`. A place is read with what qualifies it ("Wells, Somerset"). Where one
file writes people both ways, the second way has a context of its own (`photographspersonsurnamefirst`).

## A waiting file

For whoever may start a project, or an operator of the project the file is for (`project`). A person asks only of
files in their **own** incoming folder.

### `GET /v1/incoming/reading`

```http
GET /v1/incoming/reading?file=photographs.csv&system=photographs&project=library
```

| Query | |
| --- | --- |
| `file` | the waiting file, by its name alone |
| `system` | the source system it would be; `library` when left out |
| `project` | the project it is for, where it is to be added to one |

```json
{
  "file": "photographs.csv",
  "system": "photographs",
  "format": "delimited",
  "records": 412,
  "fields": [
    { "name": "Number", "records": 412, "distinct": 412, "distinctCapped": false, "samples": ["P1", "P2", "P3"], "marks": {} },
    { "name": "Sitters", "records": 188, "distinct": 143, "distinctCapped": false, "samples": ["Brook, Tom; Alder, Mary"], "marks": { ";": 61 } }
  ],
  "recordElement": null,
  "notes": ["fields are divided by commas"],
  "preset": "guess",
  "choices": [ { "field": "Title", "is": "title" }, { "field": "Date", "is": "date" } ],
  "saved": false,
  "kinds": [ { "is": "number", "says": "the record's number", "name": false, "manner": false } ]
}
```

| Field | | |
| --- | --- | --- |
| `format` | string | `delimited` or `xml` |
| `records` | integer | rows after the first, or records |
| `fields[].records`, `fields[].distinct` | integer | records with a value of the field, and how many different values; `distinctCapped` where the count stopped at its limit |
| `fields[].samples` | array | a few of its values, as they stand in the file |
| `fields[].marks` | object | the marks that may divide several names, each with how many values hold it |
| `recordElement` | string or null | for XML, the element that is a record |
| `preset` | string | where `choices` came from: `dublin-core`, `guess`, `none`; `saved` for a source already read |
| `choices` | array | a reading to start from, as [above](#a-reading) |
| `kinds` | array | what a field can be said to be, in the order to offer it, each with the words for it, whether it is a kind of name, and whether how names are written is asked of it |

**Dublin Core.** Where the fields are named as Dublin Core's elements are, the choices arrive filled in:
`identifier` the number, `title`, `date` (or `created`), `creator` and `contributor` people, `publisher` a body,
`subject`, `coverage` (or `spatial`) a place, `type` a kind of thing, `description` a note. The names are
recognised with `dc:` or `dcterms:` before them, in XML that names Dublin Core's namespace (an `oai_dc` record),
or bare where three or more are there and one is `identifier`, `creator`, `contributor` or `coverage`. They are a
starting point: Dublin Core does not say whether a creator is a person or a body, nor how names are written.

Otherwise **a guess** is made from the names alone, and of little: a field named `title`; one named `date` or
`year`; and, as the number, a field named like one (`id`, `number`, `ref`, `accession`) where every record has a
short value of its own. Nothing is guessed from the values, and no field is guessed to hold names.

| Status | When |
| --- | --- |
| `400` | no file named, a system's name that is not one, a file that is MARC or EAD (it needs no reading), a file of no make that is read |
| `403` | the person may not start a project and names no project they operate |
| `404` | no such file waits in the person's incoming folder |

### `POST /v1/incoming/reading/try`

A **dry run**. The same query; the body is [a reading](#a-reading). Nothing is saved.

```json
{
  "rows": 412,
  "records": 409,
  "noNumber": 2,
  "noNumberExamples": ["row 57", "row 203"],
  "repeated": 1,
  "repeatedExamples": ["P118"],
  "noYear": 14,
  "noYearExamples": ["no date", "between the wars"],
  "names": [ { "kind": "person", "distinct": 96, "occurrences": 655 }, { "kind": "place", "distinct": 41, "occurrences": 380 } ],
  "first": [
    { "number": "P1", "title": "Harvest", "date": "1934", "year": "1934",
      "names": [ { "kind": "person", "values": ["Fenn, Ada", "Brook, Tom", "Alder, Mary"] }, { "kind": "place", "values": ["Bath"] } ] }
  ],
  "longest": [ { "field": "Sitters", "kind": "person", "values": ["Waterfield, Derick Humphrey"] } ]
}
```

| Field | |
| --- | --- |
| `rows`, `records` | records in the file, and how many would be read |
| `noNumber`, `noNumberExamples` | records with nothing in the number's field, which are not read; the first few by their place (`row 57`, counting the row of names as row 1; `record 57` for XML) |
| `repeated`, `repeatedExamples` | records whose number an earlier record has, which are passed over; the first few such numbers |
| `noYear`, `noYearExamples` | records whose date holds no four-figure year; the first few such dates. The date is still kept as written |
| `names[]` | the names of each kind: how many different, and how many times a record names one |
| `first[]` | the first twenty records as read, with their names as divided |
| `longest[]` | the ten longest values of each field of names, each as it would be read: where one is plainly several names, the mark that divides them is not the one given |

`400` where the reading cannot stand (no number, two numbers, two titles or dates, a field the file lacks or named
twice, a kind that is not one), in words.

## A source that is read this way

### `GET /v1/projects/{project}/sources/{system}/reading`

For a reviewer. The source's file described [as a waiting file is](#get-v1incomingreading), with `saved` `true`,
`preset` `saved`, and `choices` the reading it is read by. `404` where the project has no such source read as a
person confirmed (a source of MARC or EAD is not).

### `POST /v1/projects/{project}/sources/{system}/reading/try`

For an operator. A dry run of another reading over the source's file, [as above](#post-v1incomingreadingtry).
Nothing is saved.

### `PUT /v1/projects/{project}/sources/{system}/reading`

For an operator. The body is [a reading](#a-reading). It becomes the source's rules, and the job
[`add-export`](../job-kinds/add-export/) is asked for: the source is read again **whole** by the new reading. The
answer is as for [a file added](../projects/#post-v1projectsprojectexports), with the job to follow.

- Names the source now yields that the project lacked are made, undecided; [`match-new`](../job-kinds/match-new/)
  decides them.
- **Nothing decided is touched.** A name the source no longer yields (its field is no longer read, or its values
  are now divided otherwise) stays recorded with any decision made on it, and is no longer in the source's records.
- A context the source no longer uses stays in the project's rules.
- Records the reading no longer yields (another field is now the number) are marked as gone.
- The source's [output profile](../output/#the-output-profile) follows the reading where the reading set it; a row
  a person decided otherwise is left.

| Status | When |
| --- | --- |
| `400` | a reading that cannot stand |
| `404` | no such source read as a person confirmed |
| `409` | a job of the project waits or runs; or the source's file is not in the folder of exports |

## As saved

In the project's [rules](../projects/#a-projects-rules), beside the contexts:

```json
"sourceRules": {
  "photographs": {
    "record": { "id": "Number", "title": "Title", "year": "Date" },
    "readings": [
      { "from": "Photographer", "context": "photographsperson", "each": false, "roleAtEnd": false },
      { "from": "Sitters", "context": "photographsperson", "each": false, "roleAtEnd": false, "separator": ";" }
    ],
    "fields": [
      { "field": "Number", "is": "number" },
      { "field": "Sitters", "is": "person", "names": "surname-first", "separator": ";" }
    ]
  }
}
```

`record` and `readings` are what the collect reads by; `fields` is the reading as the person confirmed it. A
project whose rules hold `record` and `readings` at their top (one export of another make, read by rules written
by hand) is read by those as before: a source's own rules are used for that source alone.

## In the output

The source's [output profile](../output/#the-output-profile) is drafted with the reading decided: the number, the
title, the date, each field of names as the names matched from it, a note as a note; and each kind of name with a
place (people and bodies as those who made what the record describes, places and subjects as what it is about, a
kind of thing as what it is). So [`write-output`](../job-kinds/write-output/) writes the source's records with no
one opening the table; a person may then decide otherwise there. The records' addresses are the source's own
below the project's: `<system>/work/<number>` and `<system>/object/<number>/<copy>`.
