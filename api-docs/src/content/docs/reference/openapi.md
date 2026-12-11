---
title: OpenAPI description
description: The API described for programs.
sidebar:
  order: 11
---

The back end describes itself as an [OpenAPI 3.1](https://spec.openapis.org/oas/v3.1.1.html) document:

```
GET /v1/openapi.json
```

It needs no key. It is made from the running code, so it is always what that back end does.

A copy is kept with this site: [`openapi/v1.json`](/linked-art-net/openapi/v1.json). The back end's own tests compare
that copy with what the code serves and fail when they differ, so the copy cannot fall behind.

Use it to generate a client in another language, or to load the API into a tool that reads OpenAPI. The pages of this
reference say the same things for people, with examples and the reasons.
