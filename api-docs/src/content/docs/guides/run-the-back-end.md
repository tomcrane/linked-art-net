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
| Exports | `Api__Folders__Exports` | the folder jobs may read exports from. Below it, `incoming/<login>` is each person's own folder for exports they send or that are put there for them: see [Start a project from an export](../../reference/projects/#start-a-project-from-an-export) |
| Who starts projects | `Api__NewProjectsBy` | `owners` (unless said): only the owners start a project from an export. `anyone`: any person a client acts for may, and becomes the project's first member |
| Largest export sent | `Api__LargestUploadMb` | the largest export taken in one request, in megabytes; 2,048 unless said. A larger one is put in the person's incoming folder by other means (sftp, a mapped share) |
| Output | `Api__Folders__Output` | the folder jobs write output into, a folder for each project |
| Versions | `Api__Folders__Versions` | the folder kept versions are written into |
| Authority files | `Api__Folders__Authorities` | the folder the downloads of authority files are kept in, for [loads](../../reference/job-kinds/load-authority/) |
| Jobs at once | `Api__JobsAtOnce` | how many jobs may run together; 2 unless said. A load always runs alone: see [what runs beside what](../../concepts/jobs/#what-runs-beside-what) |
| The AI helper's key | `ANTHROPIC_API_KEY` | optional: the key the [helper at the families](../../reference/families/#ask-the-helper) is asked with. Without it the helper says it has no key; nothing else calls a model |
| The helper's models | `Api__AdvisorModel`, `Api__AdvisorCheckModel` | optional: the model asked first and the one that checks it; `claude-opus-5-6` and `claude-fable-5-2` unless said |
| The desk helper's model | `Api__DeskAdvisorModel` | optional: the model [asked about one card](../../reference/desk/#help-with-a-card); `claude-opus-5-6` unless said |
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

The workbench is a client like any other, and nothing more: it has no database and none of the matching code. Every
page asks the back end for what it shows and tells the back end what a person did. What it keeps for itself is who is
signed in (a cookie).

It needs two settings, in the environment or in `deploy/workbench/.env`:

```sh
Workbench__Api__Address=http://localhost:5300
Workbench__Api__Key=‹the key of the client named "workbench" in the back end's settings›
```

and, on a shared instance, GitHub's sign-in (`Workbench__GitHub__ClientId`, `Workbench__GitHub__ClientSecret`). The
typed-name sign-in (`Workbench__AllowLocalSignIn`) is for a developer's own machine and answers only there.

Start the back end first. While it is off, or the key is not one it knows, every workbench page says so and answers
`503`. While it is [in maintenance](../../reference/state/), every workbench page says what is loading and since when.

Who may do what is the back end's to say. Its owners (`Api__Owners__0`, …) may make a project and own every project;
everyone else has the role a project's members page gave them. The workbench has no list of its own. A person who
signs in and has no role sees no project.

## On two machines

| | Front end (the workbench) | Back end |
| --- | --- | --- |
| Needs | the back end's address and a key | the store, the authority files, disk for output, the helper's key if used |
| Holds | nothing: it can be thrown away and started again | everything |
| Reached by | people, over HTTPS | its clients only, over a private network |
| Size | small, always on | wherever the data is |

1. On the back end's machine set `ASPNETCORE_URLS` to an address the front end can reach over the private network
   (not `localhost`, not a public address), and give the workbench a client key.
2. On the front end's machine set `Workbench__Api__Address` to that address and `Workbench__Api__Key` to that key.
3. Put the front end behind a reverse proxy that serves HTTPS. If it signs people in with GitHub, the proxy must
   pass on the address people used, and GitHub's callback is `‹that address›/signin-github`.
4. Both answer `GET /healthz` without a key, for whatever watches them.

What goes between the two is not encrypted by either program: use a private network that is (a VPN, a tunnel), or a
proxy with TLS in front of the back end.

When the back end's machine is off, the front end stays up and says on every page that the back end does not answer.
Nothing a person did is lost: nothing is held in the front end to lose.
