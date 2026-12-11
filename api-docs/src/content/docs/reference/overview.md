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
| `GET` | [`/v1/me`](../projects/#the-person) | person | the person a request is made for |
| `GET` | [`/v1/projects`](../projects/#list-projects) | person | the projects a person may see |
| `POST` | [`/v1/projects`](../projects/#make-a-project) | person | make a project |
| `GET` | [`/v1/starting-rules`](../projects/#starting-rules) | | the sets of rules a project may start from |
| `GET` | [`/v1/projects/{project}`](../projects/#a-project) | person | a project, its figures, what waits for a person |
| `GET` `PUT` | [`/v1/projects/{project}/rules`](../projects/#a-projects-rules) | person | its rules, read and saved |
| `GET` | [`/v1/projects/{project}/members`](../projects/#members) | person | its members |
| `PUT` `DELETE` | [`/v1/projects/{project}/members/{login}`](../projects/#give-a-role) | person | give a person a role, take it away |
| `GET` | [`/v1/projects/{project}/runs`](../projects/#runs) | person | each time its names were matched |
| `GET` | [`/v1/projects/{project}/changes`](../projects/#recent-changes) | person | what people have lately changed |
| `GET` | [`/v1/projects/{project}/entities`](../entities/#list-entities) | person | its entities, a page at a time, or found by name |
| `GET` | [`/v1/projects/{project}/entity-counts`](../entities/#count-entities) | person | how many entities, by status and class |
| `GET` | [`/v1/projects/{project}/search`](../entities/#search-a-project) | person | its strings, entities and records, asked one question |
| `GET` | [`/v1/projects/{project}/entity`](../entity/#read-an-entity) | person | one entity, with everything known of it |
| `GET` | [`/v1/projects/{project}/authority-search`](../entity/#search-the-authority-files) | person | records of the authority files, by name |
| `POST` | [`/v1/projects/{project}/entity/…`](../entity/#change-an-entity) | person | change an entity by hand, one act a request |
| `GET` | [`/v1/projects/{project}/comparison`](../comparison/#compare-entities) | person | entities side by side, to tell whether they are one thing |
| `POST` | [`/v1/projects/{project}/merges`](../comparison/#merge-into-one) | person | several entities merged into one |
| `POST` | [`/v1/projects/{project}/entity/two-things`](../comparison/#two-things) | person | two entities said to be two things |
| `GET` | [`/v1/projects/{project}/families`](../families/#list-families) | person | the families found among its names of bodies |
| `GET` | [`/v1/projects/{project}/family`](../families/#a-family) | person | one family, whole |
| `POST` | [`/v1/projects/{project}/family/say`](../families/#say-of-a-family) | person | say which of a family's names are one thing |
| `POST` | [`/v1/projects/{project}/family/ask`](../families/#ask-the-helper) | person | ask the AI helper about a family (it spends money) |
| `GET` | [`/v1/projects/{project}/family/asking`](../families/#is-it-still-asking) | person | whether the helper is still being asked |
| `GET` | [`/v1/projects/{project}/family/prompt`](../families/#the-helpers-message) | person | the message the helper would be sent |
| `GET` | [`/v1/projects/{project}/checks`](../checks/#count-the-checks) | person | how much each check on the project's entities holds |
| `GET` | [`/v1/projects/{project}/checks/{check}`](../checks/#the-lists) | person | one check's list |
| `GET` | [`/v1/projects/{project}/checks/places/decision`](../checks/#what-there-is-to-decide-of-a-place) | person | what there is to decide of one place |
| `POST` | [`/v1/projects/{project}/checks/{check}/{act}`](../checks/#what-a-person-decides) | person | decide a row of a check |
| `GET` | [`/v1/projects/{project}/set-aside`](../lists/#set-aside) | person | what the desk could not decide as it stood |
| `GET` | [`/v1/projects/{project}/variants`](../lists/#variants) | person | every spelling of one thing |
| `POST` | [`/v1/projects/{project}/variants/cluster`](../lists/#say-that-several-strings-are-one-thing) | person | say that several strings are one thing |
| `GET` | [`/v1/projects/{project}/by-hand`](../lists/#decided-by-hand) | person | what people decided, beside what the rules alone would do |
| `GET` | [`/v1/projects/{project}/findings`](../lists/#for-the-cataloguers) | person | things a source record could say better |
| `POST` | [`/v1/projects/{project}/findings/status`](../lists/#mark-a-finding) | person | mark a finding mended, declined or open |
| `POST` | [`/v1/projects/{project}/findings/send`](../lists/#take-the-open-findings-to-send) | person | take the open findings, marking each sent |
| `POST` | [`/v1/projects/{project}/findings/unjoin`](../lists/#take-back-a-joined-name) | person | take back a name joined at a hyphen |
| `GET` | [`/v1/projects/{project}/overrides`](../lists/#the-overrides-as-a-file) | person | the project's overrides, as a file |
| `GET` | [`/v1/projects/{project}/desk`](../desk/#the-card) | person | a card of the review desk: one string, with what bears on deciding it |
| `POST` | [`/v1/projects/{project}/desk/{id}/{act}`](../desk/#the-acts) | person | an act at the review desk on one string |
| `GET` | [`/v1/job-kinds`](../job-kinds/) | | the kinds of job the back end can do |
| `POST` | [`/v1/jobs`](../jobs/#ask-for-a-job) | person | ask for a job |
| `GET` | [`/v1/jobs`](../jobs/#list-jobs) | person | jobs, the latest asked first |
| `GET` | [`/v1/jobs/{id}`](../jobs/#a-job) | person | a job as it stands |
| `GET` | [`/v1/jobs/{id}/lines`](../jobs/#a-jobs-lines) | person | what a job has said |
| `POST` | [`/v1/jobs/{id}/stop`](../jobs/#stop-a-job) | person | ask a job to stop |

Shared by all of them: [errors and lists](../../concepts/errors-and-lists/).
