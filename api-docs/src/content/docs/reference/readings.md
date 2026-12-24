---
title: How a file is read
description: A file that is neither MARC nor EAD, described field by field, a reading of it tried, and the reading a source is read by seen and changed.
sidebar:
  order: 3.5
---

MARC says what its fields are, and so does EAD. A spreadsheet saved as CSV does not, nor does XML of some other
make. Such a file is read as **a person confirms**: what a record of it is (a text, an image, another object),
which field is the record's number, which its title and its date, which hold names, of which kind, and what
those names are to a record. Nothing of it is read into a project before that, and nothing of it is assumed.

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
  "recordIs": "image",
  "fields": [
    { "field": "Number", "is": "number" },
    { "field": "Title", "is": "title" },
    { "field": "Date", "is": "date" },
    { "field": "Photographer", "is": "person", "names": "surname-first", "role": "maker" },
    { "field": "Sitters", "is": "person", "names": "surname-first", "separator": ";", "role": "shown" },
    { "field": "Place", "is": "place", "role": "shown" },
    { "field": "Notes", "is": "note" },
    { "field": "Archive ref", "is": "reference" }
  ]
}
```

A field not named is not read.

| | | |
| --- | --- | --- |
| `recordIs` | string | [what a record of the file is](#what-a-record-is): `text`, `image` or `object`. It must be given |
| `fields` | array | each field that is read |

| Field | | |
| --- | --- | --- |
| `field` | string | the field, by its name as the description gives it |
| `is` | string | what it is: `number` (the record's number), `title`, `date`, `person`, `body`, `place`, `subject`, `genre` (a kind of thing), `note`, `reference` ([the number of another record of the project](#the-number-of-another-record)); and [what else Linked Art has a place for](#what-else-a-field-can-be): `other-number`, `material`, `technique`, `location`, `collection`, `language`, `iiif-manifest`, `iiif-image`, `image-file`, `web-page` |
| `names` | string | for `person` and `body`, how names are written: `plain` (as spoken, forename first; assumed when left out) or `surname-first` |
| `separator` | string | for a field of names, of other records' numbers, of web addresses, of collections or of languages, the mark that divides several in one value: `;`, a bar, a comma, ` and `, `\n` for a line break, or any other text. Left out, a value is one |
| `role` | string | for `person`, `body`, `place` and `subject`: [what they are to the record](#what-the-names-are-to-a-record): `maker`, `shown`, `about` or `made-at` |

**Exactly one** field is the number; **at most one** is the title and one the date; a field is named once. A
record with nothing in its number is not read, and of two records with the same number the first stands.

The names of each kind are gathered in a **context of the source's own**, named from the system's name (its
letters) and the kind: for a system `photographs`, `photographsperson`, `photographsbody`, `photographsplace`,
`photographssubject`, `photographsgenre`. A place is read with what qualifies it ("Wells, Somerset"). Where one
file writes people both ways, the second way has a context of its own (`photographspersonsurnamefirst`).

### What a record is

`recordIs` says what one record of the file is, and so how it is written:

| `recordIs` | | written as |
| --- | --- | --- |
| `text` | a book, a document, a letter | a work, with a copy |
| `image` | a photograph, a print, a drawing | one object, which shows a visual work of its own |
| `object` | another object | one object |

It is **not guessed**, by Dublin Core's names or otherwise: a reading without it is refused, in words.

### What the names are to a record

`role` says what the people, bodies, places or subjects of a field are to a record. What may be said depends on
the kind of name and on what a record is:

| | `text` | `image` | `object` |
| --- | --- | --- | --- |
| `person`, `body` | `maker`, `about` | `maker`, `shown`, `about` | `maker` |
| `place` | `about` | `shown`, `about`, `made-at` | `made-at` |
| `subject` | `about` | `shown`, `about` | refused |

- `maker`: made it. `shown`: is shown in it. `about`: is what it is about. `made-at`: is where it was made.
- For an image, **what it shows and what it is about are two things**: a portrait shows its sitter; a cartoon may
  be about someone it does not show.
- A building, or another named thing, is given as a place or as a subject, whichever the field's values are
  written like, and can be said to be shown.
- Where **more than one** may be said, `role` must be given: nothing is assumed. Where only one may, it need not
  be. A `genre` classifies the record and is asked nothing.
- An object that is neither an image nor a text has nowhere to say what it is about: the model says that through
  a visual or a textual work, and none is invented. A field of subjects is refused for it, with the ways out (say
  the records are images or texts, make the field a note, or leave it unread).

Names of two roles are gathered in **contexts of their own**, so that one row of the
[output profile](../output/#the-output-profile) never answers for both. Makers (and, of places and subjects, what
a record is about) are in the context named above; each other role adds its word: `photographspersonshown`,
`photographspersonabout`, `photographsplaceshown`, `photographsplacemadeat`, `photographssubjectshown`. A context
says how a name is read and what it is to a record, not who it is: one person named as a maker and as a sitter
is one entity.

### The number of another record

A field that is `reference` holds the number of **another record of the project**: a photograph's row that gives
the reference of the archive's file its print is kept in. Any number of fields may be one, and a value may hold
several (`separator`). No names are gathered from it and it makes no context. When the output is written, each
number that is a record's becomes [a link between the two documents](../output/#the-output-profile); a number no
record has is kept as a note.

### What else a field can be

Beside the number, the title, the date, the names and a note, a field can be said to be any of these, each a thing
[Linked Art's model](https://linked.art/model/) has a place for:

| `is` | Of a record that is | |
| --- | --- | --- |
| `other-number` | any | **another number of the record**: an accession number, an old number. Any number of fields. It is written as an identifier beside the record's own, called what its field is called. It never names the record, it gathers no names, and [a link](#the-number-of-another-record) is not looked up against it |
| `material` | `image`, `object` | **what it is made of**. Names: gathered in a context of their own (`photographsmaterial`), matched as a kind of thing is, and written as the object's materials |
| `technique` | `image`, `object` | **how it was made**. Names, as materials are (`photographstechnique`), written as the technique of the object's production |
| `location` | any | **where it is kept**: a place, a room, a box |
| `collection` | any | **the collection or series it belongs to**. A value may hold several |
| `language` | `text` | **the language of the text**, by its name in English or its code (`English`, `en`). A value may hold several |
| `iiif-manifest` | any | a web address: **a IIIF manifest** of it |
| `iiif-image` | any | a web address: **a IIIF image service** of it |
| `image-file` | any | a web address: **an image file** of it |
| `web-page` | any | a web address: **a web page about it** |

Any number of fields may be a web address, and a value may hold several (`separator`). A material and a technique
are divided only where a `separator` is given: "oil on canvas" is one value. A kind said of some records and
given for another is refused in words. A field that is a number, a place it is kept, a collection, a language or
a web address gathers no names and makes no context.

**No request is made to any web address**, by a dry run or by a writing: a value is looked at, and counts as an
address when it is absolute, begins `http://` or `https://`, and holds no space. One that does not is counted by
the dry run and kept as a note when the output is written.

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
  "kinds": [ { "is": "number", "says": "the record's number", "name": false, "manner": false, "several": false, "group": "The record itself", "recordKinds": null },
             { "is": "material", "says": "what it is made of (materials)", "name": true, "manner": false, "several": true, "group": "Names, gathered and matched", "recordKinds": ["image", "object"] } ],
  "recordIs": null,
  "recordKinds": [ { "is": "image", "says": "an image (a photograph, a print, a drawing)" } ],
  "roles": [ { "recordIs": "image", "kind": "person", "role": "shown", "says": "is shown in it" } ]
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
| `kinds` | array | what a field can be said to be, in the order to offer it, each with the words for it, whether it is a kind of name (`name`), whether how names are written is asked of it (`manner`), and whether a value may hold several, divided by a mark (`several`) |
| `recordIs` | string or null | what a record is, for a source already read; `null` for a waiting file: it is not guessed |
| `recordKinds` | array | what a record can be said to be, with the words for each |
| `roles` | array | what names may be to a record: one entry for each kind of record, kind of name and role that may be said of them, in the order to offer, with the words for it. A kind of name with one entry for a kind of record is not asked; one with none cannot be read in such a record |

