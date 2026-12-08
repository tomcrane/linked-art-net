---
title: Errors and lists
description: The one shape for an error, and the one way lists are paged.
sidebar:
  order: 3
---

## Errors

Every error is a **problem details** object ([RFC 9457](https://www.rfc-editor.org/rfc/rfc9457)), sent as
`application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "The job cannot be asked for as given",
  "status": 400,
  "detail": "\"write-output\" needs \"export\": the export file to read, by its name below the back end's folder of exports"
}
```

`detail` is written for a person: it says what is wrong and, where it can, what would put it right. A client may show
it as it is.

| Status | When |
| --- | --- |
| `400` | the request is wrong as given: an unknown kind, a missing or mistyped argument, no person named |
| `401` | no client key, or not a known one |
| `403` | the person is known in the project, and their role does not allow this |
| `404` | no such thing, **or the person may not see it** |
| `409` | the thing is not in a state for this (a job that has ended cannot be stopped) |

Two kinds of thing can go wrong with a job, and they are reported differently:

- what is wrong **with the request** is refused at once, with a `400`, and no job is made;
- what goes wrong **as it runs** (an export file that is not there, a fault) ends the job as `failed`, with the reason
  in the job's `error` and the detail in its lines.

## Lists

A list that can be long is given a page at a time, always in this shape:

```json
{
  "items": [ … ],
  "next": "2026-12-08T09:32:36.5112340Z"
}
```

Give a page's `next` back as the `before` parameter to get the page after it. `next` is `null` on the last page. Treat
`next` as an opaque value: do not make one up or take it apart.

`limit` says how many items a page may hold; each list states its default and its most.

Short lists that are always given whole (the projects a person may see, the kinds of job) are plain arrays.

## Names and times

Names in JSON are `camelCase`. Times are ISO 8601 with an offset. A value that is not known or does not apply is
`null`, and the name is still present.
