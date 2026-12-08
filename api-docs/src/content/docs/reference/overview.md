---
title: Version 1 at a glance
description: Every resource of the API's version 1.
sidebar:
  order: 1
---

All addresses are below the back end's own address. Every request to `/v1` carries the client's key
(`Authorization: Bearer ‹key›`); those marked **person** also name who the request is made for
(`X-Acting-For: ‹login›`).

| Method | Address | Person | What |
| --- | --- | --- | --- |
| `GET` | `/healthz` | | whether the back end is up; no key |
| `GET` | `/v1/openapi.json` | | [the API described for programs](../openapi/); no key |
| `GET` | [`/v1/state`](../state/) | | what the back end is doing now |
| `GET` | [`/v1/projects`](../projects/) | person | the projects a person may see |
| `GET` | [`/v1/job-kinds`](../job-kinds/) | | the kinds of job the back end can do |
| `POST` | [`/v1/jobs`](../jobs/#ask-for-a-job) | person | ask for a job |
| `GET` | [`/v1/jobs`](../jobs/#list-jobs) | person | jobs, the latest asked first |
| `GET` | [`/v1/jobs/{id}`](../jobs/#a-job) | person | a job as it stands |
| `GET` | [`/v1/jobs/{id}/lines`](../jobs/#a-jobs-lines) | person | what a job has said |
| `POST` | [`/v1/jobs/{id}/stop`](../jobs/#stop-a-job) | person | ask a job to stop |

Shared by all of them: [errors and lists](../../concepts/errors-and-lists/).
