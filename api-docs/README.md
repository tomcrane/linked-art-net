# The alignment API's documentation

A [Starlight](https://starlight.astro.build/) site: what the alignment back end (`src/LinkedArtNet.Alignment.Api`) offers
to the workbench and to any other application.

- `src/content/docs/concepts`: what the things are (clients and people, projects, jobs, errors and lists).
- `src/content/docs/guides`: how to do one thing from start to end.
- `src/content/docs/reference`: every resource, request and answer.
- `public/openapi/v1.json`: the OpenAPI description, **written by the back end's own tests** from the running code. Do not
  edit it by hand. When the API changes, run the tests once with `UPDATE_OPENAPI=1`, read the difference, and commit it
  with the pages that describe the change. The tests fail while it is stale.

**The rule (the owner, 2026-12-08): the documentation changes in the same commit as the functionality it describes,
whether that is added, changed or retired.**

To read it locally: `npm install`, then `npm run dev`, in this folder (Node 22).
