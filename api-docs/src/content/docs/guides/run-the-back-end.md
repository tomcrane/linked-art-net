---
title: Run the back end
description: What the back end needs to start, and how clients are given keys.
sidebar:
  order: 5
---

This page is for whoever runs the back end, not for someone writing a client.

## What it needs

| Setting | Where | What |
| --- | --- | --- |
| The store | environment `LINKEDART_PG` (or `ConnectionStrings__Store`) | the PostgreSQL connection string. In the environment, or in the git-ignored `deploy/api/.env`; never in a file the repository keeps. |
| Clients | `Api__Clients__0__Name`, `Api__Clients__0__Key`, then `__1__`, … | each application that may call, with a key of its own |
| Owners | `Api__Owners__0`, … | logins that own every project |
| Exports | `Api__Folders__Exports` | the folder jobs may read exports from |
| Output | `Api__Folders__Output` | the folder jobs write output into, a folder for each project |
| Versions | `Api__Folders__Versions` | the folder kept versions are written into |
| Authority files | `Api__Folders__Authorities` | the folder the downloads of authority files are kept in, for [loads](../../reference/job-kinds/load-authority/) |
| Jobs at once | `Api__JobsAtOnce` | how many jobs may run together; 2 unless said. A load always runs alone: see [what runs beside what](../../concepts/jobs/#what-runs-beside-what) |
| The AI helper's key | `ANTHROPIC_API_KEY` | optional: the key the [helper at the families](../../reference/families/#ask-the-helper) is asked with. Without it the helper says it has no key; nothing else calls a model |
| The helper's models | `Api__AdvisorModel`, `Api__AdvisorCheckModel` | optional: the model asked first and the one that checks it |
| Address | `ASPNETCORE_URLS` | where it listens, for example `http://localhost:5300` |

These may be set in the environment, or in a file `deploy/api/.env` (git-ignored; see `deploy/api/.env.example`),
which the back end reads when it starts. A variable already set in the environment wins.

With no clients configured, every request to `/v1` is refused.

## Keys

A key is any long random string. Make one for each client, for example:

```sh
python -c "import secrets; print(secrets.token_urlsafe(32))"
```

Give each application its own, so that one can be withdrawn without the others noticing, and so that a job records
which client asked for it.

## Start it

```sh
dotnet run --project src/LinkedArtNet.Alignment.Api
```

On start it brings the store's schema up to date, marks as `interrupted` any job a previous run left `running`, and
begins taking waiting jobs.

## The terminal beside it

The `Align` commands that work on the store directly (a load, a reconcile, a build) do not go through the back end,
and its rules for what runs beside what do not see them. Until those commands are gone, whoever runs one keeps the
rule by hand: **no match or build beside an authority load**. Work asked for as a job (`Align job ask …`) is kept to
the rules by the back end.

## Where it should run

The back end needs the store, the authority files and disk for output; a front end needs none of them. The two are
meant to run on different machines: a front end on a small server that is always on, the back end wherever the data
is, reached over a private network. **Do not expose the back end to the public internet**: a client key is all that
stands between a caller and every project.

## One upgrader at a time

Starting two programs that both upgrade the schema at once (the back end and a terminal command) is safe: the upgrade
takes a lock, and the second finds the work done.

## The workbench beside it

The workbench is a client like any other. Its pages that have moved behind the back end (the list of projects, a
project's overview, its members, its entities, its search) ask it for everything they show; the rest still read the database themselves, and
move over one at a time.

Give the workbench the back end's address and a key of its own, in the environment or in `deploy/workbench/.env`:

```sh
Workbench__Api__Address=http://localhost:5300
Workbench__Api__Key=‹the key of the client named "workbench" in the back end's settings›
```

Start the back end first. While it is off, or the key is not one it knows, every workbench page says so and the
pages behind it answer `503`. While it is [in maintenance](../../reference/state/), every workbench page says what
is loading and since when.

The back end's owners (`Api__Owners__0`, …) are who may make a project and who owns every project **on the pages
behind it**. Until every page has moved, keep the workbench's own list of owners the same.
