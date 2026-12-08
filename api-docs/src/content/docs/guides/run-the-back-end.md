---
title: Run the back end
description: What the back end needs to start, and how clients are given keys.
sidebar:
  order: 4
---

This page is for whoever runs the back end, not for someone writing a client.

## What it needs

| Setting | Where | What |
| --- | --- | --- |
| The store | environment `LINKEDART_PG` (or `ConnectionStrings__Store`) | the PostgreSQL connection string. Never in a file in the repository. |
| Clients | `Api__Clients__0__Name`, `Api__Clients__0__Key`, then `__1__`, … | each application that may call, with a key of its own |
| Owners | `Api__Owners__0`, … | logins that own every project |
| Exports | `Api__Folders__Exports` | the folder jobs may read exports from |
| Output | `Api__Folders__Output` | the folder jobs write output into, a folder for each project |
| Versions | `Api__Folders__Versions` | the folder kept versions are written into |
| Authority files | `Api__Folders__Authorities` | the folder the downloads of authority files are kept in, for [loads](../../reference/job-kinds/load-authority/) |
| Jobs at once | `Api__JobsAtOnce` | how many jobs may run together; 2 unless said. A load always runs alone: see [what runs beside what](../../concepts/jobs/#what-runs-beside-what) |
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
