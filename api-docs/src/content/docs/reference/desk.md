---
title: The desk's acts
description: What a person does with one string at the review desk, and what each act answers.
sidebar:
  order: 10
---

The review desk shows one string at a time and a person says what it names. Each thing they can do is an act:

### `POST /v1/projects/{project}/desk/{id}/{act}`

`id` is the string's. All acts need a `reviewer`, are refused with `503` while the back end is
[in maintenance](../state/#maintenance), and answer in one shape. The card itself (the string, its records and its
candidates) is not yet read through the API.

## What is sent

One JSON object; each act reads the fields it needs and no others. An act that needs nothing takes no body.

| Act | Does | Reads |
| --- | --- | --- |
| `accept` | the string is this record | `target` (a record's address, or an entity's id), `note`, `records`, `also` |
| `same-as` | the string is this entity of the project | `entity`, `note`, `records`, `also` |
| `accept-together` | the string is these records together: one entity with all their identifiers | `targets`, `note`, `survivor`, `confirmed`, `always`, `class`, `records`, `also` |
| `local` | keep as a local authority: the thing is real and no record is it | `label`, `class`, `url`, `note`, `records`, `also` |
| `override` | decide it, and this spelling always means this | `target`, `note` |
| `share` | give each record its own | `picks`, `local`, `note` |
| `record-undo` | take back one record's own decision | `decision` |
| `not-a-name` | the string is not a name; no entity stands for it | `reason`, `note`, `also` |
| `record-wrong` | the record is wrong: a finding for [the cataloguers](../lists/#for-the-cataloguers) | `kind`, `shouldRead`, `note` |
| `join-hyphen` | the string is half of a hyphenated name | `name` |
| `set-aside` | [set aside](../lists/#set-aside), still undecided | `mixed`, `text`, `also` |
| `report-entity` | an entity on the card is wrong | `entity`, `text` |
| `ask-works` | ask a source's records of works who made the string's records | |
| `fetch` | fetch what candidate headings were made from | `uris` |
| `note` | leave a note for whoever meets the card next | `text` |
| `skip` | to the back of the desk's order | |
| `unskip` | back in its place | |
| `undo` | the decision before the last stands again | |

| Field | |
| --- | --- |
| `records` | record selectors, `rec|system|record` for one record or `by|field|value` for those whose field says so. With them the act decides **only those records**, each for itself, and not the string |
| `also` | ids of other waiting strings that are the same thing written another way: decided with it, in the one act |
| `targets` | addresses of records and ids of entities that are one thing |
| `confirmed`, `survivor` | see [merging](#when-an-act-would-merge) |
| `always` | this exact spelling means it from now on, in this field |
| `class` | `person`, `group`, `place` or `type` |
| `url` | the thing's address, kept as the new authority's identifier |
| `picks` | `[{ "record": "rec|library|b1000001", "target": "…" }]`: what each record names: an entity's id, a record's address, or `@local` for none of these (kept together on a new local authority called `local`) |
| `mixed` | `true`: it means different things in different records. Otherwise `text` is the question that would settle it |
| `decision` | a record decision's id |

```json
{ "target": "http://vocab.getty.edu/ulan/500447230", "note": "the London dealers", "also": [9920] }
```

## What is answered

```json
{
  "said": "Accepted. 1 more string decided with it. Next: \"Agnew's (London)\" in keywords, also under this name.",
  "entity": { "id": "p7c2m1xa", "label": "Thomas Agnew & Sons", "class": "group", "status": "aligned" },
  "open": 10277, "after": null, "just": "p7c2m1xa", "near": false,
  "settled": [{ "id": 811, "text": "Agnew's", "context": "publisher", "field": "publisher" }],
  "ofTheName": { "name": "Agnew", "waiting": [{ "id": 10277, "text": "Agnew's (London)", "field": "keywords", "under": true }], "more": 0 },
  "toConfirm": null
}
```

| Field | |
| --- | --- |
| `said` | what was done, in words for the person |
| `entity` | the entity the act made or chose |
| `open`, `after` | where the desk goes next. `open`: a string's card, this one again or the next of its name. Otherwise `after`: on down the list after that string. Neither: the list from its front |
| `just`, `near` | with `open` on another string: the entity just decided, to offer as "the same"; `near` when that string was only a spelling among the candidates, and may well be another thing |
| `settled` | waiting strings of the name that the rules then decided onto the entity. Each can be opened and undone |
| `ofTheName` | what of the name still waits: under the name itself (`under`, where the desk goes next) or carrying it within; twelve at most, and how many `more` |

The desk finishes a name before it leaves it: after a decision the other waiting strings under the same name come
next, then the list goes on. A string that was not waiting (a decision being corrected) comes back as its own card.

## When an act would merge

`accept-together` with two or more of the project's own entities among its `targets` would merge them, and a merge
is not undone by `undo`. Unless `confirmed` is `true`, nothing is done and the answer is

```json
{ "said": "", "open": 4411, "toConfirm": ["p7c2m1xa", "q8d3n2yb", "http://vocab.getty.edu/ulan/500447230"] }
```

Show the person what will happen, let them choose the `survivor`, and send the act again with `confirmed`.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For` |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it; no such string, entity or act |
| `409` | the library refuses, in its own words (`detail`): nothing named to act on, an identifier held by another entity (`holder`) |
| `503` | the back end is [in maintenance](../state/#maintenance) |
