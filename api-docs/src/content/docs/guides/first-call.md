---
title: Call it for the first time
description: A client key, a person, and a first request.
sidebar:
  order: 1
---

You need three things from whoever runs the back end:

1. its **address** (in these pages `http://localhost:5300`);
2. a **client key** for your application;
3. the **login** of a person with a role in a project.

Keep the key as you would a password: in the environment or a secrets store, never in a repository or a web page's
script. It identifies your application, and the back end trusts what your application says about who is using it.

## Is it there?

```sh
curl http://localhost:5300/healthz
```

```json
{ "up": true }
```

`/healthz` needs no key and says nothing else. It is for a load balancer or a monitor.

## The state

Send the key as a bearer token:

```sh
curl -H "Authorization: Bearer $LINKEDART_API_KEY" http://localhost:5300/v1/state
```

```json
{
  "version": "v1",
  "schema": 23,
  "maintenance": null,
  "jobs": { "waiting": 0, "running": 0 }
}
```

A front end asks this first. If `maintenance` is not `null`, show the person what it says, and that work asked for
now waits until it has ended. If there is no answer at all, say that the back end cannot be reached. See
[the state](../../reference/state/).

## Something for a person

Anything about a project is asked for a person. Name them in `X-Acting-For`:

```sh
curl -H "Authorization: Bearer $LINKEDART_API_KEY" \
     -H "X-Acting-For: olga" \
     http://localhost:5300/v1/projects
```

```json
[
  {
    "project": "met-auction",
    "name": "met-auction",
    "description": null,
    "base": "https://data.example.org/met-auction/",
    "role": "operator"
  }
]
```

These are the projects Olga has a role in, and her role in each.

## When it goes wrong

Without a key:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Not a known client",
  "status": 401,
  "detail": "Give the client's key as a bearer token: \"Authorization: Bearer <key>\"."
}
```

With a key and no person, where one is needed, the answer is a `400` whose `detail` names the header. Every error has
this shape: see [Errors and lists](../../concepts/errors-and-lists/).

## From .NET

The repository has a small client library, `LinkedArtNet.Alignment.Client`, which depends on nothing else of the
toolkit. It holds the API's records and a typed client:

```csharp
using LinkedArtNet.Alignment.Client;

var api = AlignmentClient.Create("http://localhost:5300", Environment.GetEnvironmentVariable("LINKEDART_API_KEY")!);

var state = await api.StateAsync();
var projects = await api.ProjectsAsync(actingFor: "olga");
```

A refusal is an `AlignmentApiException` carrying the status and the back end's words; `Unreachable` is true when there
was no answer at all.
