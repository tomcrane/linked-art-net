---
title: Jobs
description: Long work asked for, begun when it may start, followed by its lines.
sidebar:
  order: 2
---

A **job** is a piece of work that takes longer than a request should wait: loading an authority file, reading an
export into a project, matching a project's names, writing a collection's output.

## The life of a job

```
            ask
             │
         ┌───▼────┐   stop    ┌─────────┐
         │waiting ├──────────►│ stopped │
         └───┬────┘           └─────────┘
             │ the runner begins it       ▲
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
| `waiting` | asked for, not yet begun |
| `running` | being done now |
| `done` | it finished; its `result` says what it did |
| `failed` | it could not do what was asked; its `error` says why, in words for a person |
| `stopped` | a person asked for it to stop |
| `interrupted` | the back end itself stopped while the job was running; nobody ended it, and what it left needs a person to look |

`done`, `failed`, `stopped` and `interrupted` are **ended** states: a job in one of them never changes again.

A job may end `done` having stopped on purpose for a person to do something before it can go further: its `result`
then says so (`"completed": false`, and what it waits for). Today one kind does:
[`build-project`](../../reference/job-kinds/build-project/#it-stops-for-a-person).

## What runs beside what

The back end's runner begins waiting jobs in the order they were asked for, as these rules allow:

1. **An authority load runs alone.** It begins only when nothing is running, and nothing begins while it runs. The
   back end says it is [in maintenance](../../reference/state/) for as long as it does.
2. **Nothing asked for after a waiting load begins before it.** Otherwise a busy back end would never reach the load.
3. **The jobs of one project run one at a time, unless they only read.** A job that writes a project runs beside no
   other job of that project, and a job never overtakes an earlier waiting job of its own project. Two jobs that only
   read the same project may run together.
4. **Jobs of different projects run beside each other**, up to the number the back end allows at once (2 unless
   [whoever runs it](../../guides/run-the-back-end/) says otherwise).

A job is never refused because of these rules: it is recorded, and waits. A client that wants to say why can look at
[the state](../../reference/state/) and at the jobs running.

The reasons: a load rewrites the tables every match reads, so a match made beside it would be made against half a
file; and an output written while its project is being built would be of a project half built.

Jobs are kept in the store, so a job and what it said are still there after the back end restarts.

## Kinds

What a job does is its **kind**. The back end lists the kinds it can do, each with its arguments, the role needed to
ask for it, and its steps: see [job kinds](../../reference/job-kinds/). A client should offer people what that list
says, not a list of its own.

A kind has a **nature**:

| Nature | Meaning | Kinds |
| --- | --- | --- |
| `reads` | reads the store, writes files only | [`write-output`](../../reference/job-kinds/write-output/) |
| `writes` | changes a project's part of the store | [`collect`](../../reference/job-kinds/collect/), [`reconcile`](../../reference/job-kinds/reconcile/), [`build-project`](../../reference/job-kinds/build-project/) |
| `loads` | writes an authority file's records; runs alone | [`load-authority`](../../reference/job-kinds/load-authority/) |

## Lines and steps

As it runs, a job says **lines**, numbered from 1. A kind is made of named **steps**; the line that begins a step
carries the step's name, and the job's `step` is the one it is in. To follow a job, ask for the lines after the last
number you saw. See [Follow a job](../../guides/follow-a-job/).

## Progress and estimates

Every running job says how far it has got and, where something supports it, when it is expected to end. None of this
is special to a kind of job.

- **Steps.** The job's `progress` says which step it is in, which of the kind's steps that is (3 of 11), and when
  the step began.
- **A count.** Where the step counts what it does, `progress` carries the latest count: how many `done`, of what
  (`unit`), how many a second, and of how many (`total`) where the step can know. A step that reads a file to its end
  knows how many it has read and not how many there are.
- **An estimate.** `estimate.stepEnd` is when the step is expected to end; `estimate.end` when the whole job is. They
  come from two things, and `estimate.basis` says which:
  - `rate`: the step's count is rising towards a total, so the rest can be worked out;
  - `history`: how long each step took in the last jobs *like this one* (the same kind, project and arguments; up
    to three of them, that ran to their end).
- **How long it took.** A job asked for on its own carries `stepTimes`: each step with when it began and how many
  seconds it took. They are what later estimates are made from.

Where nothing supports an estimate, none is given: the first load of an authority file has no total and no history,
and says only how many it has read and how fast. Show a person what there is, and do not invent the rest.

An estimate is not a promise. It is worked out afresh each time the job is asked for; expect it to move.

## Files a job reads and writes

A job never takes a path on the back end's machine. The back end is configured with four folders, for **exports**,
**output**, **kept versions** and **authority files**, and a job is given a *name below* one of them. A name that would climb out of its
folder (`../…`) is refused.

## Who may see and stop a job

A job of a project is seen by everyone with a role in that project. It may be stopped by the person who asked for it,
or by anyone whose role would have let them ask for it.
