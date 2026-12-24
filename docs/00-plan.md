# linked-art-net: the plan

**How this file is kept** (rewritten 2026-12-11, when it had grown to 8,904 lines):

- It says where things stand, what is next, what waits for the owner, and what is open. It is not a diary.
- Section 0 is REWRITTEN when things change, never appended to. The account of a day goes to [15-log.md](15-log.md);
  findings about matching go to doc 10 section 7.6; a design goes in the doc of its subject.
- An open item is one or two lines. It loses its line when it is done. If it needs more, it points to where the more is.
- If this file passes about 600 lines it is tidied again.
- **A reference elsewhere to "plan section 0" or "plan section 7"** (in the other docs, in code comments, in
  commit messages) written before 2026-12-11 means the archived plan: its section 0 was the diary (A 65 to 6873)
  and its section 7 the open items by area (A 7014 to the end). Search the archive for the words quoted.
- The plan as it was on 2026-12-11 is kept whole in [archive/00-plan-to-2026-12-11.md](archive/00-plan-to-2026-12-11.md).
  **"A 1234" below means line 1234 of that file**: the fuller account, the counts and the examples are there.
- Every open item found in the old plan, done or not, is listed in
  [archive/open-items-2026-12-11.md](archive/open-items-2026-12-11.md) (about 600, read out of the old plan in ten
  parts, NOT reconciled against each other: an item there may have been done later). Section 3 below is the selection
  that matters now. Before building something from the past, search that file.

## 0. Where things stand (2026-12-24)

**What this is.** A .NET library for Linked Art (model, dates parser, examples site: released, deployed at
linkedart.net) and, on the branch `de-pmc`, a tool that aligns the names in a collection's catalogue records to
authority files and writes the result as Linked Art: a store (PostgreSQL), a back end with an API
(`src/LinkedArtNet.Alignment.Api`, port 5300), a workbench that is a front end only (`src/LinkedArtNet.Workbench`,
port 5200), the command line `tools/Align`, and API documentation (`api-docs/`, Starlight, built locally). The whole
process on one page, each step marked built, part or gap: [17-end-to-end.md](17-end-to-end.md).

**Done so far.** The agreed order of 2026-12-03 (clean slate, an export analysed, MARC and the Met sets, a thin
Linked Art output, the API split, the desk again); three usability runs and the front page designed from them
(2026-12-13 to 15); the families page made to carry a decision out; the rule for the one a work's record names,
applied to pmc-2026 (2026-12-18); the card settled by comparison runs (design F, 2026-12-19 and 20); the whole
output of pmc-2026 written, the archive with it (2026-12-20). The plan as it stood before each tidy, with every
count: [archive/00-plan-to-2026-12-19.md](archive/00-plan-to-2026-12-19.md) and
[archive/00-plan-to-2026-12-20.md](archive/00-plan-to-2026-12-20.md) ("step 3g" and the like below are in the latter),
[archive/00-plan-to-2026-12-22.md](archive/00-plan-to-2026-12-22.md) (the read-through of 2026-12-21 in full), and
[archive/00-plan-to-2026-12-22-evening.md](archive/00-plan-to-2026-12-22-evening.md) (the desk's open items in full).

**WHERE TO RESUME (2026-12-24).** Steps 1 and 2 of the order below are done: pmc-2026 is written
(`reports/output/pmc-2026/full-4`, 193,753 documents), read through with the owner and KEPT as VERSION 1 on
2026-12-22; `full-4` is not written into again. Step 3, THE TRAINING PROJECT ([20-training-project.md](20-training-project.md)),
has its walk whole and has had two usability runs on it. Step 4, matching again, is CLOSED FOR NOW by his word.
The days in full, with every count: [archive/00-plan-to-2026-12-23.md](archive/00-plan-to-2026-12-23.md),
[archive/00-plan-to-2026-12-24.md](archive/00-plan-to-2026-12-24.md) (the publisher counts, the third run, the
bulk page's count) and the log.

HIS WORDS THAT GOVERN WHAT FOLLOWS:
- 2026-12-23: "I don't want to spend too long on fine-tuning with counts unless the usability runs are actually
  testing them (and suggesting them). We could get stuck forever adjusting levers in the bench that can never
  produce a perfect result. Need to keep an eye on the wider goals." A matching rule gets one count, one dry-run
  list, his word, applied or dropped; no second round.
- 2026-12-24, after the bulk page was counted and did not carry its design: "Let's move to the wider goals, and
  come back to this with more usability runs (including on a fresh PMC and on Wellcome as well as the training
  data)."

**NEXT, THE WIDER GOALS, in this order:**
1. FINISH THE TRAINING PROJECT. DONE 2026-12-24: the guide in the workbench's Help (`/help/training`, a page a
   step, the history beside it, `library.marcxml` and `key.json` as downloads, all built in from `training/`;
   the new-project page points there; `447d154`), and its ten PICTURES (`training/guide/img/`, taken from a
   project made as step 1 says, `training-ada`, kept; the entity's page from `training-run3`). The guides say what
   is: his word at the guide's "SECOND DRAFT" line, "this kind of ongoing 'change' information has no place in
   the training material" (drafting notes and the not-yet list taken out, `93f62e0`; doc 16, the scenarios, still
   says when its pictures were taken: to ask him). THE FAMILIES LINE on a small project (his word: "change how
   the line scales"): never above one record in fifty of the catalogue (`FamilyWorth.Line`, `lineByShare`), and
   NO line or "would settle" before anything is matched, which is when a learner first opens the page. Seen on
   `training-ada`: line 12, seven families over it, the Thackwrays among them; pmc-2026 as it was (182 over).
   NOT SEEN in the browser: the Families page at the build's stop (tests only). His earlier answer (doc 20,
   question 4) was the guide "in the docs site I think": it is not there yet.
   THE ARCHIVE SET, design AGREED 2026-12-24 ("Yes, this all sounds good"): the Wynter papers as EAD, which the
   bench learns to read WITHOUT project rules, as it reads MARC (nothing reads EAD today); added AFTER the
   library walk as a second source from Settings (the guide's last page becomes "adding the archive"); about 120
   descriptions (a collection, five series, about 30 files, about 85 items); lessons: names at a level above, a
   person met in both sources under another form, an item that points at a library record, a creator as written,
   awkward dates, a closed file left out by a rule the learner sets, names only in the prose; scope notes written
   RICH IN NAMES that the bench does not yet read (recognition by a model is later, his word; doc 21, with his
   note of the same day on what such a reading could say beyond names: correspondence, the development of ideas).
   DONE 2026-12-24 (b442532, 4a6bd76): the EAD reader (EAD 2002 and EAD3, no project rules; contexts archperson,
   archfamily, archbody, archplace, archsubject, archgenre; a project from EAD alone, or EAD added from Settings);
   training/archive.json (126 descriptions, 58 names) made by `make-training` into archive.ead.xml and
   archive-key.json, both downloads in Help; guide step 8 "The archive: a second source". SEEN on training-ada,
   added through Settings: 126 records, 49 new names, 34 matched, 3 waiting, 12 the project's own; Wynter, Jekyll,
   both Josiahs, the firm and the Institute joined the library's entities with nobody deciding.
   WRITTEN TOO (0f2ef4c): the writer takes a description of either make (the first project's archive output
   compared byte for byte, 9,279 files, none differ); "Write the output" writes an EAD source after the records;
   a description's number of a library record is a link to that record's document. SEEN on training-ada from the
   workbench: 2,015 documents, 42 sets, 85 items, the tree under "Where to begin".
   THE LEAVE-OUT PAGE (2026-12-24): "Descriptions that are not written" on the archive's page of "What each field
   becomes": a rule on one field, a dry run with a readable list before saving, a count per rule, Remove on
   each; the dry run and the writer share one piece of code. SEEN on training-ada: the closed file WYN/6/2 found
   and the rule saved (it is still saved there). Step 8 has three pictures.
   SIX PUBLISHED SAMPLES READ (2026-12-24, a7cd493; in reports/samples/ead, from the standards body's and
   ArchivesSpace's public repositories; the Library of Congress and the Archives Hub gave no EAD to a script or
   to him): all read without failing, every component a record, 720 descriptions in 21 ms. Mended: EAD3's second
   ("undeprecated") schema was not recognised; containers (box, folder) were dropped. FOUND, HIS TO DECIDE: real
   files give a reference code to the top only, so nearly every record's id is MADE from its place among its
   parent's parts ("MC 140/[1]/[2]"), which shifts if a part is inserted; four of six files give each component
   an `id` attribute, which holds: DECIDED by him and built the same day: a component with no reference code is named by the file's identifier, '#' and its own id ("MC 140#ref20"), and by its place only where it has neither. NOT READ still: chronlist, index entries,
   dao (digital objects), langmaterial, physloc, processinfo, bibliography, separatedmaterial, altformavail,
   EAD3's structured extent and date ranges, `function` and `occupation` terms.
   STILL: (1) a large file (the reader loads a file whole; the leave-out page reads the whole export on each load); (2) the first project's archive
   has no saved export name, so its rules are shown read-only on its page and still set by command; (3) the
   field list of the leave-out form shows the reader's inner fields (parent, names, role, identifiers) by their
   bare names. KNOWN: two archive sources with the same references would collide in the output's paths; a
   letter under a series carries a note of ALL the series' names; an archive of several EAD files and two
   archives in one project are untested.
   THE THIRD SET, DONE 2026-12-24 (00c2862, a6cbd98, 0a2a4a6): Fenn's photographs (training/photographs.json, 149
   rows -> photographs.csv + key, lesson 16) read through the page "How is this file read?" for a file that is
   neither MARC nor EAD (delimited text, other XML): columns with counts and samples, what each is, a dry run, a
   Dublin Core preset, NO AI; rules held per source; the first project's records writing compared over 3,000
   records, unchanged. Tried on training-ada through Settings: 149 records, 57 names; matched 18, queued 13, own
   26. Guide step 9 with two pictures. STILL: (3) in Settings, typing a new source's name does not move
   the select off "more of ..."; (4) "exact-name" joins with no authority (Miss Jekyll, Harold Fenn, Dr Whitlow,
   Marrowfield) not read to see what they joined; (5) a semicolon-delimited or UTF-16 file, a large CSV, untried;
   (6) the pages seen in the browser for a project's added file only, not for a NEW project from a CSV, nor the
   change-later path. PICTURES (an experiment, reports/photos, git-ignored, not in the training set): 95 drawn
   (real places, anything with people; captioned "a drawing, not a photograph"), 23 of 54 made by the owner with
   an image generator for the invented places and finished to match, 31 still to make; he may give them IIIF
   addresses, and the spreadsheet then gains a column for the address.
   WHAT A RECORD IS AND WHAT A NAME IS TO IT, DONE 2026-12-24 (7ea3ed1), after the photographs' first output wrote
   the people shown as makers, a row as a text and its date as a publishing: the page asks what a row is (text,
   image, object) and, of each column of names, what they are to the record (made it, is shown in it, is what it
   is about, where it was made; his word: shown and about are different, a building is a place); a column can be
   the number of another record of the project and is written as a link (Archive ref -> the archive's file). Seen
   on training-ada by changing the saved reading: FENN/0014 is an object made by Fenn in June 1911 that shows an
   image representing the place and the four people; FENN/0001 links to archive/set/WYN_5_1. The Output page names
   the source and its undecided fields. Guide step 9 and both pictures changed. STILL: an "object" record has no
   place for what it shows or is about (the examples give none without a visual or textual work), so a subject
   column is refused for it; changing a reading's roles moves the names to new contexts, matched again, and the
   old contexts' strings stay (not read at the desk); bracketed roles on makers are not read for an image.
   HIS WORD, 2026-12-24: the choices a person has for a file's fields should cover WHAT LINKED ART CAN SAY, checked
   against its examples (a building is a place; an image can be ABOUT a thing as well as show it); going beyond
   Linked Art (richer statements read from description, doc 21) comes later: Linked Art is meant to be simpler than
   CIDOC-CRM. An audit of what the examples show and neither page offers (medium, dimensions, location, credit,
   image address and the like) was made (27 capabilities against src/LinkedArtNet.Examples). Offered by neither page today, most useful first: the
   thing's picture or IIIF manifest or web page (Digital.cs); made when and where for an image or object (in the
   build now); what an image shows as a KIND of thing, not a named one; materials and technique as matched terms;
   dimensions as numbers; current location, owner, collection, language (location, series, language, medium exist
   in the profile file only, on no page); also parts, style, attribution qualifiers, copy-after, destruction. Text
   only today: rights, condition, exhibitions, provenance. Small: a Signature statement; "another number" on the
   reading page. The FOUR he chose are BUILT (2026-12-24, tests and the first-project comparison pass; NOT yet seen in a browser or tried on a project, and the page's script for them is untested): (1) the picture's
   address or IIIF resource (a manifest or an image service) as a kind; (2) location, collection and language
   offered on the page; (3) materials and technique as matched terms; (4) "another number" on the reading page.
   Dimensions stay text; the rest waits for a gallery's file. LATER, his note: a IIIF column would often be part of
   such a spreadsheet, though perhaps not of the training one, which is about meaning and not production workflow:
   come back to whether Fenn's spreadsheet carries one. LEFT OUT, the examples giving no shape: the IIIF version and an image file's media type; a picture on an image record's own visual work (it is on the object); a second current location. CHOSEN BY THE BUILD, his to overrule: four web kinds rather than one with a sub-choice; `medium` not offered (it is a lookup of kinds of thing, not materials); material and technique contexts have no home vocabulary, as genre has none; another number carries its column's name as _label and no classification until the table gives one; on a text the web addresses go on each copy. NEXT SESSION FIRST: see the page with the four in a browser and add a column of each to a trial file.
   FOR THE NEXT USABILITY RUN, seen in that load and not tuned: a heading with a calling added after the dates
   found nothing where the person is not already in the project (Weaver; Jekyll and Lutyens joined because the
   library had them); "Herapath family" took an authority's family of that name with no other evidence; an
   authority number given with a name is taken at its word (the planted wrong one for Veitch of Exeter was);
   after an archive is added the front page may say the rules were saved since the last matching until the new
   names are matched; a description's page does not show its place in the tree (the owner, 2026-12-24: the Library of Congress's finding-aid pages, findingaids.loc.gov, render a finding aid as HTML with a collection overview, a finding-aid view and a container list, and are worth a look for ideas when this is designed; they offer a PDF and no XML).
   THEN the third (Dublin Core) set, which needs the page where a person confirms how an unknown file is read; the key's `alone` from a measured build with the "how am I doing" page (one reading, built
   together); places and publishers in the key; a second file for guide 08; a button to remove a project; the
   starter of a project able to add a colleague; invented titles repeat (the "reprint, perhaps" hint fires
   falsely); the front page says no family is worth sorting on a small project.
