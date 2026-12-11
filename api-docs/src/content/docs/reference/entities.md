---
title: Entities and search
description: A project's entities, listed, counted and found by name, and one search of its strings, entities and records.
sidebar:
  order: 4
---

An **entity** is what a project's names have been found to mean: a person, a body, a place, a subject. A **string**
is a name as a record writes it. Many strings stand on one entity.

Every request here names a person (`X-Acting-For`) who is at least a `reviewer` of the project. As for
[everything of a project](../projects/), a project the person has no role in is answered `404`.

| Method | Address | |
| --- | --- | --- |
| `GET` | [`/v1/projects/{project}/entities`](#list-entities) | its entities, a page at a time, or found by name |
| `GET` | [`/v1/projects/{project}/entity-counts`](#count-entities) | how many, by status and class |
| `GET` | [`/v1/projects/{project}/search`](#search-a-project) | its strings, entities and records, asked one question |

One entity, read whole and changed by hand, has [a page of its own](../entity/).

## Status and class

| `status` | |
| --- | --- |
| `provisional` | made from a string, with nothing outside the project yet found to be the same thing |
| `aligned` | found to be the same as at least one record of an authority file |
| `confirmed` | confirmed by a person |
| `merged` | merged into another entity, which now stands for it (`mergedInto`) |

`class` is one of `person`, `group`, `place`, `type`, `material`, `language`, `period`, `event`.

Both are written in lower case. Given in a query they are read without regard to case.

## List entities

### `GET /v1/projects/{project}/entities`

| Query | |
| --- | --- |
| `status` | optional: only entities of this status |
| `class` | optional: only entities of this class |
| `after` | optional: the `next` of the page before, for the page that follows |
| `limit` | optional: how many, 200 at most. 50 unless said; 100 unless said when `q` is given |
| `q` | optional: a name. See [by name](#by-name) |
| `clues` | optional: `true` to have the first thirty also say `placement` and `strings`, as [search](#search-a-project) does. For telling namesakes apart |

Without `q`, the entities come in the order of their identifiers, a page at a time. `next` is what to give as `after`
for the following page, and `null` on the last.

```json
{
  "items": [
    {
      "id": "https://data.example.org/library/person/k3v9x2mq",
      "label": "Gainsborough, Thomas, 1727-1788",
      "class": "person",
      "status": "aligned",
      "otherLabels": ["Gainsborough, Thomas"],
      "dates": "1727-1788",
      "identifiers": [
        { "source": "ulan", "uri": "http://vocab.getty.edu/ulan/500115200" },
        { "source": "loc", "uri": "http://id.loc.gov/authorities/names/n79145294" }
      ],
      "compound": false,
      "mergedInto": null,
      "placement": null,
      "strings": null
    }
  ],
  "next": "https://data.example.org/library/person/k3v9x2mq"
}
```

The identifiers in the examples on this page are made up.

| Field | Type | |
| --- | --- | --- |
| `id` | string | the entity's address: its identifier |
| `label` | string or `null` | its name; `null` where it has none yet |
| `class` | string | what kind of thing it is |
| `status` | string | how it stands |
| `otherLabels` | array of strings | the other names it is known by |
| `dates` | string or `null` | when it lived or was active, as a person should read it |
| `identifiers[]` | array | the authority records it has been found to be the same as: `source` (the file's short name) and `uri` |
| `compound` | boolean | whether it is a compound heading's own concept, put together from the heading's parts |
| `mergedInto` | string or `null` | the entity that stands for it now, when it has been merged |
| `placement`, `strings` | | `null` unless `clues` was asked for; see [search](#search-a-project) for what they say |

### By name

With `q`, the answer is instead the entities whose names are **nearest to it, nearest first**: first those the
matcher itself would find for that name, then any whose names contain it. `status` and `class` narrow what was found.
It is not paged: `next` is always `null`, and `limit` (100 unless said) is how many are looked for *before* the
narrowing, so a narrowed answer may hold fewer.

## Count entities

### `GET /v1/projects/{project}/entity-counts`

One figure for each pair of status and class the project has entities of. Add them up for a status, a class, or the
whole project. Pairs with none are left out.

```json
[
  { "status": "aligned", "class": "person", "count": 19530 },
  { "status": "provisional", "class": "person", "count": 9897 },
  { "status": "aligned", "class": "place", "count": 2166 }
]
```

## Search a project

### `GET /v1/projects/{project}/search?q=…`

One question, asked of three things and answered apart, so that the caller need not guess which was meant:

- the project's **strings**, as its records write them;
- its **entities**, by name;
- its **records**, by title or number.

The authority files are not searched here.

`q` is trimmed, and must be two characters or more.

```json
{
  "query": "gainsborough",
  "strings": [
    {
      "id": 5956,
      "text": "Gainsborough's House",
      "context": "publisher",
      "field": "publisher",
      "records": 17,
      "method": "exact-name",
      "entity": "https://data.example.org/library/group/p7c2w8nd"
    }
  ],
  "moreStrings": false,
  "entities": [
    {
      "id": "https://data.example.org/library/place/h4t6r1zb",
      "label": "Gainsborough",
      "class": "place",
      "status": "aligned",
      "otherLabels": [],
      "dates": null,
      "identifiers": [{ "source": "tgn", "uri": "http://vocab.getty.edu/tgn/7011383" }],
      "compound": false,
      "mergedInto": null,
      "placement": "Lincolnshire, England",
      "strings": 2
    }
  ],
  "records": [
    {
      "system": "library",
      "id": "12345",
      "title": "Gainsborough and his circle",
      "date": "1986",
      "url": "https://catalogue.example.org/record/12345",
      "strings": [
        { "id": 5956, "context": "publisher", "field": "publisher", "text": "Gainsborough's House" }
      ]
    }
  ]
}
```

| Field | Type | |
| --- | --- | --- |
| `query` | string | what was searched for, trimmed |
| `strings[]` | array | 40 at most, the shortest first |
| `strings[].id` | integer | the string's number |
| `strings[].text` | string | the string, as the records write it |
| `strings[].context` | string | the kind of field it was found in, by its key |
| `strings[].field` | string | that field named for a person, where the project's rules name it; else the key |
| `strings[].records` | integer | how many records it stands in |
| `strings[].method` | string or `null` | how it stands: see below |
| `strings[].entity` | string or `null` | the entity it stands on, where it stands on one |
| `moreStrings` | boolean | `true` when 40 were given and there may be more |
| `entities[]` | array | 20 at most, as in [the list](#list-entities), with `placement` and `strings` for the first twelve |
| `entities[].placement` | string or `null` | for a place, where it is, where an authority record says |
| `entities[].strings` | integer or `null` | how many of the project's strings stand on it; 200 at most are counted |
| `records[]` | array | 15 at most |
| `records[].system` | string | the source system the record came from, by its key |
| `records[].id` | string | the record's own identifier in that system |
| `records[].title`, `.date` | string or `null` | as the record gives them |
| `records[].url` | string or `null` | its page in its own system, where the project's rules say how such an address is made |
| `records[].strings[]` | array | up to twelve of the strings in it |

Two kinds of entity are **left out** of `entities`: one merged into another, and a waiting string's own empty
placeholder when that string is among `strings` (it would be the same thing found twice).

### How a string stands

| `method` | |
| --- | --- |
| `null` | not decided |
| `queued` | it waits for a person |
| `minted` | nothing was found for it: it stands on a placeholder of its own |
| `human` | a person decided |
| `not-a-name` | a person decided it is not a name |
| `imported` | decided by an import |
| anything else | the rule that decided it (`exact-name`, `vote`, `override`, …) |

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; a `status` or `class` there is not; a `q` to search for shorter than two characters |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it |
