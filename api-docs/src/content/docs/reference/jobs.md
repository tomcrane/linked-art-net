---
title: Jobs
description: Ask for a job, follow it, list jobs, stop one.
sidebar:
  order: 10
---

What a job is: [Jobs](../../concepts/jobs/). A walk through: [Follow a job](../../guides/follow-a-job/).

## The job object

```json
{
  "id": "jgrhfss9x8x",
  "kind": "write-output",
  "project": "met-auction",
  "arguments": { "export": "met-auction/catalogues.mrc", "folder": "trial1", "limit": 50 },
  "askedBy": "olga",
  "client": "terminal",
  "state": "done",
  "askedAt": "2026-12-08T09:32:36.292631+00:00",
  "startedAt": "2026-12-08T09:32:36.506921+00:00",
  "endedAt": "2026-12-08T09:32:39.330681+00:00",
  "step": "entities",
  "lines": 78,
  "result": { "…": "the kind's own figures" },
  "error": null,
  "stopAsked": false,
  "progress": null,
  "estimate": null,
  "stepTimes": [
    { "step": "records", "startedAt": "2026-12-08T09:32:36.607514+00:00", "seconds": 1.9 },
    { "step": "entities", "startedAt": "2026-12-08T09:32:38.512+00:00", "seconds": 0.8 }
  ]
}
```

| Field | Type | |
| --- | --- | --- |
| `id` | string | the job's name, to follow it by |
| `kind` | string | the [kind](../job-kinds/) of job |
| `project` | string or `null` | the project it is of; `null` for a job of no one project |
| `arguments` | object | what was asked, as the kind's arguments |
| `askedBy` | string | the person it was asked for |
| `client` | string or `null` | the client that asked on their behalf |
| `state` | string | `waiting`, `running`, `done`, `failed`, `stopped` or `interrupted` |
| `askedAt` | time | when it was asked for |
| `startedAt` | time or `null` | when the runner took it |
| `endedAt` | time or `null` | when it ended, however it ended |
| `step` | string or `null` | the step it is in, or ended in |
| `lines` | integer | how many lines it has said so far |
| `result` | object or `null` | what it did, when `done`; its shape is the kind's |
| `error` | string or `null` | why it failed, stopped or was interrupted, in words for a person |
| `stopAsked` | boolean | a person has asked for it to stop and it has not yet |
| `progress` | object or `null` | how far it has got, while it is `running`: see below |
| `estimate` | object or `null` | when it is expected to end, while it is `running`; `null` when nothing supports one |
| `stepTimes` | array or `null` | its steps as they went. Given by `GET /v1/jobs/{id}`; `null` in a list of jobs |

### While it runs

```json
{
  "id": "j7x2mqk4bnd",
  "kind": "build-project",
  "state": "running",
  "step": "reconcile",
  "…": "…",
  "progress": {
    "step": "reconcile",
    "stepStartedAt": "2026-12-08T10:11:10.2+00:00",
    "stepNumber": 3,
    "stepCount": 11,
    "done": 1500,
    "total": 3984,
    "unit": null,
    "perSecond": 12.4,
    "at": "2026-12-08T10:13:11.1+00:00"
  },
  "estimate": {
    "end": "2026-12-08T10:19:40+00:00",
    "stepEnd": "2026-12-08T10:16:31+00:00",
    "basis": "rate and history",
    "typicalSeconds": 505,
    "basedOn": 2
  }
}
```

| Field | Type | |
| --- | --- | --- |
| `progress.step` | string or `null` | the step it is in |
| `progress.stepStartedAt` | time or `null` | when that step began |
| `progress.stepNumber` | integer or `null` | which of the kind's steps it is, from 1 |
| `progress.stepCount` | integer | how many steps the kind has |
| `progress.done` | integer or `null` | the step's latest count; `null` when the step has reported none |
| `progress.total` | integer or `null` | of how many, where the step knows |
| `progress.unit` | string or `null` | of what (`records`, `triples`), where the step says |
| `progress.perSecond` | number or `null` | how many a second, over the step so far |
| `progress.at` | time or `null` | when that count was reported |
| `estimate.end` | time or `null` | when the whole job is expected to end |
| `estimate.stepEnd` | time or `null` | when the step it is in is expected to end |
| `estimate.basis` | string or `null` | `rate`, `history` or `rate and history` |
| `estimate.typicalSeconds` | integer or `null` | how long earlier jobs like it took, on average |
| `estimate.basedOn` | integer | how many earlier jobs that is drawn from: three at most, `0` when there are none |
| `stepTimes[].step` | string | a step it has been through |
| `stepTimes[].startedAt` | time | when the step began |
| `stepTimes[].seconds` | number or `null` | how long it took; `null` for the step it is still in |

