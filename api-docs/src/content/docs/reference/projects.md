---
title: Projects
description: The projects a person may see.
sidebar:
  order: 3
---

## `GET /v1/projects`

Every project the person named in `X-Acting-For` has a role in, with that role. An owner of the back end sees every
project. Given whole, as an array.

```json
[
  {
    "project": "pmc",
    "name": "PMC for LUX",
    "description": "Transformation of Paul Mellon Centre records for import to LUX",
    "base": "https://data.paul-mellon-centre.ac.uk/",
    "role": "owner"
  }
]
```

| Field | Type | |
| --- | --- | --- |
| `project` | string | the project's key, used in every address and request that names it |
| `name` | string | its name, for a person |
| `description` | string or `null` | what it is, in a sentence, where one has been given |
| `base` | string | the address its entities are minted under |
| `role` | string | the person's role: `reviewer`, `operator` or `owner`, each including the one before |

| Status | When |
| --- | --- |
| `200` | always, for a known client and a named person; an empty array if they have no projects |
| `400` | no `X-Acting-For` |
| `401` | no known client key |

:::note
Only the list is here so far. A project's rules, members, counts and queues come as the desk moves behind the API.
:::
