---
title: match-new
description: The names of a project that have no decision yet, matched.
sidebar:
  order: 7
---

Decides the names of a project that have **no decision yet**, as after a file was
[added to it](../../projects/#the-exports-a-project-is-read-from).

| | |
| --- | --- |
| Nature | `writes`: it runs beside no other job of the same project |
| Role | `operator` |
| Of a project | yes |
| Steps | `reconcile`, `collect-again`, `counts` |
| Arguments | none |

One reconcile (as [`reconcile`](../reconcile/)), which takes only undecided strings: nothing already decided is
touched. Then the records of each source system are collected again, without making strings, from the export its
output profile names, so that the strings the reconcile made (the parts of a heading it divided) have their
records; a system whose export the project does not name, or whose file is not in the folder, is passed over and
said. It is recorded as a run, which can be looked at and taken back.

**What it does not do.** The families of names are not carried out again, and the lists of the checks are not
found again: a new name that belongs to a kept family is seen on the families' page, and
[`build-project`](../build-project/) with `"from": "reconcile"` does the whole of a build's later steps.

On a project whose build stopped for the families and was never carried on, every name is undecided: carry the
build on instead.

## Result

```json
{
  "run": "run-20270104-091500-k2m8ha",
  "considered": 31, "matchedInStore": 4, "accepted": 12, "queued": 9, "minted": 6, "deferred": 0, "skipped": 0,
  "systemsCollectedAgain": 1,
  "strings": 384,
  "onAnEntity": 315
}
```
