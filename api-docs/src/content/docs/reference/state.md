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
  "maintenance": null,
  "jobs": { "waiting": 0, "running": 1 }
}
```

| Field | Type | |
| --- | --- | --- |
| `version` | string | the API's version, `"v1"` |
| `schema` | integer | the version of the store's schema |
| `maintenance` | object or `null` | set while the back end can answer but must not be given work that matches or builds; `null` otherwise |
| `maintenance.what` | string | what is being done, in words for a person |
| `maintenance.since` | time | when it began |
| `maintenance.job` | string or `null` | the job doing it, to follow |
| `jobs.waiting` | integer | jobs asked for and not yet taken |
| `jobs.running` | integer | jobs being done now |

:::note
`maintenance` is always `null` today. It will be set while an authority file is loading, when loads become jobs. The
field is here now so that a client written today already handles it.
:::

### What a front end does with it

Ask before showing anything else, and again from time to time.

- **No answer**: tell the person the back end cannot be reached. Do not show pages that would fail one by one.
- **`maintenance` set**: tell the person what it says and since when. Reading may still work; do not offer work that
  matches or builds.

## `GET /healthz`

```json
{ "up": true }
```

Needs no key. It says the process is answering and nothing about the store. For a monitor.