How these are worked out, and when there is nothing to give: [progress and estimates](../../concepts/jobs/#progress-and-estimates).
A count is written about once a second, however fast the step counts.

## Ask for a job

### `POST /v1/jobs`

```json
{
  "kind": "write-output",
  "project": "met-auction",
  "arguments": { "export": "met-auction/catalogues.mrc", "folder": "trial1" }
}
```

| Field | Type | |
| --- | --- | --- |
| `kind` | string | one of the back end's [kinds](../job-kinds/) |
| `project` | string | the project it is of; needed by a kind that is of a project |
| `arguments` | object | the kind's arguments; may be left out when it needs none |

The person needs the role the kind asks for in the project. A job of no one project is an owner's to ask for.

| Status | When |
| --- | --- |
| `201` | the job is recorded as `waiting`; the body is the job, `Location` its address |
| `400` | no such kind; a needed argument missing; an argument of the wrong type; an argument the kind does not have; no project for a kind that needs one; no `X-Acting-For` |
| `401` | no known client key |
| `403` | the person's role in the project does not allow this kind |
| `404` | no such project, or the person has no role in it |

Only the *shape* of the request is checked here. Whether the export file exists, for example, is found when the job
runs, and ends it as `failed`.

## List jobs

### `GET /v1/jobs`

Jobs of the projects the person may see, the latest asked first, a [page](../../concepts/errors-and-lists/#lists) at
a time.

| Parameter | |
| --- | --- |
| `project` | only this project's jobs |
| `state` | only jobs in this state |
| `before` | the `next` of the page before |
| `limit` | how many in a page: 50 unless said, 200 at most |

```json
{ "items": [ { "id": "jgrhfss9x8x", "…": "…" } ], "next": null }
```

An owner of the back end also sees jobs of no one project.

| Status | When |
| --- | --- |
| `200` | |
| `400` | `state` is not a state; `before` is not a page's `next`; no `X-Acting-For` |
| `401` | no known client key |
| `404` | `project` is not a project the person may see |

## A job

### `GET /v1/jobs/{id}`

The job as it stands. `404` if there is no such job or the person may not see its project.

## A job's lines

### `GET /v1/jobs/{id}/lines`

What the job has said, in the order said. Given as an array.

| Parameter | |
| --- | --- |
| `after` | only lines numbered above this; from the first when left out |
| `limit` | how many: 500 unless said, 2,000 at most |

```json
[
  { "number": 1, "at": "2026-12-08T09:32:36.607514+00:00", "step": "records", "text": "records" },
  { "number": 2, "at": "2026-12-08T09:32:38.509498+00:00", "step": null, "text": "left out whole: 0" }
]
```

| Field | Type | |
| --- | --- | --- |
| `number` | integer | the line's number, from 1; ask next for the lines `after` the last seen |
| `at` | time | when it was said |
| `step` | string or `null` | the step's name, on the line that begins a step |
| `text` | string | what was said; at most 4,000 characters |

Lines are for people to read. Do not take figures from them: a job's figures are in its `result`.

## Stop a job

### `POST /v1/jobs/{id}/stop`

No body. The answer is the job.

- A `waiting` job is `stopped` at once.
- A `running` job comes back with `stopAsked: true` and stops within a moment, at the next point it can. What it had
  written by then is left as it was.

Allowed to the person who asked for the job, and to anyone whose role would let them ask for one of its kind.

| Status | When |
| --- | --- |
| `200` | stopped, or asked to |
| `403` | the person neither asked for it nor has the role |
| `404` | no such job, or the person may not see its project |
| `409` | the job has already ended |