**Dublin Core.** Where the fields are named as Dublin Core's elements are, the choices arrive filled in:
`identifier` the number, `title`, `date` (or `created`), `creator` and `contributor` people, `publisher` a body,
`subject`, `coverage` (or `spatial`) a place, `type` a kind of thing, `description` a note. The names are
recognised with `dc:` or `dcterms:` before them, in XML that names Dublin Core's namespace (an `oai_dc` record),
or bare where three or more are there and one is `identifier`, `creator`, `contributor` or `coverage`. They are a
starting point: Dublin Core does not say whether a creator is a person or a body, nor how names are written. A
creator, a contributor and a publisher arrive as `maker`, which is those elements' own meaning. What a record is,
and what its subjects and places are to it, are not filled in.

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
  "names": [ { "kind": "person", "role": "maker", "distinct": 3, "occurrences": 402 }, { "kind": "person", "role": "shown", "distinct": 94, "occurrences": 253 },
             { "kind": "place", "role": "shown", "distinct": 41, "occurrences": 380 } ],
  "first": [
    { "number": "P1", "title": "Harvest", "date": "1934", "year": "1934",
      "names": [ { "kind": "person", "role": "maker", "values": ["Fenn, Ada"] }, { "kind": "person", "role": "shown", "values": ["Brook, Tom", "Alder, Mary"] },
                 { "kind": "place", "role": "shown", "values": ["Bath"] } ] }
  ],
  "longest": [ { "field": "Sitters", "kind": "person", "values": ["Waterfield, Derick Humphrey"] } ],
  "references": [ { "field": "Archive ref", "records": 120, "distinct": 31, "examples": ["QP/2/1", "QP/2/4"], "found": 30, "notFound": ["QP/77"] } ],
  "addresses": [ { "field": "Scan", "kind": "image-file", "records": 300, "values": 312, "notAddresses": 2, "notAddressExamples": ["not yet scanned"] } ]
}
```

| Field | |
| --- | --- |
| `rows`, `records` | records in the file, and how many would be read |
| `noNumber`, `noNumberExamples` | records with nothing in the number's field, which are not read; the first few by their place (`row 57`, counting the row of names as row 1; `record 57` for XML) |
| `repeated`, `repeatedExamples` | records whose number an earlier record has, which are passed over; the first few such numbers |
| `noYear`, `noYearExamples` | records whose date holds no four-figure year; the first few such dates. The date is still kept as written |
| `names[]` | the names of each kind and each role: how many different, and how many times a record names one |
| `first[]` | the first twenty records as read, with their names as divided, by kind and role |
| `longest[]` | the ten longest values of each field of names, each as it would be read: where one is plainly several names, the mark that divides them is not the one given |

| `references[]` | for each field of other records' numbers: `records` with one, `distinct` different numbers (a capital and a small letter are one), the first few as `examples`; and `found` and `notFound` |

| Field | |
| --- | --- |
| `addresses[]` | for each field of web addresses: its `kind`, `records` with a value, `values` (each counted after the field's mark has divided it), and `notAddresses`, how many of them are not an address on the web as they stand, with the first ten as `notAddressExamples`. No address is asked for |

`found` and `notFound` say whether the numbers **are** records', and only where there are records to look in: for
a file tried with `project` (a project the asker is in), or a source of a project, where the project holds
records of **other** sources. `found` is how many of the different numbers are the number of such a record, as
collected; `notFound` the first ten that are not. Otherwise both are `null`: the counts then say what the field
holds and claim nothing more. A source added to the project later is not counted here, and is linked to all the
same when the output is written.

`400` where the reading cannot stand (no number, two numbers, two titles or dates, a field the file lacks or named
twice, a kind that is not one, what a record is not said, a role not said where more than one may be, or one that
may not be said of that kind of name in that kind of record), in words.

## A source that is read this way

### `GET /v1/projects/{project}/sources/{system}/reading`

For a reviewer. The source's file described [as a waiting file is](#get-v1incomingreading), with `saved` `true`,
`preset` `saved`, `choices` the reading it is read by and `recordIs` what a record of it is. A reading saved
without either is shown with what it means: a record is a `text`, people and bodies are `maker`, places and
subjects `about`. `404` where the project has no such source read as a
person confirmed (a source of MARC or EAD is not).

### `POST /v1/projects/{project}/sources/{system}/reading/try`

For an operator. A dry run of another reading over the source's file, [as above](#post-v1incomingreadingtry).
Nothing is saved. Fields of other records' numbers are looked up among the project's other sources.

### `PUT /v1/projects/{project}/sources/{system}/reading`

For an operator. The body is [a reading](#a-reading). It becomes the source's rules, and the job
[`add-export`](../job-kinds/add-export/) is asked for: the source is read again **whole** by the new reading. The
answer is as for [a file added](../projects/#post-v1projectsprojectexports), with the job to follow.

- Names the source now yields that the project lacked are made, undecided; [`match-new`](../job-kinds/match-new/)
  decides them.
- **Nothing decided is touched.** A name the source no longer yields (its field is no longer read, or its values
  are now divided otherwise) stays recorded with any decision made on it, and is no longer in the source's records.
- A context the source no longer uses stays in the project's rules. Names said to be something else to a record
  than before (sitters once read as makers, now `shown`) are gathered in the context of that role, which has a row
  of its own in the output profile.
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
      { "field": "Sitters", "is": "person", "names": "surname-first", "separator": ";", "role": "maker" }
    ],
    "recordIs": "text"
  }
}
```

