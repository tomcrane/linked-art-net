---
title: Families of names
description: The families found among a project's names of bodies, what a person says of each, and the AI helper that proposes.
sidebar:
  order: 7
---

A publisher or a gallery is written many ways, and several different bodies share a word. A **family** is the names
that hold the same word or phrase ("christie"), found from the project's strings alone: no authority file is asked and
no decision read. A person opens a family and says which of its names are **one thing** written several ways and
which stand **apart**. What is said is kept in the project's rules, and the matching reads it.

Reading needs a `reviewer`; saying, and the AI helper, need an `operator`. A project the person has no role in is
answered `404`.

| Method | Address | |
| --- | --- | --- |
| `GET` | [`/v1/projects/{project}/families`](#list-families) | the families |
| `GET` | [`/v1/projects/{project}/family?seed=…`](#a-family) | one family, whole |
| `POST` | [`/v1/projects/{project}/family/say`](#say-of-a-family) | which of its names are one thing |
| `POST` | [`/v1/projects/{project}/family/ask`](#ask-the-helper) | ask the AI helper |
| `GET` | [`/v1/projects/{project}/family/asking?family=…`](#is-it-still-asking) | whether it is still being asked |
| `GET` | [`/v1/projects/{project}/family/prompt?seed=…`](#the-helpers-message) | the message it would be sent |

## List families

### `GET /v1/projects/{project}/families`

Those of most records first. `skip` and `limit` (50 unless said, 200 at most) page through them; `total` is how many
there are. The project's names are read once and held ten minutes, so the first asking of a large project takes some
seconds.

```json
{
  "total": 412,
  "fields": ["publisher", "corporate author"],
  "items": [
    {
      "key": "christie",
      "seeds": ["christie", "manson", "woods"],
      "names": 37,
      "records": 2210,
      "topNames": [{ "name": "Christie, Manson & Woods", "records": 1480 }],
      "said": "kept"
    }
  ]
}
```

| Field | Type | |
| --- | --- | --- |
| `fields` | array of strings | the fields the names were read from, named for a person |
| `items[].key` | string | the family's key: what to ask for it by |
| `items[].seeds` | array of strings | the words or phrases its names share |
| `items[].names`, `.records` | integer | how many names, in how many records |
| `items[].topNames[]` | array | its names of most records, four at most |
| `items[].said` | string or `null` | `kept` when a person has said which names are one thing; `left` when it was looked at and nothing said; `null` when not yet spoken of |

Some families are gatherings of nothing (a common word that is no body's name): a person leaves those. A word in very many names is passed over as common: more than forty names on a large project (or, past ten thousand names, more than four in a thousand), and on a project of fewer than 320 names more than one name in eight, so that a small project's "and" gathers nothing.

## A family

### `GET /v1/projects/{project}/family?seed=…`

| Query | |
| --- | --- |
| `seed` | a word or phrase of the family. Several joined with ` + ` are one family of all their names |
| `also` | optional: another word whose names are brought in, for a name that shares no word with the rest (an abbreviation, an earlier name) |

A family found from the strings is given; failing that, every name that holds the word (`onAsking` is then `true`).
`404`, with why in `detail`, when no name holds the word, or when more than 300 would be gathered.

```json
{
  "key": "christie",
  "seed": "christie",
  "seeds": ["christie", "manson", "woods"],
  "names": 3,
  "records": 1702,
  "families": 412,
  "fields": ["publisher", "corporate author"],
  "onAsking": false,
  "joined": [],
  "notice": null,
  "subjectFields": [],
  "hasPlaces": true,
  "renamedIsOne": true,
  "said": { "left": false, "things": 1, "by": "olga", "at": "2026-12-02T10:11:00Z", "newNames": 0 },
  "firstGuess": false,
  "letters": ["A", "B", "C"],
  "groups": [
    {
      "letter": "A",
      "label": "Christie, Manson & Woods",
      "reason": null,
      "records": 1690,
      "names": [
        {
          "name": "christie manson woods", "text": "Christie, Manson & Woods", "string": 4411,
          "fields": ["publisher"], "records": 1480,
          "places": [{ "place": "London", "records": 1390 }, { "place": "", "records": 90 }],
          "morePlaces": 0, "alone": false, "new": false, "disagreed": false,
          "helperKind": null, "helperReason": null,
          "firstYear": 1766, "lastYear": 1998
        }
      ]
    },
    { "letter": "", "label": null, "reason": null, "records": 12, "names": [] }
  ],
  "relations": [],
  "relationKinds": [{ "kind": "renamed_to", "says": "is the same body, later called" }],
  "helper": {
    "hasKey": true, "model": "claude-opus-5-6", "checkModel": "claude-fable-5-2",
    "asking": null, "failed": null, "answer": null
  }
}
```

| Field | Type | |
| --- | --- | --- |
| `seed` | string | the family as to ask for it again and to [say](#say-of-a-family) of it: its key and any words brought in |
| `families` | integer | how many families the project has in all |
| `onAsking` | boolean | no family was found for the word from the strings alone: these are the names that hold it |
| `joined` | array of strings | the other words whose names were brought in |
| `notice` | string or `null` | something to tell the person, such as a word brought in that no name holds |
| `subjectFields` | array of strings | where the family also has names from fields that say what a record is *about*: those fields |
| `hasPlaces` | boolean | whether each name carries where its records were published |
| `renamedIsOne` | boolean | the project's default for the helper: a body that changed its name is one thing under both names |
| `said` | object or `null` | what was said of it: `left`, `things` (how many things of several names), `by`, `at`, and `newNames`, the names that are new since |
| `firstGuess` | boolean | nothing has been said and the helper has not answered: the grouping is a first guess from the phrases the names share. Say so to the person |
| `letters` | array of strings | the letters to offer for each name: those in use and two more |
| `groups[]` | array | the names, thing by thing; the group with an empty `letter` is the names that stand apart |
| `groups[].label`, `.reason` | string or `null` | what the thing is called (the helper's name for it, else its name of most records), and the helper's reason |
| `groups[].names[].name` | string | the name as it is compared (folded): what to give a letter of |
| `groups[].names[].text` | string | the name as written |
| `groups[].names[].string` | integer | one of the strings it was read from |
| `groups[].names[].places[]` | array | where its records were published, six at most; an empty `place` is "none given". `morePlaces` is how many more |
| `groups[].names[].firstYear`, `.lastYear` | integer or `null` | the earliest and the latest year of its records, where any is dated: a record's year is the first year its date holds ("c1986" is 1986, "[195-?]" none). A firm that changed its name shows as names whose years follow one another |
| `groups[].names[].alone` | boolean | it is the family's own word or phrase with nothing added |
| `groups[].names[].new` | boolean | it was not among the names when the family was last spoken of |
| `groups[].names[].disagreed` | boolean | the two models put it in different things |
| `groups[].names[].helperKind`, `.helperReason` | string or `null` | for a name standing apart, what the helper called it and why |
| `relations[]` | array | relations to offer: those kept, and those the helper gives. `key` names one when keeping; `from`, `says`, `to` (and `toAmongNames`, whether the other body is one of the family's names), `when`, `note`, `checked` (a person has checked it), `source` (who told it: a person, or a model) and `kept`. A relation joins nothing and decides no string |
| `relationKinds[]` | array | the kinds a relation may be |
| `helper` | object | see [the helper](#the-helper) |

Which group a name is in follows what was last **said**; or, where the helper has answered since, the helper's
things; or, where neither, the first guess. A relation joins nothing and decides no string: it is the project's own
knowledge of how two bodies stand to each other, to be said in the published data.

## Say of a family

### `POST /v1/projects/{project}/family/say`

```json
{
  "seed": "christie",
  "letters": [
    { "name": "christie manson woods", "letter": "A" },
    { "name": "christie", "letter": "A" }
  ],
  "left": false,
  "relations": ["k:0"],
  "newRelation": {
    "from": "christie east", "kind": "part_of", "to": "christie", "toLabel": null,
    "when": "1979", "note": "the firm's New York saleroom"
  }
}
```

| Field | Type | |
| --- | --- | --- |
| `seed` | string | the family, as its `seed` |
| `letters` | array | each name with the letter of its thing. Names of one letter are one thing. A name left out, or given anything that is not one of the letters, stands apart |
| `left` | boolean | `true` to say only that the family was looked at: nothing else is read |
| `relations` | array of strings | the `key`s of the offered relations to keep. One not named is not kept |
| `newRelation` | object, optional | one more, told by the person: `from` a name of the family, a `kind`, and `to` (a name of the family) or `toLabel` (a body not among them) |

It takes the place of what was said of the family before. An override that said what one of the family's names is,
is retired: the family says it now. Answered `200`:

```json
{ "seed": "christie", "said": "Kept: 1 thing of several names (Christie, Manson & Woods, 2 names); 1 name standing apart." }
```

Refused with `503` while the back end is [in maintenance](../state/#maintenance).

## The helper

A model asked what it knows of the bodies a family names. It answers from **general knowledge, checked against no
source**: it proposes, and nothing is kept until a person [says](#say-of-a-family). Its things appear as the
family's `groups`, its relations among `relations` with `kept` false.

| `helper` field | |
| --- | --- |
| `hasKey` | whether the back end has a key to ask with. Without one, asking is refused in words |
| `model`, `checkModel` | the model asked first, and the one that checks it |
| `asking` | set while it is being asked: `since`, `model`, and `checking` (the model whose answer is being checked) |
| `failed` | why the last try came to nothing, where it did. The answer that stood before it still stands |
| `answer` | its standing answer, or `null` |
| `answer.model`, `.at` | which model gave it, and when |
| `answer.checkedModel` | the model whose answer it was checking, where it was |
| `answer.otherModel` | the model that would check this answer |
| `answer.summary`, `.byPlace`, `.alsoLookFor` | the answer in brief; where a name means different things by place of publication; other ways the things may be written |
| `answer.changes` | what it said against the answer it checked |
| `answer.records[]` | records to check: some of a name's records that probably mean something else (`name`, `place`, `probably`, `reason`) |
| `answer.inputTokens`, `.outputTokens`, `.seconds`, `.dollars`, `.checkedDollars` | what the call took, and about what it cost at list prices where the price is known |
| `answer.renamedIsOne` | what it was told of a body that changed its name |
| `answer.verdict` | where it checked another's answer: `agree`, `alike` (how many of the latest answers sort the names alike), `moved` and `relabelled` (names), and `rounds` (each answer in turn with how many names it moved) |

### Ask the helper

### `POST /v1/projects/{project}/family/ask`

:::caution[This spends money]
Each asking is a paid call on the back end's own key (`ANTHROPIC_API_KEY`). A front end should make it only on a
person's press, and say what is sent: the family's names, their fields, record counts and places of publication.
:::

```json
{ "seed": "christie", "with": null, "check": false, "renamedIsOne": true }
```

| Field | Type | |
| --- | --- | --- |
| `seed` | string | the family |
| `with` | string, optional | the model to ask: `helper.model` or `helper.checkModel`. The first when left out; no other model is ever asked |
| `check` | boolean | `true` to give the standing answer to the model that did not write it, to check and not to trust. Its answer takes the first's place |
| `renamedIsOne` | boolean | what to tell it of a body that changed its name |

Answered `202` at once; the answer takes a minute or two. A family already being asked about is not asked twice
(`started` is then `false`). `409` when the back end has no key.

### Is it still asking

### `GET /v1/projects/{project}/family/asking?family=…`

`family` is the family's `key`. Answers `{ "asking": true, … }` until the helper has answered or failed; then read
[the family](#a-family) again. Nothing is read to answer, so it may be asked every few seconds.

### The helper's message

### `GET /v1/projects/{project}/family/prompt?seed=…`

The very message the helper would be sent (`system`, `user`, and the `schema` its answer is to have), for giving to an
agent in place of the paid call. With `check=true` the standing answer follows, as the checking model is sent it.
Nothing is sent anywhere.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; no `seed` |
| `401` | no known client key |
| `403` | saying, asking, or the message, by a person who is not an operator |
| `404` | no such project, or the person has no role in it; no name holds the word, or too many do |
| `409` | the helper asked for, and the back end has no key |
| `503` | said while the back end is [in maintenance](../state/#maintenance) |

## Carrying a kept family out

`GET /v1/projects/{project}/family/plan?seed=` (reviewer) says what keeping the family would do to the store, thing by thing: the entity a thing's names would stand on and why, the entities to merge into it, the strings to move onto it, the waiting strings to decide, or why the thing is held (none of its names is decided yet). It reads only. `kept` is false when nothing is kept of the family.

| Field | |
| --- | --- |
| `merge`, `move`, `decide`, `decideRecords`, `held` | in all: entities to merge, strings to move off entities that hold other names too, waiting strings to decide and the records they are in, and things held; `notMatched`, names no matching has read yet |
| `anythingToDo` | whether carrying it out would change anything |
| `things[]` | each thing: `name` (its name of most records), `names` (how many were kept as it), `targetId` and `targetLabel` (the entity its names would stand on; null when held), `why` that entity, `held` (why nothing can be done for it yet), `merge` and `move` (each in words), `decideStrings`, `decideRecords`, `decide` (the first few, in words), `housedStrings` (strings left to a house rule that decides them record by record) and `notMatched` |

A name no matching has read yet has no decision to change, so nothing is done for it here: the plan says how many
there are (`notMatched`, in all and for each thing) and does not count them among those to decide. The next matching
decides them, or the desk.

`POST /v1/projects/{project}/family/carry-out` with `{ "seed": "..." }` (operator) does it and answers with `decided`, `moved`, `merged` and a sentence. Things kept as different that stand on one entity are not parted here. `409` when nothing is kept of the family; `503` while the store is being maintained.

## What a family would settle

The list comes with those a decision would settle most in first. Each family has `settles` (the records of its names that still wait at the desk or had nothing found) and `settleNames`. The list has `line`, the records about ten desk cards settle by the project's own average or, where that is less, one in fifty of the project's records (`lineByShare` is then `true`: a small project, where a few large names would otherwise put every family below the line); before any name has been matched `line` is 0, since what a family would settle is not known, and the families come by their records. It has `aboveLine`, how many families reach it, and `aboveLineNotLooked`, how many of those nobody has spoken of yet (the figure the front page gives). Ten cards a family is an estimate, not a measurement. `settles` is counted again whenever the project's figures have moved (a name decided, by the rules or a person), and otherwise held for two minutes. The project's standing gives the same for the families not looked at: `worth`, `worthRecords`, `line`.

## Kept things waiting for the desk

`GET /v1/projects/{project}/families/held` (reviewer) lists the things kept of the families none of whose names is decided yet. Carrying the family out can do nothing for them until the desk decides one name. Each has `family`, `thing`, `names`, `waitingStrings`, `waitingRecords` and `first`: up to five of its waiting strings that are at the desk (queued, or kept as the project's own), to open there, each with `id`, `raw`, `field` and `records`. A thing a house rule covers is not listed. Reads only. The list is held ten minutes; it is made again at once when a name it offers has been decided, or when a family is said of or carried out.
