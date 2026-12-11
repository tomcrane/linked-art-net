# Design documents

| Doc | What |
|---|---|
| [00-plan.md](00-plan.md) | Where things stand and what is next (section 0), what waits for the owner, the brief for a session that is not Fable, the open items by area, standing rules, reference. Kept short: tidied 2026-12-11 |
| [archive/](archive/) | The plan as it was on 2026-12-11 (8,904 lines, the diary of 2026-11-24 to 12-11 in its section 0), kept whole, and every open item read out of it |
| [01-current-state.md](01-current-state.md) | Audit of the `de-pmc` branch, the `pmc-2` pipeline and the `py_datetime` prototype |
| [02-model-library.md](02-model-library.md) | `LinkedArtNet`: class hierarchy, serialisation, fluent API, `LinkedArtDate`, vocabulary registry, 100% example coverage |
| [03-timespan-parser.md](03-timespan-parser.md) | `LinkedArtNet.Dates`: parse-then-realise architecture, AST, canonical form, profiles, intents, LLM plug-in, API |
| [03-timespan-prior-art.md](03-timespan-prior-art.md) | Standards (Linked Art, EDTF, Getty) and libraries surveyed; conventions; corpus sources |
| [04-timespan-service.md](04-timespan-service.md) | Kestrel API: endpoints, request/response shapes, limits, deployment |
| [05-examples-site.md](05-examples-site.md) | Razor Pages site: example pages with C# source, playground, trainer |
| [06-corpus-and-testing.md](06-corpus-and-testing.md) | Corpus format and lifecycle, metrics, whole-repo test strategy |
| [08-corpus-contributions.md](08-corpus-contributions.md) | Operating guide: how trainer inputs become proposed entries, pull requests, and verified corpus; what is manual today |
| [09-hosting.md](09-hosting.md) | One virtual server at Mythic Beasts: Caddy, the site and the service under compose; DNS, images, GitHub app, backups |
| [../src/LinkedArtNet.Alignment/README.md](../src/LinkedArtNet.Alignment/README.md) | The alignment toolkit in a page: the approach, the store, how a string is read and decided, runs and undo, the desk; read this before doc 10 |
| [10-alignment-toolkit.md](10-alignment-toolkit.md) | Design for the transformation and alignment toolkit: goals, what to keep from PMC, the store (entities, strings, decisions), pipeline stages, the agent-string parser, reconciliation and the LUX self-echo rule, PMC and Wellcome instances, order of work |
| [07-later-alignment-toolkit.md](07-later-alignment-toolkit.md) | Earlier notes the design grew from (LUX, QLever, Postgres) |
| [11-alignment-store.md](11-alignment-store.md) | The alignment store on PostgreSQL: schema, loaders for the authority files and the Wikidata extract, what the loads and runs taught |
| [12-workbench.md](12-workbench.md) | The review workbench: users and projects, the desk, entities and variants, jobs, hosting, order of work |
| [13-workbench-guide.md](13-workbench-guide.md) | The workbench's user guide |
| [16-workbench-scenarios.md](16-workbench-scenarios.md) | Common situations at the desk, each with a real example, pictures and what the reviewer does; grows as scenarios are met |
| [17-end-to-end.md](17-end-to-end.md) | The whole process on one page, from catalogue exports to Linked Art, each step marked built, partly built or a gap; written for someone who has done this kind of work; kept current |
| [18-desk-session.md](18-desk-session.md) | What to try in a session at the desk after steps 5 and 6: each thing, what should happen, what would be a fault |
| [14-pmc-documents-sifted.md](14-pmc-documents-sifted.md) | The 2024 PMC documents sifted for what a project needs |
| [15-log.md](15-log.md) | The record, by day: what was built and measured, the runs and the queue's path, the plan's struck items |
| [upstream-issues.md](upstream-issues.md) | Findings to report to linked.art: id collisions, redirect loop, 38 examples the 1.0 schemas reject, schema file issues |