`record` and `readings` are what the collect reads by; `fields` is the reading as the person confirmed it, and
`recordIs` what a record is. Rules saved without `recordIs`, or without a field's `role`, mean what they meant: a
record is a text, people and bodies made it, places and subjects are what it is about. A
project whose rules hold `record` and `readings` at their top (one export of another make, read by rules written
by hand) is read by those as before: a source's own rules are used for that source alone.

## In the output

The source's [output profile](../output/#the-output-profile) is drafted with the reading decided: the number, the
title, the date, each field of names as the names matched from it, a note as a note, a field of other records'
numbers as a `link`, another number as an `identifier` with the field's name as its `label`, and a place it is
kept, a collection, a language and each kind of web address as the thing of that name
([the table's kinds](../output/#the-output-profile)); and each context with a place by its role (`maker` as those who made what the record
describes, `shown` as what it shows, `about` as what it is about, `made-at` as where it was made, a kind of thing
as what it is, a material as what it is made of, a technique as how it was made). So [`write-output`](../job-kinds/write-output/) writes the source's records with no one opening
the table; a person may then decide otherwise there.

**A text** is written as a work at `<system>/work/<number>` with a copy at `<system>/object/<number>/<copy>`: its
makers on its creation, its date on a publishing, what it is about as `about`.

**An image** is written as **one** `HumanMadeObject` at `<system>/object/<number>`, with no work and no copy: the
number and title on it, its notes, and a kind of thing as its classification. Its date is the time span of its
production (`produced_by`), which its makers `carried_out_by` and which `took_place_at` where it was made. It
`shows` a `VisualItem` at `<system>/image/<number>`, which `represents` who and what is shown and is `about` what
the image is about. These are the shapes of linked.art's pages on an object's
[production](https://linked.art/model/object/production/) and [aboutness](https://linked.art/model/object/aboutness/).

**Another object** is written as an image is, with no `VisualItem`.

What else was said is written where linked.art's examples put it:

| Said to be | Of an image or another object | Of a text |
| --- | --- | --- |
| another number | an `Identifier` on the object, beside its own, with the field's name as its `_label` | the same, on the work |
| what it is made of | `made_of`, each a `Material` | not said of a text: refused by the reading |
| how it was made | the `technique` of its production ([production](https://linked.art/model/object/production/)) | not said of a text: refused by the reading |
| where it is kept | its `current_location`, a `Place` written at `<system>/place/<name>`. An object has one: a second value is counted as not placed  | a copy for each value, with that place as its `current_location` |
| the collection or series | `member_of` a `Set` written at `<system>/set/<name>` | `part_of` a series that is a text of its own, at `series/<name>` |
| the language | not said of an object: refused by the reading | `language` on the work, among the languages linked.art publishes a term for; another value is counted as not placed |
| a web page about it | `subject_of` a text `digitally_carried_by` a `DigitalObject` that is a web page, of the format `text/html`, with the address as its `access_point` | the same, on each copy |
| a IIIF manifest | `subject_of` a text `digitally_carried_by` a `DigitalObject` that `conforms_to` the IIIF Presentation API, with the address as its `access_point` | the same, on each copy |
| an image file | `representation`: a `VisualItem` that is `digitally_shown_by` a digital image with the address as its `access_point` | the same, on each copy |
| a IIIF image service | `representation`: a `VisualItem` `digitally_shown_by` a digital image that is `digitally_available_via` a `DigitalService` which `conforms_to` the IIIF Image API, with the address as the service's `access_point` | the same, on each copy |

The four of the web are the shapes of linked.art's page on [digital integration](https://linked.art/model/digital/),
said of the object, as that page says them: of an image, the picture of the photograph is a `representation` of
the object, and the object's own visual work (`shows`) is not given a digital image. Of a text they are said of
the thing on the shelf, which is the object; a record with no copy on a shelf has them counted as not placed.
What an address alone does not say is left out and not guessed: which version of a IIIF API (the `format` of a
manifest and of a service in linked.art's examples), the media type of an image file, and the address of the
image itself behind a service.

A field of other records' numbers resolves to a library's work, to an archive's description where the archive is
written (`archive/set/…`, or `archive/item/…` for an item), or to `<system>/object/<number>` for a record of a
source of images or objects.
