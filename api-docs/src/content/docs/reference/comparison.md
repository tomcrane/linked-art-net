---
title: Compare and merge
description: Entities side by side with what tells them apart, and the two answers a person gives of them, one thing or two.
sidebar:
  order: 6
---

Two entities of one name may be one thing found twice, or two things. A person tells by reading what stands on each.
This is the read that sets them side by side, and the two answers.

Every request here names a person (`X-Acting-For`) who is at least a `reviewer` of the project. A project the person
has no role in is answered `404`.

| Method | Address | |
| --- | --- | --- |
| `GET` | [`/v1/projects/{project}/comparison?ids=…`](#compare-entities) | the entities, side by side |
| `POST` | [`/v1/projects/{project}/merges`](#merge-into-one) | they are one thing |
| `POST` | [`/v1/projects/{project}/entity/two-things`](#two-things) | they are two things |

## Compare entities

### `GET /v1/projects/{project}/comparison?ids=…`

`ids` is the entities' identifiers, comma-separated and encoded, twenty at most. They come back in the order asked,
each once. An identifier that is not one of the project's entities is left out; one that was merged away is given as
the entity that now stands for it.

:::caution[The back end may call out]
Where an entity holds an identifier the back end has no record of, the identifier's live source (Wikidata, ULAN, the
Library of Congress, LUX) is asked what it is, so that a person can see a dead or mistaken identifier before it
follows a merge. Six at most are asked for one answer, the answers are kept, and none is asked while the back end is
[in maintenance](../state/#maintenance). An answer can therefore take some seconds the first time.
:::

```json
{
  "entities": [
    {
      "id": "https://data.example.org/library/place/h4t6r1zb",
      "label": "Gainsborough",
      "class": "place",
      "status": "aligned",
      "otherLabels": ["Gainsborough (England)"],
      "dates": null,
      "placement": "Lincolnshire, England",
      "strings": 2,
      "waiting": 0,
      "records": 14,
      "byRecord": 0,
      "sample": [
        { "id": 811, "text": "Gainsborough", "context": "place", "field": "place of publication", "records": 13 }
      ],
      "identifiers": [
        { "source": "tgn", "uri": "http://vocab.getty.edu/tgn/7011383", "says": "Gainsborough: inhabited place, Lincolnshire" }
      ],
      "identifierCount": 1
    }
  ],
  "suggested": "https://data.example.org/library/place/h4t6r1zb",
  "classesDiffer": false
}
```

The identifiers and names in the example are made up.

| Field | Type | |
| --- | --- | --- |
| `entities[]` | array | the entities |
| `entities[].id`, `.label`, `.class`, `.status`, `.otherLabels`, `.dates` | | as in [the list](../entities/#list-entities) |
| `entities[].placement` | string or `null` | for a place, where it lies, where an authority record says |
| `entities[].strings` | integer | how many strings stand on it; 1,000 at most are counted |
| `entities[].waiting` | integer | how many of those still wait for a person |
| `entities[].records` | integer | how many records its strings are in; the first forty strings are counted |
| `entities[].byRecord` | integer | how many records were decided onto it one by one |
| `entities[].sample[]` | array | its strings in most records, six at most: `id`, `text`, `context`, `field`, `records` |
| `entities[].identifiers[]` | array | its identifiers, sixteen at most: `source`, `uri` and `says` |
| `entities[].identifiers[].says` | string or `null` | what the identifier is: from the back end's own record, from a Wikidata item that gives it, or from its live source asked just now. `null` when nothing is known of it |
| `entities[].identifierCount` | integer | how many identifiers it holds in all |
| `suggested` | string or `null` | the one suggested to keep if they are one thing |
| `classesDiffer` | boolean | whether they are of different classes, so that the merged entity's class has to be chosen |

`suggested` is one a person has confirmed; failing that the one in most records; then the one with more identifiers;
then the one with most strings. It is a suggestion: the person chooses.

## Merge into one

### `POST /v1/projects/{project}/merges`

```json
{
  "into": "https://data.example.org/library/place/h4t6r1zb",
  "entities": ["https://data.example.org/library/place/q8m3k5yw"],
  "label": "Gainsborough (Lincolnshire)",
  "class": null,
  "leave": ["https://lux.collections.yale.edu/data/place/00000000-0000-0000-0000-000000000000"]
}
```

| Field | Type | |
| --- | --- | --- |
| `into` | string | the entity kept: it stands for all of them afterwards |
| `entities` | array of strings | the entities to merge into it |
| `label` | string, optional | the kept entity's label afterwards; its present one when left out. Every other label is kept as another name |
| `class` | string, optional | the merged entity's class, used where the entities differ |
| `leave` | array of strings, optional | identifiers to leave out: each is taken off whichever of the entities holds it, and does not go to the one kept |

**There is no way back from a merge.** Strings, names and identifiers follow to the one kept, and the old identifiers
keep resolving to it.

Answered `200` as [any change to an entity](../entity/#change-an-entity): `id` is the entity kept, `said` a sentence
for the person.

If one of several merges is refused after others were made, the answer is `409` and its `detail` ends with which
were made: read the comparison again before trying again.

## Two things

### `POST /v1/projects/{project}/entity/two-things`

```json
{
  "id": "https://data.example.org/library/group/p7c2w8nd",
  "other": "https://data.example.org/library/group/r2n9d4xa",
  "why": "the gallery in London and the gallery in New York"
}
```

A note is left on each entity naming the other, with `why` where it is given, and the pair leaves the list of
entities that may be one thing. Nothing else about either changes. `why` is optional; it is for the next person.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; no entity named |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it |
| `409` | fewer than two of the project's entities; a pair that is not two; a merge refused, with why |
| `503` | a merge or "two things" asked while the back end is [in maintenance](../state/#maintenance) |
