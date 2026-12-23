---
title: Build a project
description: From an export to a project whose names are matched, as jobs.
sidebar:
  order: 3
---

This walks through the jobs that take a project from an export to the point where people settle what is left. Each is
asked for and followed in the same way: see [Follow a job](../follow-a-job/).

## Before you start

- **The authority files are loaded.** Once, for every project: see [`load-authority`](../../reference/job-kinds/load-authority/).
  It is an owner's job, takes hours for the largest files, and nothing else runs beside it.
- **The project exists, with its rules.** For a MARC export, one request does all of this page's beginning: it takes
  the export, makes the project and asks for the build. See
  [Start a project from an export](../../reference/projects/#start-a-project-from-an-export). Otherwise an owner
  [makes the project](../../reference/projects/#make-a-project) and saves its rules.
- **The export is in the back end's folder of exports.** A job names it there; it never takes a path.

## One job for the whole build

```http
POST /v1/jobs
Authorization: Bearer ‹key›
X-Acting-For: olga
Content-Type: application/json

{
  "kind": "build-project",
  "project": "sales",
  "arguments": { "export": "sales/catalogues.mrc" }
}
```

Follow it. It goes through its [steps](../../reference/job-kinds/build-project/#steps), saying which it is in.

## When it stops for a person

The first time a project is built, nothing has been said of its families of names, and the build ends after the
collect with:

```json
{ "completed": false, "waitingFor": "families", "next": "reconcile" }
```

This is not a failure. Show it as a step waiting for a person. When the families have been kept, take the build up
again:

```json
{
  "kind": "build-project",
  "project": "sales",
  "arguments": { "export": "sales/catalogues.mrc", "from": "reconcile" }
}
```

To build without the families at all, add `"families": "none"`.

## What you have at the end

The result's `reconcile.queued` says how many names were left for a person. Those are the desk's work. When they are settled, [write the output](../write-an-output/).

## The steps on their own

[`collect`](../../reference/job-kinds/collect/) and [`reconcile`](../../reference/job-kinds/reconcile/) are also
kinds of their own, for a newer export or for a run of a few names to look at (`"limit": 200`).

## What waits for what

Jobs of one project that write it run one at a time, in the order asked, so you may ask for a build and then for the
output: the output waits for the build. See [what runs beside what](../../concepts/jobs/#what-runs-beside-what).
