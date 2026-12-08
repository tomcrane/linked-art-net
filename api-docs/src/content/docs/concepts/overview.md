---
title: How it fits together
description: Two processes, one API; clients and the people they act for.
sidebar:
  order: 1
---

## Two processes

The alignment toolkit runs as two programs.

- **The back end** holds everything heavy: the database (the *store*) with the collection's names, the decisions made
  about them and the loaded authority files; the files a collection was exported to; and the long-running work. It is
  the only program that can reach the store. It may run on a machine that is not always on.
- **A front end** is anything that calls the back end's API. The *workbench* (the web application people review names
  in) is one. A terminal is another. Your application can be a third.

Nothing the workbench does goes by a private route. If the workbench can do it, it is in this API.

## Clients and people

Every request says two things about who is asking.

- **The client**: the application that is calling. Each client has a key of its own, given to it by whoever runs the
  back end, and sends it as a bearer token. The back end refuses a request with no known key.
- **The person**: the human being the request is made for, named by their login in the `X-Acting-For` header. The
  client is trusted to say this truthfully: it is the client's job to sign people in.

What a request may do is decided by **the person's role in the project**, and the back end checks it on every request.
A client cannot do for a person what that person may not do.

| Role | May |
| --- | --- |
| `reviewer` | see the project and its jobs; (later) work the desk |
| `operator` | everything a reviewer may; ask for jobs |
| `owner` | everything an operator may; (later) change the project's rules and members |

An **owner of the back end**, named in its configuration, is an owner of every project.

A person with no role in a project is told the project does not exist. The API does not reveal that a project is
there to someone who cannot see it.

## Projects

A **project** is one collection being aligned: its names, the decisions about them, the entities they were decided to
be, and its rules. A project has a short key (`pmc-families`) that every address and request uses.

## Jobs

Anything that takes longer than a page should wait is a **job**: it is asked for, waits until it may begin, runs, and says what
it is doing as it goes. See [Jobs](../jobs/).

## When the back end is not there

A front end must expect two things and say each plainly to the person in front of it:

- the back end **does not answer** (it is off, or the network between is);
- the back end answers that it is **in maintenance** (see [the state](../../reference/state/)).

## Versions

Every address begins `/v1`. A change that would break a client that follows this documentation will be made under a
new version.