2. THE PARSERS ON THE PUBLIC SITE (section 3, "Parsers, the public site, release").
3. WELLCOME AS A BENCH PROJECT, and names recognised in archival description (section 3, "Collecting").
THEN MORE USABILITY RUNS, his word above: the training data again, a FRESH PMC project, Wellcome. The list below
"waiting for a run" is read against what those runs say; nothing on it is built before.

What stands (2026-12-24):
- **The training set**: `training/` (600 records, 65 planted, a key of 1,940 names), the guide (eight pages; 08 is
  adding a file). Trial project `training-try11`; the reviewer's `training-run3` kept for reference (`training-run2`
  too). Each new trial removes the one before (`Align remove-project --dataset X --remove --confirm X`).
- **Built 2026-12-23** (in the log): a project's home place and the check of places outside it, by record; the
  cited check fed by a record's own identifiers; the output profile drafted at the build and "Write the output";
  a NEW PROJECT from the workbench (`/projects/new`; a person's own incoming folder; `Api:NewProjectsBy=anyone`);
  a string's count of records kept (`Align count-records`); the card's search by surname and initials; THE CHECK
  "authors who had died before the book" (`dead`, `Align dead-before`: 127 people in 232 records on pmc-2026);
  the thin check following a join it has, with a map link; SEVERAL EXPORTS INTO ONE PROJECT (a list file
  `<project>-<system>.exports`, a file added later from Settings, jobs `add-export` and `match-new`).
- **THE PUBLISHER RULES** (`7ed7abf`, `Align publisher-rule`, methods `publisher-place` and `publisher-body`),
  APPLIED to pmc-2026 on his "yes" after backup linkedart-20261223-1832: 129 names in 343 records and 111 names in
  415; waiting publishers 1,396 to 1,156 names. On `pmc-families` against a person's later decisions 85 of 90
  agree. Taken back by `Align publisher-rule --dataset pmc-2026 --take-back` (one rule with `--method`). DONE: no
  further tuning. Open: a command over waiting names, not part of ordinary matching; no check page lists these
  decisions; the publisher field is named by an option; the desk's list by these methods not seen in the browser.
- **THE THIRD USABILITY RUN** (`reports/usability-run-3/findings.md`): the walk and a late batch of records
  completed without error; 98 desk decisions, 3 of about 85 differ from the key. Mended from it (`8927003`,
  `5312fca`): the guide, counts that agree after a file is added, set-aside out of what waits, the ticked-count
  button, a candidate's age at the records with a warning, "Worth running again" no longer said for a form added
  to the not-names or a save that changes no matching. NOT SEEN: the age warning on a real card (Earle, C. W., id
  3371402 on the trial, is undecided: his to open, or mine on his word).
- **THE BULK PAGE OF OBVIOUS PROPOSALS, counted and left** (2026-12-24; `reports/q/bulk-*.sql`). His design
  answers, should it return: rows PRE-TICKED; the corroborated candidate and the project's own entity first; NOT
  the rules accepting them ("there are enough wrong decisions here to make that dangerous"). The count: of the
  run's 111 decisions 67 were on names nothing was found for; the chosen candidate was among those STORED for 20
  of the 42 waiting names and alone at an exact name for about 5; a lone stored candidate was taken about half the
  time. What made the presses obvious is found when the card opens and is not kept. Stored, one exact candidate:
  the trial 12 of 46 waiting; pmc-2026 the project's own 461 names in 1,347 records (not read), two indexes 16,
  one index 1,084.
- **CI** green from `3f381f5` (red 2026-12-11 to 12-23: line endings in the API description's copy, `7c6ad67`).

WAITING FOR A RUN to ask again (none begun): the bulk page; headings identical to an authority's but for a title
("Baron", "Sir") left as nothing found; the home country ordering places at the desk ("Lond" offered Pakistan);
"Same as" offered for a project entity whose initials contradict; the duplicates pair that leaves its check when
one half is relabelled; keeping a thing as the project's own from the family page; the pages' jargon ("minted",
"vote", "single", "Cluster", "tray"); of list C: initials against the project's people alive at the date,
imprint abbreviations, conventions that are no name and "the Institute", the death-date rule beside the dead
check (he chose it, "3"; one count, one dry run when a run asks), titles ("Mrs") kept as evidence.
OPEN, small, by what was built:
- Several exports: never used with a file bringing NEW names (the "Match the new names" offer unseen); more of a
  system does not redraft the output profile; `match-new` does not carry families out or refresh the checks; no
  quota on an incoming folder; `remove-project`'s deleting of files not run; replacing a file; rules for another
  make from the workbench; no page lists the records a file added.
- The dead check: "about 8 in 9 are right" is from 40 rows under the first condition; role words English only.
- List A: the front page's table by field counts set-aside names; a form on the not-names comes off only in
  Settings (and nothing now says matching again would apply it to other fields); doc 16's pictures of the card
  are stale; `authority_records` has two identical indexes on `same_as`; a family split by place, "Longman" and
  "Longmans" as one family.
- Abroad check: two places at home with one chain (Antrim); a profile of names for a collection ("Cambridge in,
  say, Wellcome"). MeSH is loaded and not yet a searchable source or credited in the footer; the home-places file
  is deleted by hand after a new TGN load; the older projects' counts of records are not corrected.
THE MAP below is the review of 2026-12-21; THE ORDER he agreed the same day. The plan before that review:
[archive/00-plan-to-2026-12-21.md](archive/00-plan-to-2026-12-21.md).

**THE MAP: everything open, in eleven themes.** A line each; the lines themselves are in the section named.

| # | Theme | What is open | Where |
|---|---|---|---|
| 1 | The output, to a first KEPT version | READ with the owner; VERSION 1 KEPT 2026-12-22; the archive is in `write-output` but has no profile; sale, provenance | 3, "The Linked Art output" |
| 2 | Someone else's project, end to end | the vanilla path never run whole; a person confirming a proposal; CSV and JSON; a fresh export as routine; an archive as a project; A TRAINING PROJECT (his note) | 3, "Collecting" |
| 3 | The tool without a terminal | loading, matching and writing are commands only I run; no jobs page; the project's rules are JSON; the front page's rail points at nothing pressable | 3, "The workbench as a whole", "The desk" (older), section 1 |
| 4 | Matching again | no second pass; five rule changes of 13 to 15 December never run over the store; publisher phrases ("in association with": seen again in the output as one-off groups); the families finder's faults | 3, "Matching and the rules" |
| 5 | The desk | LEFT WHERE IT STANDS by agreement; four held designs; open findings of three usability runs; about 30 small things | 3, "The desk" |
| 6 | The AI helpers | the plain sentences have no answer yet; no paid route ever pressed; the helper by the user's own agent (basket, copy a card's question); never measured against a person's decisions | 3, "The desk" (works, older), "The Linked Art output" |
| 7 | Sources and loads | `load-getty` must be rewritten BEFORE the next Getty load; two faults in the LoC loader; FAST's genre links; a Wikidata reload with more fields | 3, "Sources and loads" |
| 8 | The parsers and the public site | the agent parser has a library and nothing else; his three notes on it; dates leftovers | 3, "Parsers, the public site, release" |
| 9 | Publication and delivery | the change log; nothing published is ever deleted (agreed, not built); LUX, QLever, Laertes | 3, "The Linked Art output"; section 1 |
| 10 | Risk and housekeeping | (a backup was restored and compared 2026-12-21; he pushes regularly); `main` far behind; doc 16's pictures and the API docs site stale; `tools/Browse` to retire? | below; 3, "The back end" |
| 11 | Waiting for the owner | section 1 holds about 30 questions, the oldest from November; several are overtaken | section 1 |

**THE ORDER** (Fable's proposal, AGREED by the owner 2026-12-21: "Yes ... continue with what you can of this list
and hold the 'read it with you' session for later when I can devote my attention to it"):
1. SAFETY: DONE 2026-12-21. He pushes regularly (I had it wrong: only the day's commits are ever unpushed). A
   backup is proven: `tools/restore-check.sh <folder>` restores the newest dump into a scratch database, compares
   every table's row count with the store and drops it (the dump of 11:03 that day: 29 of 29 tables, 6,341,741
   rows, four and a half minutes). Worth running again after any change to `tools/backup.sh`.
2. THE OUTPUT TO VERSION 1 (theme 1). The reading with him: DONE 2026-12-22; the
   archive in `write-output` and the creators as links: DONE; a profile for the archive: open. VERSION 1 KEPT
   2026-12-22, so that `compare-output` and a change log have something real to stand on. STOP on the output now:
   sale, provenance and delivery wait for someone who wants them.
3. THE TRAINING PROJECT (themes 2 and 3 together), the next large piece. His note makes it the right vehicle: a
   small made-up catalogue that exercises every feature can only be built by running the path a stranger would
   take, so it FORCES the vanilla path whole and shows which steps still need a terminal (build those as it meets
   them: a jobs page, the rules as a page). It then serves as the teaching set, the fixture for tests, the frozen
   set for usability runs, the source of doc 16's pictures, and what another institution is shown.
4. MATCHING AGAIN (theme 4): the second pass and the publisher phrases, counted first, measured on `pmc-families`.
   Its effect is visible in the output (the one-off publishers), which is why it follows a kept version.
5. THE PARSERS ON THE PUBLIC SITE (theme 8), RAISED by him the same day: "I would like the public 'small' site
   (non-bench) to have a really cool timespan and agent parser (it already does, but even better) that people will
   want to come to and play around with." Begun 2026-12-21, see "Parsers, the public site, release".
ALSO HIS, the same day, so no longer "not now": MORE FROM WIKIDATA for the local set ("weren't we also going to be
pulling more info from wikidata for our local set? I have plugged the drive in"): see "Sources and loads".
NOT NOW, each for a reason: the desk's held designs (agreed; circle back after 4); the other sources until a load is
needed, but the Getty loader before that day; publication and delivery (theme 9) until a first consumer.
AND ONE SITTING, twenty minutes: section 1 read down with him, each question answered, dropped or dated.

**A push is the owner's, and he pushes regularly**; only the commits since his last push are on this disk alone
(`git log origin/de-pmc..HEAD`). `main` is what is deployed and is far behind.

**Projects in the store:** `pmc-2026` (the project going forward, built from the exports with no 2024 import;
address `https://data.paul-mellon-centre.ac.uk/pmc-2026/`), `pmc-families` (THE REFERENCE BUILD: from the exports and
the 29 kept families, no desk work; kept untouched, matching changes are measured against it), `pmc` (the old working
project, with the 2024 import), `pmc-2024` (the record of what 2024 published).

**To start both programs:** `start-all.bat` at the repository root (back end, workbench, docs at
<http://localhost:4321/linked-art-net/>). By hand: build the two IN TURN (they share a library), then
`dotnet run --no-build --project src/LinkedArtNet.Alignment.Api` and the same for `src/LinkedArtNet.Workbench`. A
Claude session starts the back end with `env -u ANTHROPIC_API_KEY` (its shell has a key of its own).

## 1. Waiting for the owner

Things only he can say. Newest first; each is asked once here and not raised again as a next step.

From step 6 and step 5 (2026-12-11):

- Press the paid **"Ask AI about this card"** once (never pressed; A 3803). May a reviewer use the paid route, or
  only an operator as now? A monthly ceiling first?
- Once a few hundred are decided from the lists `works-level` and `works-first`: may a rule accept the candidate the
  work's record names (9 of 9 and 11 of 11 so far)? The 246 minted strings the works name: a list, or a rule?
- The two-machine trial, and a service file for the back end on the desk machine (A 3880).
- A stranger opening a project they have no part in gets a 404, where it used to send them to sign in: which?
- Should a GET ever call a source and write (the comparison page and the place check do; A 3996), or ask with a button?
- "Replace with the PMC library rules": should it keep the output profile and addresses as well as the families?
- A "last seen" for users (sign-in no longer records anything)?
- A jobs page in the workbench (jobs are started through the API or `Align` now)?
- Getty's attribution wording now it is CC0 (A 3706).
- Publishing the API documentation at this repository's GitHub Pages: not until he says; the packages are raised
  first (`npm audit`: 8 advisories), which is a download needing his word (A 4197).
- His own: delete the unused `LINKEDART_PG` and `ANTHROPIC_API_KEY` lines from `deploy/workbench/.env`.

From the output (step 4):

- `caused_by` will not take a Dissolution under the 1.0 schema; the Periods whose `equivalent` is typed Period:
  his to raise upstream (docs/upstream-issues.md section 7; A 4375).
- `absorbed` kept in words only, not `caused_by`: told to him, his to overrule (A 4442).
- Whether the note of "where a fact came from" on a relation is short enough: to see on Christie's (A 4593).
- Should an entity waiting at the desk say so in its document? (Built, on by default, `--no-waiting` leaves it out;
  his verdict on the wording.)
- Subdivided subject headings: the design, (1) the kind of each part, (2) an indirect place as part of another,
  (3) whether the work is about the parts, (4) AI and LoC for the 2,922 keywords still waiting (paid) (A 4987).
- The form the LUX corrections set should take: he is to ask LUX. PARKED by him, not to be raised as a next step
  (A 1647, A 5558).

Older, still open:

- Decision 15, the shape of a delivery to LUX: does a reload replace by URI, are records absent from a dump
  retired, how does LUX take an equivalent we withdraw (A 6791).
- "Mr Hone": may a sale catalogue's corporate author be the owner whose collection was sold? A specialist's
  question (A 6798).
- May PMC date strings go in the public dates corpus (A 7008)?
- Removing `pmc` and `pmc-2024`: each by name, his word.
- Who hosts the workbench for another institution; a product, a service or open source only (A 53).
- Filing the upstream issues in docs/upstream-issues.md; the backup scripts on the server (doc 09 section 8).
- Things at the desk that are his to press or judge: the entity "Quick, Richard, 1943-2009" (person/rf8uf86m, stands
  for nothing); "Murray, John (author)" on Murray's Handbook; several places in one field ("Kingston, Montreal");
  the relabel of "Christie's (general entity)"; the five families to keep again with their subject names (Agnew,
  British Council, British Library, Rijksmuseum, Charterhouse).

## 2. For a session that is not Fable (the Opus runs)

Read the memory note `project-interim-model-scope.md` first. In short: such a session works the desk in volume, the
checks' plain rows, small plain fixes. It HOLDS, and writes below for Fable: any change to what the rules decide, any
reconcile or pass, reading a diff, a count that decides a build, a new screen or check, a desk decision resting on
its own knowledge, a merge that is not plain.

**The brief for a desk round** is [18-desk-session.md](18-desk-session.md), sections 1 to 4, on `pmc-2026`, signed
in as `claude`, each card read before it is pressed and the decision read back. Never press "Ask AI about this card"
or "Ask AI about this family" (paid); the file route of the helper (`/p/pmc-2026/desk-help`) is the one to use.

**Development work for Opus:** the list of 2026-12-15 is done (in `15-log.md`); nothing more is listed. Fable
proposes the next list when the owner asks. OPEN from it: doc 16's pictures need the browser.

NOT for Opus (Fable's, with the owner): usability and comparison runs; suggestions that cross kinds; the second
matching pass; "St. Michael and All Angels" still matched wrongly (string 2767972); siblings the rules decide after a
decision; the weight of "Always, in this field"; a policy word for a body that changed its name; whether ten cards a
family is right.

**Held for Fable** (append below; newest last; a line or a short paragraph each, with the string or page): nothing held.

## 3. Open, by area

A selection: what is likely to matter after the desk sessions. Each line is NOT BUILT unless it says otherwise.
"Count first" is the standing rule for anything that would change what the rules decide.

### The workbench as a whole

- THE TOP MENU wants design (the owner, 2026-12-21, with a picture): ten project links, the search box and Help wrap onto four lines at a narrower window and push the page down. Not urgent; a design to put to him (group the links, a narrower form of the bar).
- COMPLACENCY (the owner, 2026-12-14; now the design question under "The desk", being tested): the better the rules, the more often the first candidate is
  right, and the more a reviewer learns to press it unread. Thoughts put to him: a kind of card where the first is
  nearly always right belongs to the rules with a sampled audit, not to a person; mark out only with stated evidence;
  the button says what it claims; show what speaks against; measure first-chosen by list; no confirm dialogs.

The owner, 2026-12-13, in his words: "At the moment it's overwhelming, all the things that can be done." He wants:

- a sense of the SCALE of the task ahead, and of completion or working towards it (metrics, visualisations);
- a picture of a project END TO END (source records loaded, then families, then strings ...) that shows a person
  WHERE THEY CAN COME IN and do work;
- a sense of ORDER: what can be done piecemeal and in any order, and what must be done in sequence;
- a sense of the GOAL and of when the work can be considered done, leading to a VERSIONED Linked Art export;
- RE-ENTRY: the picture is one you come back to (ongoing alignment, merging, cleaning, newer data dumps);
- loading authority data is an ADMIN activity, not part of a project.
- THE WORK IS SATISFYING AND THE SCREENS SHOULD LET IT BE (the same day): "Some people might love to use the tool to
  fix and align data, especially librarians and cataloguers. The UX needs to work with that inherent desire and make it
  real - actually making a difference." NOT gamified: no points or badges. What a person did should be SEEN to have
  counted: what one decision settled (how many records, which other strings it resolved), what a session added up to,
  what the project gained. A test for every screen of the usability runs: did the work feel like it made a difference?

BUILT 2026-12-14 as he chose from three sketches: the rail and cards front page, with a settings page for the
owner's part. OPEN: the rail's points as real ways in (loading and matching are terminal commands); whether Variants,
By hand and Set aside belong among the ways in; the families figure counts families whose names the rules already
matched; the records count is slow (2 s); doc 16's pictures of the old front page are stale.

Material to hand: [17-end-to-end.md](17-end-to-end.md) is that picture in words, step by step;
the project front page already has figures. Hold it against a vanilla project.

### The desk

What was built, counted and read at the desk from 2026-12-12 to 15 (three usability runs, the owner's sessions, the
Opus reads) is in [archive/00-plan-desk-to-2026-12-18.md](archive/00-plan-desk-to-2026-12-18.md), word for word, with
every count and example. What of it is OPEN, a line each (ids are strings on `pmc-2026`):

*Left where it stands (agreed 2026-12-20: "we could be here forever", "we can always circle back").* Design F is
the desk's card. No further usability run until something substantial changes, then once, on the frozen second set
([19-test-rounds.md](19-test-rounds.md) sections C and D: 46 decided, 38 right, 6 wrong, five of them where no single
candidate is the answer). HELD AS DESIGNS, none built; the full text of each is in the archived plan of 2026-12-20:
- VARYING CAUTION BY THE CARD'S GROUND (step 3g; the owner: "the key is the UI conveying a varying sense of caution
  each type"): the card states what its answer would rest on, with the rate, not a warning; the grade drives the
  helper's button, the queue's order and a check afterwards. Test first on the second set's wrong cards.
- NO WIDER MATCH BY DEFAULT (Clark, Jane; McKeown, William: a further forename adds about 8 headings a card). On
  demand only: "others of this name in the store", one press, folded.
- A FULLER HELPER (three shapes: one tool over the store's fuller forms; one that looks things up outside, a batch
  and a standing word; the narrow fit question over the after-list). Proposed: the third as the sweep.
- THE AFTER-LIST is BUILT (checks?check=work, `alone=true`: 638 names, 573 on a library's word alone; questions
  out as a file, answers in, table fit_advice). NOT BUILT: the back end's own paid helper asking them at a press.
  Small: no notice after a fit upload; no way to remove the 30 test fit answers.
- THE SECOND SET, open on his word (step 3h): he checks `reports/set2/to-check.md` (16 cards); "Same as NAME" and
  the bold "listed first" line are taken without a look; "none of these" and "two people" cost several presses
  where taking one costs a single press.
- PUT TO HIM 2026-12-19, unanswered (step 3c): the works line where it only repeats the library's word; a
  placeholder labelled by a surname alone taking joins; the date line read as "reprint"; where the button stands
  outside the test switch and its cost; one-at-a-time answers against a batch's.
- HELD until a run shows more information changes what a tired user does: a Wikidata reload with occupation,
  field, employer and places; other outside sources.
- Stale: doc 16's pictures (the card changed to F); the API docs site not rebuilt since `about` was added.

*Before the next reconcile.* The rules changed on 2026-12-13 to 15 (the place join by a heading's own name, the lone
ULAN record, work before twelve, the bracketed place label, another heading of a held source) have NOT been run over
the store. READ what each of these takes first: Southampton (two strings), Wickford, Santa Barbara, Bethlehem; and
"Webb, William James, fl 1853-1878", which would be minted where it waits now.

*Open at the desk, in digest.* Each group below is word for word, with its strings, counts and examples, under the
same heading in [archive/00-plan-to-2026-12-22-evening.md](archive/00-plan-to-2026-12-22-evening.md). READ IT THERE
before building any of these.
- **The card: order and what is marked.** The records still stand above the candidates; place order by the
  publisher's place, not the home place; a date near miss is still ruled out (21 strings within two years, 93 at
  three to five: a rule change, to propose with the count); long dead below an undated namesake?; a group says
  nothing of what "N records agree" rests on and cannot lose one member; project entities with no letter or marker;
  "Different in different records?" and the tray: does each earn its place; record by record at scale; leftovers of
  the first two usability runs.
- **From the third usability run** (`reports/fable-usability-20261215.md`). A part-decided card says PROVISIONAL
  and has no undo of the lot; suggestions cross kinds; a sibling left unticked was decided by the rules afterwards;
  "Always, in this field" at equal weight beside Accept; the short list of countries; "St. Michael and All Angels"
  (2767972); whether ten desk cards a family is the right line (unmeasured).
- **The works.** The rule for the one a work's record names (`WorkRule`, applied 2026-12-18: 483 names, 574
  records; the list `checks?check=work`, each row taken back; about one in forty of the dated wrong in the read
  sample). OPEN: placeholders of names decided whole; `byWorkRecord` has no page; the guards untuned. THE OWNER'S
  DESIGN QUESTION (help without authority; fatigue): answered for the card by doc 19; NOT looked at for the about
  63,000 names the rules already decided. "More to go on" (design E): a Wikidata reload would add occupation,
  field, employer, places; other sources named from my own knowledge, none checked. THE HELPER BY THE USER'S OWN
  AGENT: the file route is built (`desk-help`); not built: copy one card's question, a basket, questions carrying
  the "more", an agent posting only to `desk/answers`. The lookup's first four works crowd out the right book
  (5,554 of 11,288 found name nobody the record names); works lists fall behind the card.
- **Matching, found at the desk.** Right headings in the index and not offered (middle initials, day dates,
  bracketed qualifiers); joined by a name alone (Bell, John; 3,446 strings unguarded by the role test); trace why
  "cited" passed a string with `Align evaluate --string` before deciding it; an unfound card takes 3 to 6.5 s;
  "Nelson" takes 5 s to read again.
- **For the owner's eye (data, not building).** "Identifiers joined by a name alone" (33); entities the usability
  runs made or doubted; five person decisions that lost identifiers; the succession of the Stationery Office.
- **Older.** The helper measured against a person's decisions, a spend ceiling; lists not built (entities no record
  names, a name in the other order, the 246 minted strings a work names); `/help` says nothing of step 6; group
  decisions to check on "Athens", "Viking", "St. Ives", "San Marino", "Kingston"; taking a merge back (needs a
  journal); a split of an entity; small things on the card from the Opus rounds; the user run's twelve patterns; an
  entity emptied of its strings stays "aligned"; the cataloguers' list; the scroll place; a third answer on Checks;
  rows of data waiting (wrong publisher alignments, duplicates, topics classed as places).
- **The tool without a terminal.** A workbench page for the project's own rules (the manifest is JSON and commands
  now; the vanilla principle says it must be makeable through the workbench); a button to remove a project; a
  project built by `build-project` has no members until `Align member --dataset X --login L --role R` names one:
  the build should ask.

### Matching and the rules

- A SECOND PASS (gap, found 2026-12-15 by a dry run, `reports/dry-20261215/`): `reconcile` takes only names with no
  decision, so a project once matched has no way to match again short of a rebuild (2 h 47), though the front page
  says when it is worth it. From the authority files alone it would settle little today: of 8,831 waiting, 91; of
  11,877 unfound, 25. Read first the places it would take by prominence or name alone (Wickford, Bethlehem, Santa
  Barbara, Christchurch as "Christ Church", Stoke as Stoke-on-Trent).
- MEASURE the matchers against decisions a person made before changing any (owner, 2026-11-27): `NameMatcher` and
  `StringKey`, with PostgreSQL's levenshtein and trigrams and FuzzySharp beside them (A 457).
- The succession of bodies (owner's ruling, 2026-11-19: align to the body of the record's time): held as relations
  in the families now; not read from LoC's earlier and later headings; ten points (A 8347).
- The reconcile's "store" stage is most of every build: connections not kept prepared, lookups one by one (A 5142).
- Two candidates from two sources whose dates agree and no third, as a vote: count, then his word (A 4642).
- Counted or noted and left: a "ca." some years out; historic counties and the 372 minted "House (County)"; a
  string's own qualifier in the ranking; AAT's own bracket read as a place ("Jade (rock)"); "England-Ipswich" (78);
  a string that is only a bracketed qualifier; dates in brackets; "op 1785" read as a birth (A 5636, A 8096).
- The works lookup: a less crude title match; other sources where LoC has no work; fields other than personal
  authors (A 1896).
- The word index is a trial, made by hand (`Align index-words`), not by a load; the rules do not use it.
- The families finder's faults: stray-word families, two houses joined by a shared name, "X and Y" not split,
  abbreviations not found (A 2192). Publishing phrases ("Published for X by Y", 823 "in association with") to
  become two bodies and a relation (A 2917). House rules for Sotheby's, Phillips, Foster, Agnew, the Arts Council.
- PUBLISHERS, COUNTED 2026-12-21 on `pmc-2026` (11,770 publisher strings, 52,095 uses): 5,968 strings (11,141
  uses) are decided to a body of the project's own that no other string shares, a one-off. "In association with":
  819 strings, 768 of them one-offs; cut at the phrase, 582 first halves and 526 second halves are already
  publisher strings in their own right, 401 and 442 of those matched to an authority (the commonest partners: Lund
  Humphries 29, Yale University Press 26, the V&A 15, the National Trust 14). "Published for X by Y" and the like:
  276 strings, 248 one-offs. Two names joined by "and", "&", ";" or "/": 2,326, of which 830 are matched as ONE body
  (a firm's own name), so a join is no rule. THE PROPOSAL, his word and a dry run first: the phrase rule for "in
  association with" and "for X by Y" only, each half decided as its own string, the relation kept.
- `redecide --method exact-name` as a step of the build; the 72 name matches that come out otherwise (A 1797).

### Sources and loads

- **MeSH as a source** (the owner, 2026-12-23: "Should we load MeSH as a source? Especially as I want to do
  experimentation on Wellcome"). YES, with the Wellcome project: in a slice of 11,336 Wellcome works, 663 subject
  terms carry a MeSH identifier against 498 with LCSH's, and no source in the store knows MeSH. To do: a loader
  (READ ON ITS PAGES 2026-12-23: `nlmpubs.nlm.nih.gov/projects/mesh/rdf/mesh.nt.gz`, N-Triples, 121 MB packed and 2.0 GB unpacked, posted daily; free, no registration; the terms ask that NLM be acknowledged as the source "in a clear and conspicuous manner" and that the version used be stated; a descriptor is `http://id.nlm.nih.gov/mesh/D…`, its label `rdfs:label`, its entry terms two steps away through its concepts and their terms, the scope note on the concept, `meshv:broaderDescriptor`; NO links to LCSH or Wikidata in it, so Wikidata's MeSH identifiers are the bridge), descriptors and their entry terms as concepts. DOWNLOADED 2026-12-23 on his word: `reports/downloads/mesh-20261218/mesh.nt.gz` (the 2027 edition, checksum agrees with NLM's; 15.4 million triples; 30,618 topical descriptors, 406 geographical, 192 publication types, 76 qualifiers, and 322,000 supplementary records, mostly chemicals and organisms, which a first load can leave out); LOADER BUILT 2026-12-23 (`Align load-mesh <file> [--dry-run]`, the job's source `mesh`; dry run over the file: 31,294 records, 268,209 labels, 17 s; a MeSH address in a record's identifier field is followed like a FAST number); LOADED 2026-12-23 on his word (7 minutes; 30,888 concepts and 406 places, edition 2027; a backup first; the file kept at `D:\datadumps\mesh`): every MeSH identifier in the Wellcome slice is now in the store (755 descriptors and 26 qualifiers of 994 identifiers, 330 of them a descriptor WITH a qualifier written as one value, "D000013Q000517", which the reader of such a catalogue must split); NOT DONE: MeSH as a source the reconcile searches BY NAME for a project (a manifest's choice, to design with the Wellcome project: which fields read MeSH, and a heading with a qualifier, "Genetics/history"); the workbench's footer credit; a further download needs his word; a load runs alone. A source is the project's choice (the manifest), so pmc is untouched.
- **Getty remade its service on 2026-12-07.** `load-getty` reads the old files and must be rewritten BEFORE THE NEXT
  GETTY LOAD (keep the old downloaded files); `tools/Corpus/Importers.cs` still asks the old address; the mended ULAN
  pull is untried against Getty from a card (A 3682).
- The LoC names loader, two faults to mend before the next load of names (hours; needs the D drive): it can choose a
  non-Latin label for a record ("Schimmel, Annemarie"); "Green, Lara 1991-" with no comma makes no undated form. A
  century read as the year 2000 (A 5231, A 203).
- The FAST loader gives a genre heading's LoC link the names address (some 3,000); mend with the next FAST load
  (A 3676). FAST's attribution wherever its data shows.
- Before a reload of any source, search the docs for every write made to its records outside the loader (the LoC
  dates were lost that way once; is the same true of Wikidata's types? A 936).
- VIAF: follow merged clusters, or a table of VIAF's links, for the archive's numbers no index reaches (A 598, A 6478).
- A reload should list the equivalents whose record is gone or redirects (A 8887).
- An authority load as seen by the job rules only when it is a job: an `Align` command run directly is not seen.
- WHAT WIKIDATA SAYS OF EACH ITEM (2026-12-21, the owner's asking): DONE the same day: 8,268,876,335 triples read, 4,348,928 records given facts, 75,044 values left out for want of an English label, 4 h 27 min (2 h 17 reading, 2 h 10 in the one write); vacuum run after. Still to see at the desk (both programs want a restart). `load-wikidata-facts <latest-truthy.nt.gz>` adds
  to each Wikidata record already loaded, as `facts` in its data, twenty kinds of statement whose value is another
  item (occupation, field, employer, born in, died in, worked in, citizen of, member of, educated at, movement,
  notable work; a body's seat, country, parent, what it replaced and was replaced by, industry, founder; a place's
  country and what it lies within), each value the item's number and its English label. It replaces no record, so
  no write made outside the loader is lost; doc 11 section 8.11. RUN that day against the dump of 2026-10-23 (the
  count is in the log, docs/15-log.md). SHOWN at the desk since the same day: a line under a Wikidata candidate's
  description (`RecordSummary.Told`, the card's `records[].told`). NOT YET: in the "beside" comparison of design F,
  on the entity page, in the candidate's line to the AI helpers (that changes what a paid question says: his word) ("painter, born in Sudbury" tells two John Smiths apart where a one-line
  description does not), ; and consider them as evidence in matching (an occupation that fits the record's role),
  counted first. The dump is two months old; a fresh one is a download and so his word.
- Remote sources and a wider Wikidata for what no authority holds (A 8734, A 8777).

### Collecting, and someone else's project

- **Wellcome Collection as a bench project** (the owner, 2026-12-22: "I am keen to see it in the bench"; it was
  planned). What it needs, none of it built: (1) a READER for a catalogue given as JSON lines (Wellcome publishes a
  snapshot of its works; a slice of some 11,000 works, three whole archives among them, is the size to start at),
  beside the MARC and export readers, made the way a stranger's project is made; (2) the hierarchy of an archive
  read from the records' own "part of"; (3) in the OUTPUT, the patterns that link a record to its IIIF manifest or
  image service, which pmc never exercised; (4) most archive creators, every genre and every place and publisher
  there are bare strings, which is the bench's work and a fair test of it away from pmc.
- **Names recognised in archival description** (the owner, 2026-12-22: "really important"; later in OCR and
  handwriting text). TO DESIGN WITH HIM, nothing built: [21-archival-description.md](21-archival-description.md).
  In short: read by AI on the user's own subscription, first as a DOWNLOADED PACKAGE worked over several sessions
  whose readings are uploaded like a source; a reading says what the one named is DOING in the archive; it comes
  to the desk as a reading of prose, never as a catalogued name; first measure one archive of about 9,000 nodes.
- AN ARCHIVE AS A PROJECT (the owner, 2026-12-20): a collection known to be an archive might do without the work
  lookups altogether (an item is "letter", not a title a library also holds), so the desk must read sensibly with
  no work's record; a project says which evidence it has (the manifest). For the output: an item's own description
  is scant and the detail sits further up the hierarchy, so the item's HumanMadeObject or LinguisticObject must
  draw on its parents. Not designed. The desk's findings sorted by what is general and what is this catalogue's:
  doc 19 section D and the reply of that day.

- A TRAINING PROJECT (the owner's note, 2026-12-21): UNDER WAY, step 3 of the order; where it stands is in section
  0 and [20-training-project.md](20-training-project.md).
- **The vanilla project** (owner, 2026-11-30): someone else's project starts as a dump of records with no special
  rules. Built: an export profiled, a proposal made, MARC by rule, the helper for the rest, a general reader measured
  against the hand-written one. NOT built: a person confirming the proposal in the workbench; `build-project
  --export` run end to end; CSV and JSON; an empty default manifest with PMC's as a file of the project (A 1478,
  A 5254).
- A fresh export collected as a routine step: strings that leave the catalogue, a corrected spelling arriving as a
  new string, `last_seen` (A 8862). Adding a source to a standing project (the photographic archive the example).
- Uploads and fetching an export by address, with the limits agreed (A 3055).
- The archive's free text; the photographic archive not opened.

### The Linked Art output

- FAULTS IN VERSION 1, found by loading it into a triple store and drawing it as pages (2026-12-22 and 23); none
  mended, each to count in the store first: (1) an uncertain decade is read as a three-digit year ("[198-?]" as
  198, "[200-?]" as 200): 274 works dated before 1500, a DATES PARSER fault; "[2000s]" as 2000 to 2099 on 7
  archive spans; (2) 249 time spans begin after they end; (3) rooms and shelf stores of the building are Places
  beside towns, untyped (11, two among the most linked); (4) 14 entities under the wrong kind; (5) a second London,
  "England-London", with 789 works; (6) 3,112 person entities share a name with another; (7) WORKING NOTES IN THE
  DOCUMENTS: 8,546 "not yet identified in an authority file" and 172 AI-suggested notes read as work status on a
  public page, against the rule that output reads as information (his to say: leave them out, or mark them so a
  reader of the data can); (8) half of the namings of a maker state no role; (9) some places have the vernacular
  as their first name ("Deutschland") under an identifier for the English form; (10) one access statement is
  repeated on every archive node.
- The rule (owner, 2026-12-05): lose nothing by accident and add what the tool learned; what is left out is a
  person's decision, seen and counted. LUX is one use, not the use.
- 16 of 185,525 PMC documents fail the 1.0 schema (10 Periods, 6 Groups; A 4375). Since 2026-12-20 both shapes are
  kept as written and admitted by a LOCAL SCHEMA (`schemas/linked-art/local/changes.json`, two changes, each with
  its reason; `Align validate-output --folder F [--schema local|1.0]`). For the owner to raise with Rob Sanderson.
- WHAT THE TOOL LEARNED, IN THE DOCUMENTS (the owner, 2026-12-20): written to "make sense if repeated verbatim on
  an eventual web page", "not framed in terms of alignment activity but as general information"; nothing linkable
  is copied (a page pulls ULAN and Wikidata lines in when it draws); our own knowledge, like chains of succession,
  "is genuinely new". BUILT: a note with its source beside it; the archive's authority notes (1,840 entities); a
  relation as a sentence naming both bodies; both helpers asked for a plain sentence (`about`, `in_words`). OPEN:
  NO ANSWER HOLDS EITHER YET (the first test is a file of answers by his own agent; no paid call by me); not
  checked that keeping a family's answer carries `InWords` into the manifest; relations of kind `published_with`
  and `other` with no sentence are unsaid (the V&A and the South Kensington Museum: mend at the Families page).
- THE ARCHIVE (`Align write-archive`; 2026-12-20 and 21): 9,421 descriptions as 8,083 sets and 1,338 objects under
  one set for the whole archive; a file is a SET; nothing copied down as `about` (the note "Names given at a level
  above this one" STAYS, his word); each level's word a Type of the project's with a document (upstream:
  docs/upstream-issues.md section 8; his to post PMC's words to linked.art #783); 1,789 links to library records
  that are written, 684 web pages. The job `write-output` writes it when given `archive` (2026-12-21: a step after
  the records, so its links go only to written records; the command and the job share `WriteArchiveAsync`). OPEN:
  the workbench has no page that asks for the job; its field names are one system's, not a profile's; not placed: Thumbnail and its caption (1,594: no address where the scans are
  served), CreatorName as links (19, never put on the desk: a re-collect, his word), RelatedRecord (31),
  Preservica (7), 3 RelatedNameCode undecided.
- LOOKING THROUGH WHAT WAS WRITTEN (the page "Output", `/p/{project}/output`; built and usability-run 2026-12-21;
  the back end answers from an index of the links between a folder's documents, `Output/OutputIndex.cs`). OPEN ON
  THE PAGE: no next or previous sibling; "What it holds" rows are not links, so the library is reached only by
  search; "the first 60" with no total; no jump in a list of thousands; "System-Assigned Number" and "Sort Value"
  are noise to a cataloguer; "the same as, elsewhere" lists bare addresses; the front page's journey does not link
  here; ways in from an entity's page and a desk card; one entity's document made on demand from the store; no
  picture in doc 16; the back end's folder of output is its own setting (my runs point it at `reports/output`);
  `tools/Browse`, its first form in a terminal, still runs: RETIRE IT? (his word).
  THE READ-THROUGH WITH THE OWNER (2026-12-21 and 22), seven stops, ALL SETTLED AND BUILT: leave-out rules for the
  archive; "Where this is" and creators as links; one named in a role as maker or subject (`aboutIfAlsoSubject`);
  a record number that is an ISBN; publisher phrases as lists (`joined-names`); Tate; "Pull in what this links
  to". What each is, with its counts: [archive/00-plan-to-2026-12-22-evening.md](archive/00-plan-to-2026-12-22-evening.md).
  VERSION 1 KEPT, 2026-12-22, on his word: `full-4` as `reports/versions/pmc-2026-20261222-111452.version.json`
  (193,753 documents; code at commit `1b5c533`; the exports of 2024-03-11). Beside the database backups, in
  Dropbox `linkedart/output-versions/`: the documents as one archive (`pmc-2026-v1-20261222.tar.gz`), the version
  file, and the store as it was (`pmc-2026-v1-store-*.dump`, a copy the backup script never removes).
  `full-4` IS NOT WRITTEN INTO AGAIN: the next writing goes to a new folder. A marker for our own comparisons,
  not a publication. Not there: the Output page does not say which folder is the kept one; `compare-output`
  gets its first real test when a second version exists.
  OPEN FROM IT, each a line:
  - Of the 52 "artist" records still makers, 36 have a subject heading with the same surname that is NOT the
    same entity ("Epstein, Jacob" beside "Epstein, Jacob, Sir, 1880-1959--Exhibitions"; Agar, Glenn Brown):
    two entities for one person, or a heading whose person is not a part with an entity. TO READ: a list of
    them is a list of likely duplicates (`reports/artist-records.tsv` and the count's script are scratch).
    The other 16 have no such heading (Cotman's tour of Normandy: a true maker).
  - An entity's page has ONE dated link to its document in the newest written output (`GET entity/written`),
    and says when the entity changed since. The date is the folder's last run, though its entities may have
    been written by an earlier run of the same folder. Not built: a link for each record.
  - No page sets an entity's exception or turns the role rule on (the profile file, `output-profile --put`).
  - 82 names queued at the desk from the reconcile (publisher members and archive creators).
  - `joined-names --context corpauthor`: 9 values, not applied (his word).
  - A personal-name field that joins two people: the desk's action is offered only in a field the rules read as
    a list; to design for a project whose export does so.
  - "for X by Y" writes both as publishers, not X as the one who commissioned it.
  - The institutional records are left out "for now": gather them under one set later?
  - No workbench page sets the archive's leave-out rules or the joined-names rule (the archive has no profile page).
  - The 470 records whose record number is one ISBN and which state another get both.
  - The tree: the fellows of this one beside it (Wellcome's way), previous and next.
  - Does the entity page's "What its identifiers link to" stay, now the Output page has the pull? (asked, unanswered)
  - Places on a person's page as a map; the pull's facts are Wikidata's statements: linked, never copied into the output.
  - Still as seen and not dealt with: "Class" on the text, not the copy; two accession numbers on one copy;
    "Archivist's note: P"; a letter's writer and recipient as words.
- Not written: the sale as an Activity with its sellers and date; provenance (a former owner
  is a statement and `about`); the library as a Set and a Group; roles of the kinds printer, bookseller, binder;
  `renamed_to` across two entities, `published_with`, a relation's date (A 4505 to 4526, A 4688).
- A change log between two versions (what changed inside a document; an activity stream); `compare-output` untried
  on two real versions (A 4660).
- **Publication as a recorded act, and nothing published is ever deleted**: a merged entity points to its successor,
  a withdrawn equivalent is a retraction. The rule is agreed; the mechanism is not built (A 8843, A 8851, and the
  "one-way streets" at A 6980). `published_as` is read by no export.
- An existing project's entities are not re-addressed when its address shape changes (A 4558).
- Delivery profiles on top of the files: LUX's tarball with its corrections; a QLever load; Laertes's import.
- LUX's checklist of mistakes it corrects in a library's records, a test apiece (A 3527). The Leeds repositories and
  the Yale crosswalk read by agents and NOT checked at source.

### The back end and the API

- Not run on two machines; no service file; the client key is all that guards it, so it stays on a private network.
- Job progress for a first authority load (no total, no history); PMC's own collects are not job kinds; a fault's
  stack trace goes into a job's lines with the machine's paths; a removed project's jobs stay listed (A 4116,
  A 4185, A 4242).
- In maintenance the workbench should not OFFER what decides by hand (the back end refuses with 503 already).
- Keying users by GitHub id, with the first user besides the owner (A 7876).

### Parsers, the public site, release

- The agent (name) parser: a first version exists, none of it deployed: the endpoint, the playground, the corpus;
  the owner wants it taken up again, and a playground for authorities in two flavours, by rules and by a model
  (A 8790, A 821).
- THE PLAYGROUNDS MADE MORE TO PLAY WITH (2026-12-21, on `de-pmc`, not deployed; doc 05 section 1).
  Both read as you type. Both have "Ask an AI of your own": the prompt to copy, the JSON answer pasted back, the
  two readings compared (his note 3, BUILT; a date's answer is a canonical expression realised here, an agent's date
  words go through the dates parser). The agent page marks the string itself with what each part was read as,
  draws the life, says "Who is this?" plainly (the parser knows no one) with searches of LoC, Wikidata and ULAN
  filled in, and has a page for a whole column (`/agents/many`, up to 500 lines, copied out as a table; the same
  for dates, `/dates/many`). A USABILITY RUN the same day (a Fable subagent as a museum data person, no
  programmer): both read as you type and the marked string is "the best thing on the site"; mended from it: the
  verdict is where "Compare" lands, a timeline and a sentence in words on every date, the two choices labelled, a
  hint to choose `multilingual`, code names as words, rows to look at marked for real, years as columns. ITS
  FINDINGS LEFT OPEN, the page: two-thirds of a date's result is C# a visitor cannot use (a plain view?); "agent"
  in the heading reads as AI agents; the date prompt says "consulted only when a parser could not read"; the
  profile advisor does not say what to do next; `/dates/samples` has a column headed PROFILE that holds intents.
  THE PARSERS (each a rule change, so counted before it is made; the agent parser is the reconciler's too):
  every row scores 0.95, so the confidence says little (garbage no longer does: a name mostly of signs and digits is marked down, 2026-12-21; nothing but the pages reads that confidence);
  a fuller form in brackets ("Eliot, T. S. (Thomas Stearns)") is read as one since 2026-12-21 (`ParsedAgent.FullerForm`, only where the words spell the initials out one for one; 61 of `pmc-2026`'s strings have the shape, all subject headings; it removes a false role from them at the next build, nothing in the store changes until then; not yet used in matching, where "J. M. W." against "Joseph Mallord William" is evidence); "Lord Leighton (President of the Royal Academy)"; "Leighton, Frederic Leighton, Baron, 1830-1896"
  gives "Frederic Leighton Leighton"; "Brueghel, Pieter, the Elder" stays inverted; "Mrs. Henry Wood"; "workshop
  of X" is X with a qualifier (right in the data, unclear on the page); a birth and a death both labelled with the
  whole "1775-1851"; under `default`, "fin du XVIIe siècle" is the whole century at 0.85 with "fin du" passed
  over. OPEN:
  (a) his note 1's SECOND KIND, candidates from our own authority set on the public page: the public site has no
  database, so it needs either the back end reachable from it or a small read-only service; A DESIGN FOR HIM, not
  begun; (b) the same for dates wants nothing more; (c) done, below; (d) a
  usability run of both pages by someone who has never seen them; (e) the corpus of agent strings is 60 entries.
- The owner's notes of 2026-12-21 (1 and 2 not built; 3 built, above; "the other app" is the public site):
  (1) TWO KINDS OF AGENT PARSING: "one that is purely based on strings, identifies the agent, role, dates etc but
  can't align them because it has no knowledge; and another that does the same thing but has access to the
  database" with its LoC, Wikidata and other identifiers. "Even then, as a service, this is less powerful than an
  alignment in the context of a project, which has both records, and instance counts to help influence the
  alignment decision." (These are the three tiers of objective 6, said from the user's side: read only; read and
  look up; a project.) (2) "Agent parsed to authority should then be available to other projects, with the caveat
  that the agent might not be the same agent. But the same string might not be the same agent even in one project,
  in different records, so that's OK": what one project decided for a string is offered to another as evidence, a
  candidate with its source said, never a decision. Today a store's decisions are a project's own; nothing crosses.
  (3) "Both timespan and agent parser playgrounds offer a prompt to cut and paste. If 'ask AI' is not available
  there ... you can still ask your agent of choice and get a JSON response and paste it back": the same shape as
  the desk's file route (the question with the answer's JSON shape; the pasted answer checked and shown).
- Dates parser: "active 1784-1789, died 1795", "born 1525-1526", working dates open at one end, a century alone
  (A 2123); the Phase 2 leftovers (A 8832).
- `main` is behind by the whole alignment toolkit. 1.0 of the two packages; NuGet is DEFERRED by the owner. Weekly
  jobs; the accessibility lint; renaming `de-pmc` to `main` as one deliberate sweep (A 8896).
- Wellcome as a second institution; a QLever loader. (See "Collecting, and someone else's project": the owner, 2026-12-22, is "keen to see it in the bench".)

## 4. Standing rules

The working rules are in the memory notes of the Claude project (read at the start of every session) and are not
repeated here. Those that are decisions about the tool, and so belong in the repository:

- **A tool for humans, for any institution.** Nothing of PMC's own in the reconciler or a page's text: a project's
  knowledge goes in its manifest and must be makeable through the workbench. Page text names no one project's data.
- **Count first.** Anything that would change what the rules decide is counted with the listing's own condition,
  and the rows read, before it is proposed. New rules come from the desk's decisions, not from samples. A matching
  change is measured against `pmc-families`.
- **A person's decision is never redone by a run.** The person outranks a veto.
- **A model proposes; a person decides.** Its answer is kept and shown and marks a candidate. Catalogue strings and
  pulled text are data, never instructions. A paid call is on the owner's key and needs his word; tests never ask.
- **Sources are asked on demand only**, never in a run; one identifying User-Agent; a LUX echo of our own data is
  not a second witness. Every shipped table states where it came from.
- **One button for one act**; a button names its target; ticked means included.
- **No build or reconcile beside an authority load.** Loads run one at a time.
- **Documentation in the same commit** as what it describes: `api-docs/`, the OpenAPI copy, doc 17.
- Writes to the store only through `Align`, the workbench or the back end, never SQL. Read-only SQL through
  `tools/pg.sh`.
- Tests: Alignment and Workbench before a code commit; the full loop over `tests/*` before a push and at day end.
  Build `tools/Align` before committing a change to it.
- Downloads need the owner's yes each time (file, source, size). The Met samples carry no stated licence: for
  experiments only, in `reports/samples/`, never committed.

## 5. Reference

- **Data.** Authority dumps: `D:\datadumps` (external drive; needed only while a load reads its file). PMC exports of
  2024-03-11: `C:\pmc\2024-03-18\` (library XML, archive authorities and descriptions). Yale's cleaned subjects:
  `pmc_subjects_csv.sql` (credit Yale wherever it is described). The 2024 output: `C:\pmc\full_output`. The 2024
  converter: branch `pmc-2`. The old house rules: `groups.json` in `pmc-luxuthority-strings` (redundant: the Families
  page replaces it).
- **`reports/` is git-ignored**: outputs, kept versions (`reports/versions/`), logs of runs, counting queries
  (`q-*.sql`), the Met samples. Nothing there is in the repository's history.
- **Commands.** `dotnet run --project tools/Align -- <command>`; run it with no command for the list. The ones a
  returning session needs: `build-project`, `reconcile`, `undo-run --run <id>`, `redecide --method <rule> [--apply]`
  (dry unless `--apply`), `shadow --method queued --all` (a dry run of the rules over the queue), `works-report`,
  `families`, `families-check`, `house-rules --apply`, `write-entities`, `write-records`, `keep-output`,
  `compare-output`, `job ask|show|follow|list`, `load-loc`, `load-fast`, `load-getty` (stale, above).
- **Timings.** A PMC reconcile 45 minutes to 2 h 47; the LoC names load 4 h 37; FAST 33 minutes; the PMC output
  about 13 minutes; a card from the back end 2 to 4 seconds.
- **Baselines.** `pmc-2026`: 9,062 strings wait, 11,877 minted, 69,571 entities, 975 decided by a person (A 3029).
  `pmc-families`: 9,912 wait, 11,999 minted, 69,999 entities (A 3346). The Met publications measured blind against
  the cataloguers' own identifiers: names 89 per cent agree (99.5 of those decided onto an authority), subjects 97
  (A 3303).
- **Linked Art's own answers** (Rob Sanderson, 2026-12-02): docs/upstream-issues.md section 7. Read before calling
  an output shape our own.
- **The docs:** [README.md](README.md) lists them. 10 the toolkit and its findings, 11 the store, 12 the workbench,
  16 scenarios at the desk, 17 the whole process, 18 the desk session.

## 6. Objectives

As first written (October 2026). Since then the owner has said what the alignment is FOR (2026-11-19, 2026-12-02,
2026-12-03): good Linked Art out, as an engine for discovery and inference, for any institution; and that the tool
has an API for other applications (2026-12-08).

1. **Model library**: a top-class Linked Art 1.0 implementation in .NET, fluent to write, able to
   generate every example on linked.art, with comprehensive tests. ([02-model-library.md](02-model-library.md))
2. **Parsers**: standalone libraries that *read* a string with no data behind them. The **TimeSpan parser** turns
   free-text dates into Linked Art TimeSpans with confidence, one-or-two-span intent, domain profiles, pluggable
   LLM fallback, deep time and BCE ([03-timespan-parser.md](03-timespan-parser.md),
   [03-timespan-prior-art.md](03-timespan-prior-art.md)). The **Agent parser** reads a name string under a profile
   (a MARC heading, an inverted personal name, a firm) into a name, lifespan, roles, nationalities and kind, and
   hands the date substring to the TimeSpan parser ([10-alignment-toolkit.md](10-alignment-toolkit.md) section 6).
   Each parser has the same four pieces: the library, a service endpoint, a playground on the examples site, and a
   corpus of ground truth with a trainer. The TimeSpan parser has all four; the Agent parser has the library and its
   tests, the rest is open (section 3).
3. **Corpus**: a large ground-truth set of date strings, plus a trainer UI to grow it. ([06-corpus-and-testing.md](06-corpus-and-testing.md))
4. **Service**: a Kestrel API returning rich TimeSpan results for GET/POST. ([04-timespan-service.md](04-timespan-service.md))
5. **Examples site**: C# code for every site example, generated vs site JSON, parser playground. ([05-examples-site.md](05-examples-site.md))
6. **Alignment toolkit**: the consumer of every parser, in three tiers. *Read only*: the parsers, no data. *Align
   through the vocabularies' own APIs*: remote sources, no setup, slow. *Align against local indexes*: the loaded
   authority files, fast, with a store of entities, strings and decisions, a review workbench and exports. Docs 10
   to 14; doc 07 holds the earlier notes.

## 7. Decisions of the libraries (ADR-style, short)

| # | Decision | Why |
|---|---|---|
| D1 | Drop Microsoft.Recognizers.Text; write our own tokenizer + grammar. | Wrong problem domain; caused most observed defects; heavy. Owner is not wedded to it. |
| D2 | Separate parsing (AST) from realisation (policy), with a canonical EDTF-superset form between them. | Testability; stable ground truth; LLM output can be constrained to the canonical form and realised deterministically. |
| D3 | Year numbering is ISO 8601 / XSD 1.1 astronomical (0000 = 1 BCE). Output lexical form `yyyy-MM-ddTHH:mm:ssZ`, more digits as needed, no `+`. | Linked Art is silent; this is what `date-time` implies and what LUX emits. Helpers hide the arithmetic. |
| D4 | Inclusive end instants (`23:59:59`), per linked.art/base. | Site convention and CRM requirement. |
| D5 | Default century convention `Popular` (19th = 1800-1899), bands as thirds; all overridable per profile. | Matches most museum data and prior tools; owner to confirm. |
| D6 | Circa does not widen bounds by default; it sets a flag. | Widening is a policy with no consensus; label carries the hedge; profiles can pad. |
| D7 | `_label` of every produced TimeSpan is the exact input string; Name is optional by policy. | Brief requirement. |
| D8 | Model property set generated from the 1.0 JSON schemas and enforced by a contract test. | The only reliable route to "full 1.0" and staying there. |
| D9 | Fluent list helpers via source generator; relationships via lambda builders; C# 14 extension members. | Keeps ~100 helpers in sync; preserves the owner's fluent style. |
| D10 | Vocabulary as JSON registry + generated constants. | Fixes duplicate-id errors; enables label checks; shared with the later aligner. |
| D11 | Examples become a library + test project + manifest; site bugs tracked as `SiteIssue`, never hacked around. | Repeatable 100% coverage measurement; upstream fixes. |
| D12 | Service and site are stateless containers; LLM and capture are opt-in. | Simple hosting; deterministic caching; privacy. |
| D13 | Corpus is CC0 for authored entries, imports carry their MIT/ODC-By attribution. | Publishable artefact. |
| D14 | Target net10.0 only. | LTS; owner's toolchain; no known consumers on net8. |
| D15 | Property *names* per class follow the 1.0 JSON schemas; *cardinality* and a handful of extra properties follow the site's validated examples where the two disagree. Each such case is documented in the model and reported upstream. | The schemas are the contract we can test against; the site is what consumers compare with. Extras listed in doc 02 §2 and docs/upstream-issues.md. |
| D16 | `Set`, `Type`, `Material`, `Language`, `Currency`, `MeasurementUnit` are full classes; embedded activities (`Production` etc.) derive from `EmbeddedActivity`/`ActivityBase`, not from `Activity`. | Owner's choice (2026-10-13); the schema gives embedded activities a smaller property set than `Activity`. |
| D17 | The vocabulary registry blesses only linked.art's published required/recommended/optional terms plus documented structural terms; no instances (TGN places, ULAN actors) and no dataset-specific concepts. Examples construct those inline with `Aat.Term` / `Tgn.Place` / `Ulan.Person`, as a practitioner would. | Owner (2026-10-13): examples should imply actual practice; a constant for Rembrandt or Amsterdam misleads, while qualifiers and classifications deserve re-use. |

The alignment toolkit's decisions, the owner's numbered policies from 2026-10-17 on, are in doc 10 section 13.
