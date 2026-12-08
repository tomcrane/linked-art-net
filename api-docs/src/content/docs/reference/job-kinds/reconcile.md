---
title: reconcile
description: A project's undecided names matched against the authority files and the project's own entities.
sidebar:
  order: 4
---

Decides a project's undecided strings. Each is matched against the authority files loaded and the project's own
entities, by the project's rules, and is **accepted** (the evidence is enough), **queued** for a person, or given an
entity of its own.

| | |
| --- | --- |
| Nature | `writes`: it runs beside no other job of the same project |
| Role | `operator` |
| Of a project | yes |
| Steps | `reconcile` |

It is recorded as a **run** of the project, which can be looked at and taken back. On a whole library it takes hours.
It can be stopped: what it had decided by then stands, and the run is recorded as stopped. Asking again goes on with
what is still undecided.

Which authority files it asks, and how sure it must be, are the project's rules. A source the rules name that has not
been [loaded](../load-authority/) is passed over, and the job's lines say so.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `limit` | integer | | decide only this many strings: a run to look at. Every undecided string when left out |

## Result

```json
{
  "run": "run-20261208-101502-k4wq7z",
  "sources": 5,
  "considered": 3984,
  "overridden": 0,
  "matchedInStore": 612,
  "accepted": 1408,
  "queued": 731,
  "minted": 1190,
  "deferred": 43,
  "skipped": 0,
  "partStrings": 208,
  "reconsidered": 731,
  "settled": 64
}
```

| Field | |
| --- | --- |
| `run` | the run's name in the project |
| `sources` | how many authority sources were asked |
| `considered` | strings the run looked at |
| `overridden` | decided by a rule of the project that names the string |
| `matchedInStore` | matched to an entity the project already had |
| `accepted` | matched to an authority record on the evidence |
| `queued` | left for a person |
| `minted` | given an entity of its own: nothing was found |
| `deferred` | nothing was found and the project's rules say not to make an entity then: left undecided |
| `skipped` | not a name at all, by the project's own list ("publisher not identified"), or empty once read |
| `partStrings` | strings made from the parts of lists and compound headings |
| `reconsidered`, `settled` | queued strings looked at again at the end of the run, and how many that settled |

(The figures in the example are made up to show the shape.)

## It fails when

- the project has no address its entities are minted under.
