---
title: Other lists
description: What the desk set aside, the spellings of one thing, what was decided by hand, the findings for the cataloguers, and the overrides as a file.
sidebar:
  order: 9
---

Lists a person works from beside the desk. All need a `reviewer`; a project the person has no role in is answered
`404`. What changes something is refused with `503` while the back end is
[in maintenance](../state/#maintenance).

## Set aside

### `GET /v1/projects/{project}/set-aside`

What could not be decided at the desk as it stood, by the way out the reviewer took. A string here is **still
undecided**. One set aside as `mixed` or with a question is out of the desk's lists and their counts until it is
decided or put back in its place; one skipped with no reason still waits at the desk, at the back.

```json
{
  "mixed": [
    { "id": 5120, "text": "Smith, John", "context": "persauthorfull", "field": "personal author", "records": 14,
      "said": "the engraver in the sale catalogues, the dealer in the rest", "by": "olga", "at": "2026-11-23T10:02:00Z" }
  ],
  "questions": [],
  "skipped": [],
  "skippedTotal": 0,
  "reported": [
    { "entity": { "id": "k2x9wq4h", "label": "Wallington", "class": "place", "status": "aligned" }, "report": "this is the house, not the London district" }
  ]
}
```

| Field | |
| --- | --- |
| `mixed` | strings whose records mean different things by them: each wants deciding record by record |
| `questions` | strings set aside with a question: `said` is what would settle it |
| `skipped`, `skippedTotal` | strings skipped with no reason: the latest hundred, and how many there are |
| `reported` | entities a reviewer, at a card, saw to be wrong. Put right on [the entity](../entity/), then marked with `POST entity/report-dealt` |

## Variants

### `GET /v1/projects/{project}/variants?seed=…`

Every spelling of one thing in one answer. `seed` is a string or a word; the strings containing its most distinctive
word (`word`) are given by the entity each stands on now. That grouping is the store's present state, not a
judgement.

```json
{
  "word": "agnew",
  "limit": 200,
  "groups": [
    {
      "entity": { "id": "p7c2m1xa", "label": "Thomas Agnew & Sons", "class": "group", "status": "aligned" },
      "identifiers": [{ "source": "ulan", "uri": "http://vocab.getty.edu/ulan/500447230" }],
      "strings": [{ "id": 811, "text": "Agnew's", "context": "publisher", "field": "publisher", "occurrences": 212, "method": "rule" }]
    },
    { "entity": null, "identifiers": [], "strings": [{ "id": 9920, "text": "Thos. Agnew & Sons Ltd", "context": "publisher", "field": "publisher", "occurrences": 3, "method": null }] }
  ]
}
```

The group with no `entity` is the undecided. `limit` strings at most are given, alphabetically: narrow the word to
see the rest. To find identifiers to attach, [search the authority files](../entity/).

### Say that several strings are one thing

### `POST /v1/projects/{project}/variants/cluster`

```json
{ "strings": [811, 9920], "entity": "p7c2m1xa", "newLabel": null, "identifiers": [], "note": "London dealers, from 1817", "anyField": false }
```

| Field | |
| --- | --- |
| `strings` | the strings that are one thing |
| `entity` | the entity they belong to; or |
| `newLabel` | the label of a new local authority made for them |
| `identifiers` | addresses of authority records to attach to it |
| `note` | kept with the decision |
| `anyField` | `true`: the spellings always mean this in any field of the project. `false`: only in the fields these strings came from (a name in another field may be someone else) |

The grouping becomes a person's decision that no run changes. Answered with the entity's `id` and what was done:

```json
{ "id": "p7c2m1xa", "said": "2 string(s) clustered into Thomas Agnew & Sons." }
```

`409` with the reason in `detail` when the library refuses (no string named, neither an entity nor a label).

## Decided by hand

### `GET /v1/projects/{project}/by-hand`

What people decided at the desk, the earliest first, each beside what the rules would do with the string **now** if
no one had decided it. The rules are asked without the project's own entities, so that what a decision made does not
answer for itself. Nothing is changed by this reading; every string listed is evaluated, so it takes some seconds.

| Query | |
| --- | --- |
| `by` | optional: one reviewer's decisions. Everyone's when left out, or when no such reviewer has decided anything |
| `skip` | how many decisions come before the first wanted |
| `limit` | 100 unless said, and at most |
| `differing` | `true` to leave out the decisions the rules agree with |

```json
{
  "reviewers": [{ "login": "olga", "count": 412, "first": "2026-11-07T09:12:00Z", "last": "2026-12-02T16:40:00Z" }],
  "by": null, "total": 412, "skip": 0, "read": 100, "agreeing": 71,
  "items": [
    {
      "string": { "id": 4411, "text": "Gray, Robert", "context": "persauthorfull", "field": "personal author" },
      "records": 2, "at": "2026-11-07T09:12:00Z", "who": "olga",
      "chosen": "entity",
      "entity": { "id": "h3d9k2qv", "label": "Gray, Robert, 1762-1834", "class": "person", "status": "aligned" },
      "identifiers": [{ "source": "loc", "uri": "http://id.loc.gov/authorities/names/n85800000" }],
      "agrees": false, "mark": "≠",
      "says": "The rules alone would accept \"Gray, Robert, 1942-\": another record of a source this entity has an identifier from.",
      "rulesUri": "http://id.loc.gov/authorities/names/n79100000", "rulesSource": "loc"
    }
  ]
}
```

| Field | |
| --- | --- |
| `total` | how many decisions there are, of `by` or of everyone |
| `read`, `agreeing` | how many were read for this answer, and how many of those the rules agree with |
| `items[].chosen` | `entity` (with `entity` and its `identifiers`), `not-a-name`, or `by-record` (decided record by record) |
| `items[].agrees` | the rules alone choose the same |
| `items[].mark`, `.says` | what the rules would do, as a sign (`=` the same, `≠` another, `?` nothing to compare, `·` nothing to say against it, `!` could not be read) and a sentence |
| `items[].rulesUri`, `.rulesSource` | the record the rules would choose, where the sentence names one of an authority file |

## For the cataloguers

### `GET /v1/projects/{project}/findings`

Things a source record could say better, noticed while its strings were being decided. A row is one finding on one
record; a record's rows come together. `status` is `open` (unless said), `sent`, `mended`, `declined` or `all`; 500
rows at most.

```json
{
  "showing": "open",
  "counts": { "open": 12, "sent": 40, "mended": 3 },
  "items": [
    {
      "id": 77, "system": "library", "systemName": "Library catalogue", "record": "0875770584", "recordUrl": null,
      "title": "More marine paintings and drawings in the Peabody Museum", "date": "1979",
      "field": "publisher", "fieldName": "publisher", "value": "S", "kind": "not a name",
      "suggestion": null, "why": "a stray letter or number where a name should be", "string": 6120,
      "raisedBy": "olga", "raisedAt": "2026-11-22T11:00:00Z",
      "status": "open", "statusBy": null, "statusAt": null, "note": null
    }
  ],
  "joinedNames": [{ "written": "Burne-Jones", "reviewer": "olga", "addedAt": "2026-11-20T09:00:00Z" }]
}
```

`joinedNames` are not the catalogue's errors: names that have their hyphen in the catalogue, where the export wrote
it as the mark that breaks a heading into its subdivisions. Each was said at the desk to be one name, and is read so.

### Mark a finding

### `POST /v1/projects/{project}/findings/status`

```json
{ "id": 77, "status": "mended", "note": "corrected in the catalogue" }
```

`mended` (the record has been corrected), `declined` (it is right as it is, or will not be changed) or `open`
(again). Answers `{ "id": "77", "said": "Marked as mended." }`. `404` for no such finding; `409` for a word that is
no status.

### Take the open findings to send

### `POST /v1/projects/{project}/findings/send`

No body. Answers `{ "items": [ … ] }`, the open rows, and marks each `sent` with the date: for a cataloguer who
works from a file, which the front end makes from them. The back end sends nothing anywhere.

### Take back a joined name

### `POST /v1/projects/{project}/findings/unjoin`

```json
{ "name": "Burne-Jones" }
```

The name is no longer kept as one, and its headings are read again, broken at the mark as the rules alone break
them. Answers what was done in `said`.

## The overrides, as a file

### `GET /v1/projects/{project}/overrides`

Every spelling a person said always means one thing, as JSON in the shape of the house rules file the overrides
first came from: the curated file as an output of review.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; no `seed` |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it; no such finding or entity |
| `409` | the library refuses, in its own words (`detail`) |
| `503` | changed while the back end is [in maintenance](../state/#maintenance) |
