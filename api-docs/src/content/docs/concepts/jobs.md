---
title: Jobs
description: Long work asked for, taken in turn, followed by its lines.
sidebar:
  order: 2
---

A **job** is a piece of work that takes longer than a request should wait: writing a collection's output, and (as they
are built) loading an authority file, reading an export, matching a project's names.

## The life of a job

```
            ask
             │
         ┌───▼────┐   stop    ┌─────────┐
         │waiting ├──────────►│ stopped │
         └───┬────┘           └─────────┘
             │ the runner takes it        ▲
         ┌───▼────┐   stop                │
         │running ├────────────────────────┘
         └───┬────┘
   ┌─────────┼──────────────┐
┌──▼───┐ ┌───▼────┐ ┌───────▼─────┐
│ done │ │ failed │ │ interrupted │
└──────┘ └────────┘ └─────────────┘
```

| State | Meaning |
| --- | --- |
| `waiting` | asked for, not yet taken |
| `running` | being done now |
| `done` | it finished; its `result` says what it did |
| `failed` | it could not do what was asked; its `error` says why, in words for a person |
| `stopped` | a person asked for it to stop |
| `interrupted` | the back end itself stopped while the job was running; nobody ended it, and what it left needs a person to look |

`done`, `failed`, `stopped` and `interrupted` are **ended** states: a job in one of them never changes again.

## One runner

The back end has one runner, which takes waiting jobs in the order they were asked for. **For now it runs one job at a
time.** (When loads and builds become jobs, a job that only reads will be allowed to run beside one that builds, and a
load will run alone with the back end in maintenance.)

Jobs are kept in the store, so a job and what it said are still there after the back end restarts.

## Kinds

What a job does is its **kind**. The back end lists the kinds it can do, each with its arguments, the role needed to
ask for it, and its steps: see [job kinds](../../reference/job-kinds/). A client should offer people what that list
says, not a list of its own.

A kind has a **nature**:

| Nature | Meaning |
| --- | --- |
| `reads` | reads the store, writes files only |
| `writes` | changes a project's part of the store |
| `loads` | writes an authority file's records; runs alone |

## Lines and steps

As it runs, a job says **lines**, numbered from 1. A kind is made of named **steps**; the line that begins a step
carries the step's name, and the job's `step` is the one it is in. To follow a job, ask for the lines after the last
number you saw. See [Follow a job](../../guides/follow-a-job/).

## Files a job reads and writes

A job never takes a path on the back end's machine. The back end is configured with three folders, for **exports**,
**output** and **kept versions**, and a job is given a *name below* one of them. A name that would climb out of its
folder (`../…`) is refused.

## Who may see and stop a job

A job of a project is seen by everyone with a role in that project. It may be stopped by the person who asked for it,
or by anyone whose role would have let them ask for it.
