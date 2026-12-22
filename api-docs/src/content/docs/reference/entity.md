---
title: One entity
description: Everything known of one entity in one answer, a search of the authority files, and the twelve things a person may do to an entity by hand.
sidebar:
  order: 5
---

What a page about one entity needs: one read that carries everything known of it, and one request for each thing a
person may do to it. The [list and the search](../entities/) find the entity; this is what follows.

Every request here names a person (`X-Acting-For`) who is at least a `reviewer` of the project. A project the person
has no role in is answered `404`.

| Method | Address | |
| --- | --- | --- |
| `GET` | [`/v1/projects/{project}/entity?id=…`](#read-an-entity) | the entity, whole |
| `GET` | [`/v1/projects/{project}/entity/pulled?id=…`](#what-its-identifiers-link-to) | what its identifiers link to at one step |
| `GET` | [`/v1/projects/{project}/entity/written?id=…`](#its-document-in-the-output) | its document in the newest written output |
| `GET` | [`/v1/projects/{project}/authority-search?q=…`](#search-the-authority-files) | records of the authority files, by name |
| `POST` | [`/v1/projects/{project}/entity/{act}`](#change-an-entity) | one change, by hand |

An entity's identifier is an address, so it is given in the query (`id`, encoded) or in the request's body, never as
part of the path.

## Read an entity

### `GET /v1/projects/{project}/entity?id=…`

Nothing is fetched from outside to answer: what the sources said is what they said when last
[pulled](#pull). The identifiers and names in the example are made up.

```json
{
  "id": "https://data.example.org/library/group/p7c2w8nd",
  "label": "Gainsborough's House",
  "class": "group",
  "status": "aligned",
  "otherLabels": ["Gainsborough's House Society"],
  "setAsideLabels": [],
  "dates": null,
  "nationalities": [],
  "roles": [],
  "createdAt": "2026-11-02T09:14:00Z",
  "run": "r-20261102-0914",
  "mergedInto": null,
  "compound": false,
  "placeholder": false,
  "identifierSets": [
    {
      "about": "museum in Sudbury, Suffolk",
      "identifiers": [
        {
          "source": "wikidata", "uri": "http://www.wikidata.org/entity/Q0000001", "method": "exact-name",
          "confidence": 0.95, "inStore": true, "label": "Gainsborough's House",
          "says": "museum in Sudbury, Suffolk", "dates": null, "givenBy": null, "canPull": true
        }
      ]
    }
  ],
  "strings": [
    {
      "id": 5956, "text": "Gainsborough's House", "context": "publisher", "field": "publisher",
      "fieldAbout": null, "occurrences": 17, "method": "exact-name", "reviewer": null,
      "decidedAt": "2026-11-02T09:14:00Z"
    }
  ],
  "parts": [],
  "byRecord": [],
  "inRecords": [
    {
      "string": 5956, "text": "Gainsborough's House", "context": "publisher", "field": "publisher",
      "records": [
        {
          "id": "12345", "title": "Gainsborough and his circle", "date": "1986", "element": "publisher",
          "fields": [{ "name": "publisher", "values": ["Gainsborough's House"] }]
        }
      ]
    }
  ],
  "waitingUnderName": [],
  "ownWaiting": [],
  "waitingToDecide": [],
  "connected": [],
  "checks": [],
  "report": null,
  "position": null,
  "sources": [{ "source": "wikidata", "uri": "http://www.wikidata.org/entity/Q0000001", "pulled": null }],
  "history": []
}
```

#### The entity itself

| Field | Type | |
| --- | --- | --- |
| `id`, `label`, `class`, `status`, `dates`, `mergedInto`, `compound` | | as in [the list](../entities/#list-entities) |
| `otherLabels` | array of strings | the other names it is known by, on which strings may be matched to it |
| `setAsideLabels` | array of strings | names a source gives it that a person has [set aside](#name-aside): kept, and nothing is matched on them |
| `nationalities`, `roles` | arrays of strings | where a source gives them |
| `createdAt` | time | when it was made |
| `run` | string or `null` | the run that made it, where a run did |
| `placeholder` | boolean | `true` when it is provisional and holds no identifier. **What is changed on a placeholder by hand is lost when the rules are next run.** Decide its strings instead; say so to the person |

#### What it is aligned to

`identifierSets[]` gathers the identifiers that cite one another. One set is the ordinary case. Two sets that say
different things in `about` are the sign of an entity aligned to two different things.

| Field | Type | |
| --- | --- | --- |
| `about` | string or `null` | what the set describes, in a few words, where one of its records says |
| `identifiers[].source` | string | the authority file, by its short name |
| `identifiers[].uri` | string | the record's address |
| `identifiers[].method` | string | how it came to be held: a rule's name, or `human` |
| `identifiers[].confidence` | number | how sure the rule was, 0 to 1 |
| `identifiers[].inStore` | boolean | whether the back end holds the record itself |
| `identifiers[].label` | string or `null` | the record's own heading, where the back end holds it |
| `identifiers[].says` | string or `null` | what the record is, in a few words |
| `identifiers[].dates` | string or `null` | the record's dates, where `says` does not already give them |
| `identifiers[].givenBy` | object or `null` | where the back end does not hold the record: the held record (`source`, `uri`, `says`) that gives this identifier as its own |
| `identifiers[].canPull` | boolean | whether the live source can be asked what it is |

#### What it stands for

| Field | Type | |
| --- | --- | --- |
| `strings[]` | array | the strings that stand on it: `id`, `text`, `context`, `field`, `fieldAbout` (what the field holds, where the project's rules say), `occurrences`, `method` ([how it stands](../entities/#how-a-string-stands)), `reviewer` and `decidedAt` |
| `parts[]` | array | for a compound heading, its parts: `id`, `text`, `context`, `method` (`null` when undecided) and the `entity` the part stands on (`id`, `label`, `class`, `status`) |
| `byRecord[]` | array | records decided onto it one by one, where one spelling means different things in different records: `string` (`null` when no longer collected), `text`, `field`, `record` |
| `inRecords[]` | array | some of the records its strings were seen in, the most frequent strings first, eight records at most and none twice. A record of one of its strings that was decided by itself onto another entity
is left out (one spelling may be two people); the records decided by themselves onto this entity are added, under the
string they are of (four strings, three records each, at most). Each record: `id`, `title`, `date`, `element` (where in the record the string came from) and `fields[]`, the record's fields that name things |

#### What waits for a person

| Field | Type | |
| --- | --- | --- |
| `waitingUnderName[]` | array | strings that bear its name and wait, on other entities than this: `id`, `text`, `context`, `field` |
| `ownWaiting[]` | array | its own strings that wait |
| `waitingToDecide[]` | array | strings that bear its name and wait, each with what tells whether it is this entity. Empty for a placeholder and for a merged entity |
| `waitingToDecide[].records` | integer | how many records the string stands in |
| `waitingToDecide[].exampleTitle`, `.exampleDate`, `.exampleAlso` | string or `null` | one of those records, and something else it says to tell by |
| `waitingToDecide[].qualifier` | string or `null` | what the string says of itself beyond the name |
| `waitingToDecide[].rank` | integer or `null` | where this entity stands among the rules' candidates for the string, 1 the first; `null` when it is not among them |
| `waitingToDecide[].candidates` | integer | how many candidates the rules have |
| `waitingToDecide[].first` | string or `null` | the first candidate's name, when it is not this entity |
| `checks[]` | array | the checks whose lists it is on: `check` (`away`, `duplicates`, `notnames`, `namesakes`, `thin` or `cited`), `title`, `says`, and for `duplicates` the two `entities` that may be one. The lists take some seconds to make: the first asking begins them and is answered with none |
| `report` | string or `null` | what a reviewer reported wrong with it, until someone says it is [dealt with](#report-dealt) |

#### What else is known

| Field | Type | |
| --- | --- | --- |
| `connected[]` | array | how a body stands to others, as kept among the project's families of names: `says` (the relation in words, to follow "This body"), `other` (the other's entity, where the project has one), `otherLabel`, `when`, `note`, `checked`, `source`, `family`. Nothing is joined or decided by it |
| `position` | object or `null` | where it is, for a map: `lat`, `long`, `near` (when these are another place's coordinates, that place) and `approximate` |
| `sources[]` | array | its identifiers that have a live record to ask: `source`, `uri`, and `pulled`, what it said when last asked (`null` when never) |
| `sources[].pulled` | object | `at`, `label`, `description`, `aliases`, `facts[]` (`key`, `value`, `url`), `extract` with `extractFrom` and `extractUrl`, `picture`, `lat`, `long`, `selfEcho` (the source only repeats what this project gave it; `note` says so), `note`, `hasAnything` |
| `sources[].pulled.picture` | object or `null` | `fileName`, `filePage`, `thumbUrl`, `attribution`. **Show `attribution` wherever the picture is shown**: its licence requires it |
| `history[]` | array | what people have done to it and to its strings, and their notes, newest first: `at`, `who`, `text`, and `string` when it was a string's decision |

## What its identifiers link to

### `GET /v1/projects/{project}/entity/pulled?id=…`

More about an entity from what its identifiers link to at one step, read from the store alone: nothing is asked of an
outside service and nothing is written. It is a check as much as a view: a wrong identifier shows in what it brings.

- `from`: the Wikidata records the statements were read in: one the entity holds, or one that gives an identifier it
  holds.
- `facts`: each kind of statement whose value is another item (`occupation`, `bornIn`, `diedIn`, `workedIn`,
  `educatedAt`, `employer`, `memberOf`, `parent`, `replaces`, `replacedBy`, `within`, `country` and others), with
  `says`, the words that read before its values, and `values`. A value has its `label` and `uri` at the source, and
  `entityId` and `entityLabel` where the project has an entity of its own for it.
- `latitude`, `longitude`, `placeKind`, `within`: for a place, from its gazetteer record.
- `credit`: whose the statements are. The identifiers in the example are made up.

```json
{
  "from": [{ "label": "Thomas Example", "uri": "http://www.wikidata.org/entity/Q00000001" }],
  "facts": [
    { "kind": "occupation", "says": "occupation", "values": [{ "label": "painter", "uri": "http://www.wikidata.org/entity/Q00000002" }] },
    { "kind": "bornIn", "says": "born in", "values": [{ "label": "Sudbury", "uri": "http://www.wikidata.org/entity/Q00000003",
      "entityId": "https://data.example.org/library/place/k3m9x2aa", "entityLabel": "Sudbury (Suffolk)" }] }
  ],
  "credit": "Statements as Wikidata gives them (CC0), read from the copy this workbench holds; a place's position from the Getty Thesaurus of Geographic Names."
}
```

## Its document in the output

### `GET /v1/projects/{project}/entity/written?id=…`

Where the entity stands in the newest folder of the project's [output](../output/) whose index is made.

```json
{ "folder": "first", "written": "2027-01-04T10:12:00+00:00", "path": "person/abc12345.json", "pointedAt": 14 }
```

| Field | Type | Meaning |
|---|---|---|
| `folder`, `written` | string, date-time | that writing; both null when no output is written or none is indexed |
| `path` | string | the entity's document below the folder; null when that writing has none of it (an entity no name stands on is not written) |
| `pointedAt` | integer | how many documents of the folder point at it |

Asking never sets an index to be made. The writing may be older than the entity's last change: compare `written`
with the dates in the entity's `history`.

## Search the authority files

### `GET /v1/projects/{project}/authority-search?q=…`

Records of the authority files loaded in the back end whose names match `q`, looked up as the matcher itself looks a
name up. It is for finding a record to [add to an entity](#identifiers). `limit` is 12 unless said, 50 at most.

```json
[
  {
    "uri": "http://vocab.getty.edu/ulan/500115200",
    "source": "ulan",
    "label": "Gainsborough, Thomas",
    "type": "Person",
    "dates": "1727-1788"
  }
]
```

`type` is the kind of thing as the file says it (`Person`, `Group`, `Place`, `Type`). Records the entity already holds
are not left out: a front end leaves them out itself.

## Change an entity

### `POST /v1/projects/{project}/entity/{act}`

Each act is one request with a JSON body that names the entity in `id`. Each is answered `200` with what was done:

```json
{ "id": "https://data.example.org/library/group/p7c2w8nd", "said": "Label saved." }
```

`said` is a sentence for the person. `id` is the entity as it is now: the same, except after a [merge](#merge).
Every change is kept in the entity's `history` under the person's name.

| `{act}` | Body, beside `id` | |
| --- | --- | --- |
| <a id="label"></a>`label` | `label` | a new label; the present one is kept as another name |
| <a id="class"></a>`class` | `class` | what kind of thing it is. Its identifier keeps its path |
| <a id="name-aside"></a>`name-aside` | `name`, `aside` | set one of its names aside (`true`) or restore it (`false`). A name set aside is kept, nothing is matched on it, and a pull does not bring it back; strings a rule had matched by it are reopened |
| <a id="identifiers"></a>`identifiers` | `uri` | add an identifier: the address of an authority record it is the same as. See [held by another](#held-by-another) |
| `identifiers/remove` | `uris` | remove one or several identifiers as one act |
| `confirm` | `note` (optional) | a person vouches for it as it stands |
| `notes` | `text` | leave a note |
| `reopen` | `strings` | take the strings named off it; the rules decide them again without it, and what they cannot settle waits for a person |
| `same-as` | `strings` | decide the waiting strings named to be this entity. A string that cannot be is left, and `said` says why |
| <a id="merge"></a>`merge` | `into`, `class` (optional) | merge it into `into`, which stands for both afterwards. **There is no way back.** `class` is the merged entity's, where the two differ. The answer's `id` is the entity that stands |
| <a id="pull"></a>`pull` | `uri` (optional) | ask its sources what they say now: every identifier with a live record, or the one named. **The back end calls out** to Wikidata (and through it Wikipedia and Commons), ULAN, the Library of Congress and LUX. `said` names which answered and which did not |
| <a id="report-dealt"></a>`report-dealt` | | say a reviewer's report on it is dealt with |

Merging several at once, and saying that two entities are two things, are on
[Compare and merge](../comparison/).

### Held by another

An identifier another entity of the project already holds is refused with `409`, and the problem names that entity
in `holder`:

```json
{
  "title": "Held by another entity",
  "status": 409,
  "detail": "…",
  "holder": "https://data.example.org/library/person/k3v9x2mq"
}
```

Two entities with one identifier are one thing: offer the person the [merge](#merge) into `holder` rather than a
twin.

### In maintenance

While [an authority file loads](../state/#maintenance), every act here is refused with `503` and the title "In
maintenance"; `detail` says what is loading and since when. Nothing is kept of the request. Reading goes on.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; no `id`; nothing to search for |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it; no such entity |
| `409` | the change cannot be made, and `detail` says why; an identifier [held by another](#held-by-another) |
| `503` | [in maintenance](#in-maintenance) |
