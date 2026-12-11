---
title: State
description: What the back end is doing now.
sidebar:
  order: 2
---

## `GET /v1/state`

What the back end is doing now. Needs the client's key; no person.

```json
{
  "version": "v1",
  "schema": 23,
  "maintenance": {
    "what": "Loading the Library of Congress names",
    "since": "2026-12-08T10:04:11.52+00:00",
    "job": "j7x2mqk4bnd"
  },
  "jobs": { "waiting": 2, "running": 1 }
}
```

| Field | Type | |
| --- | --- | --- |
| `version` | string | the API's version, `"v1"` |
| `schema` | integer | the version of the store's schema |
| `maintenance` | object or `null` | set while an authority file is loading; `null` otherwise |
| `maintenance.what` | string | what is being done, in words for a person |
| `maintenance.since` | time | when it began |
| `maintenance.job` | string or `null` | the job doing it, to follow |
| `jobs.waiting` | integer | jobs asked for and not yet taken |
| `jobs.running` | integer | jobs being done now |

### Maintenance

The back end is in maintenance while a job of the nature `loads` is running: today, a
[`load-authority`](../job-kinds/load-authority/) job. A load can take hours.

While it lasts the back end still answers everything that only reads. A job asked for is recorded and **waits** until
the load has ended; it is not refused. A change made **by hand** is refused with `503` and the title "In maintenance"
([changing an entity](../entity/#change-an-entity)): a match made during a load may be made against a file half loaded.
Nothing is kept of a refused change: the person makes it again when the load has ended.

`maintenance.job` is the load itself: follow it like any job (an owner may) to show how far it has got.

### What a front end does with it

Ask before showing anything else, and again from time to time.

- **No answer**: tell the person the back end cannot be reached. Do not show pages that would fail one by one.
- **`maintenance` set**: tell the person what it says and since when, that work they ask for will wait until it
  has ended, and that nothing can be changed by hand meanwhile.

## `GET /healthz`

```json
{ "up": true }
```

Needs no key. It says the process is answering and nothing about the store. For a monitor.
