---
title: Job kinds
description: The kinds of job the back end can do, and how it lists them.
sidebar:
  order: 1
  label: The list of kinds
---

## `GET /v1/job-kinds`

The kinds of job this back end can do. Needs the client's key; no person. Given whole, as an array.

```json
[
  {
    "kind": "write-output",
    "about": "Writes a project's Linked Art output into a folder: …",
    "nature": "reads",
    "role": "operator",
    "needsProject": true,
    "arguments": [
      { "name": "export", "type": "string", "required": true,
        "about": "the export file to read, by its name below the back end's folder of exports" }
    ],
    "steps": ["records", "entities", "keep"]
  }
]
```

| Field | Type | |
| --- | --- | --- |
| `kind` | string | its name, given when asking for a job |
| `about` | string | what it does |
| `nature` | string | `reads`, `writes` or `loads`: see [Jobs](../../../concepts/jobs/#kinds) |
| `role` | string | the least role in the project a person needs to ask for it |
| `needsProject` | boolean | whether it is a job of one project |
| `arguments` | array | the arguments it takes |
| `arguments[].name` | string | the argument's name in a request's `arguments` |
| `arguments[].type` | string | `string`, `integer` or `boolean` |
| `arguments[].required` | boolean | whether a request without it is refused |
| `arguments[].about` | string | what it is, and what is assumed when it is left out |
| `steps` | array of strings | the steps it goes through, in order, as its lines name them |

A client should build what it offers from this list: a new kind then appears without a change to the client.

## The kinds

| Kind | Nature | Role | |
| --- | --- | --- | --- |
| [`write-output`](./write-output/) | reads | operator | a project's Linked Art output written into a folder |

Loading an authority file, reading an export, matching a project's names and building a project will be kinds when
they are moved behind the API.
