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

## 0. Where things stand (2026-12-22)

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

**WHERE TO RESUME (2026-12-22, evening).** Steps 1 and 2 of the order below are done: the whole of pmc-2026 is
written (`reports/output/pmc-2026/full-4`, 193,753 documents, all valid against the local schema), was read through
with the owner, and was KEPT as VERSION 1 on 2026-12-22. `full-4` is not written into again.
STEP 3, THE TRAINING PROJECT, IS UNDER WAY ([20-training-project.md](20-training-project.md): his seven answers, the
table of every workbench page and what it needs, what each trial measured). Built: `training/` (the sources, an
invented history for him to read, `lessons.json` of 57 records, `houses.json` of seven planted houses), `Align
make-training` (400 ordinary records and the planted ones: 592 records, a key of 1,921 names), `Align member`. The
trial project is `training-try11`; each new trial removes the one before (`Align remove-project --dataset X --remove
--confirm X`). Planted and counted so far: the ordinary bulk (98 in 100 settled alone and rightly), lessons 2 to 5,
the families, the checks. On his word that day: the families' common-word threshold scales down on a small project;
the duplicates check pairs the project's own decided entities of one label; the import's place check is left out
where nothing was imported; the AI helpers ask Opus 5.6 first (costed at 5.5's price on his understanding).
READ 2026-12-23: the four planted towns the rules settled all went to the namesake abroad (Boston, Mass.; Kingston, Jamaica; Perth, W.A.; Richmond, Va.) and no check lists them: HIS WORD the same day: the CHECK, "places matched outside the project's home country" ("essential for British archives"; an overseas match is not always wrong but needs checking; a project may need a short profile for certain names, "Cambridge in, say, Wellcome"). COUNTED with the listing's condition (a place settled by the rules, a TGN record abroad, a string with no qualifier, a TGN place of the name at home): 38 on pmc-2026, read (plainly wrong: Devon in Pennsylvania, Belfast in Maine, Worthing in South Dakota; right: New York, Denver, Melbourne), 4 on the trial. A project now says where home is at the build (`build-project --home`, which says so when it is not given), by `Align manifest --home`, or on the Settings page ("Where home is": the gazetteer's nations and countries are suggested as it is typed and a name the gazetteer does not have is refused, the owner 2026-12-23: "it shouldn't be free-text"; `GET /v1/home-places`). CORRECTION: I had said the trial's four went abroad for want of a home place; built again WITH home (`training-try7`, try6 removed) the rules still send them abroad, because the home rule gives way to a far more written-about namesake: the check is where they are caught, and it lists exactly the four there. BUILT 2026-12-23 (check `abroad`, `/p/{project}/checks?check=abroad`; each row offers "It is right" and "It is the one at home", his word; `Align places-abroad` counts it): 38 on pmc-2026, seen in the browser, no button pressed. BY RECORD NOW, on his word of 2026-12-23 at the first page ("I'd want to see the records. It may be Boston MA in one record and Boston, Lincs in another"): each row shows up to 12 of the records its bare strings stand in, each with a ticked box; the two buttons decide the ticked ones (all ticked and none decided alone before: the entity, as before; otherwise each record through the desk's by-record act, onto the place at home or onto the entity it stands on); a record with its own decision leaves the row, and the row leaves when none waits; the count stays per place. THE PLACES AT HOME OFFERED are now all the gazetteer knows by the name, not only those of exactly the name and not only three (his word, same day: "Kingston" could not be said to be Kingston upon Thames); what LISTS a place is unchanged (4 and 38 still). It costs Perth its single button: "Perth and Kinross" is offered beside Perth. OPEN: two places at home with one chain cannot be told apart on the row (Antrim); only the home TGN record is given, not its other identifiers; the profile of names for a collection. THE TWO CHECKS THAT NEED CITED BOOKS, PLANTED AND EMPTY (2026-12-23, trial now `training-try8`, try7 removed; 600 records): lesson 12 is eight real books whose bare author has a better-known namesake, and the rules settle all eight rightly by the citing record, so "Authors whose book another record cites" lists 0, and "Identifiers joined by a name alone" 0 of 364 such joins. Both list only what an import or a person decided against the evidence. FOR HIM TO CHOOSE: (a) leave both as checks a learner fills by a wrong decision of their own, as "People aligned to a namesake" is; (b) have the reconcile USE a record's own identifiers ($0, kept today and unused), so that an earlier catalogue's wrong identifiers are an import these checks then catch: real work, and what "the training starts with the user importing a file" seems to ask, but a rule change to design with him; (c) hide them on a project where nothing can reach them. (I reported that the import's place check shows on the trial: WRONG, its row is there and hidden, and I had read the page's text and not what it shows.) HE CHOSE (b), 2026-12-23, and it needed NO rule change: the rules already take a record's own identifier as its cataloguer's decision (method `asserted`; the collector's comment saying otherwise was stale and is corrected). A planted name may carry the earlier catalogue's identifier (`had`): four of lesson 12's eight carry the wrong namesake's, one the right one. Trial now `training-try9` (try8 removed): the cited check lists exactly the 4. The joined check stays empty on a plain project (a learner's own wrong decision cannot make one either: it is by the rules' evidence), so on his word (2026-12-23, "yes") it is left out of a project's checks where it lists nothing and no row of it was ever answered. NOTICED: nothing objects when a record's identifier names a person who DIED long before the book (Adam, d. 1792, on a book of 1991); the namesake check looks only at births. SLOW, TO MEND: the query of "Entities that may be one thing" takes 16 s on pmc-2026 warm and passed its 30 s limit after a restart, failing the whole summary of checks twice (2026-12-23); MENDED the same day: the pairs linked by their records were 12 s of it; each record's links are now unnested and looked up by index, the whole is 8.5 s with the same 114 pairs, and the limit stays 120 s for a cold store (the first summary after a restart still took 67 s: every list is made then). SEEN WORKING 2026-12-23 on `training-try10` (try9 removed; built with `--exports reports/exports`, the back end started with `Api__Folders__Exports` naming that folder): the profile page showed 008 and 245 $c undecided, I decided both as a user and saved, pressed "Write the output", and 1,852 documents were written and could be looked through. SMALL FAULTS SEEN: choosing "left out" leaves "Which kind" and "Said of" on show; no kind for a statement of responsibility among those offered; the field names beside MARC tags are from my own knowledge, unchecked. CI: red on every push from 2026-12-11, one test (the API description compared with its committed copy: Windows line endings inside the descriptions); the test now brings both to one form: to confirm at his next push. BEFORE THE RUN, HIS WORD 2026-12-23 ("yes to all"): (1) A PROJECT STARTED FROM THE WORKBENCH: BUILT the same day: `/projects/new` (name, key, home from the gazetteer's list, the export sent or chosen), `POST /v1/projects/from-export`, `GET /v1/new-project`, the build's page `/p/{p}/build` (progress; it stops for the families and is carried on by a button); who starts it is its operator; the back end lets only its owners start one unless `Api:NewProjectsBy=anyone`. HIS WORDS on the file: it may be very large (so the workbench passes it on as a stream; 1.5 GB tried, 11.5 s, memory unmoved; `Api:LargestUploadMb`, 2048), and "have to be careful of cross-user access there. But also a way of getting files up later (e.g., ftp)": each person has an incoming folder of their own below the exports folder (`incoming/<login>`), is shown only that, and may build only from it; a file put there by other means (sftp, a share, mapped by whoever runs the server) is offered by name; no ftp server is built. SEEN in the browser: `training-try11` made that way from a file in my incoming folder. OPEN from it: the starter cannot add a colleague (operator, not owner); no button removes a project; MARC only; the build's log lists wikidata among sources "loaded but not in the manifest" (as the command's does? to look at); the whole build took two minutes, with the same figures as the command's (610 by the rules, 67 nothing found, 46 waiting); `training-try10` removed. (2) the places at home in a likelier order: after how written about, the one the gazetteer has most NAMES for (a borough has several, a hamlet one; a rough order), and a lone place of exactly the name is chosen to begin with (Perth). (3) the profile page hides what a choice does not need (a rule `[hidden]` in the stylesheet: `label` was shown regardless) and a statement can be given a name of its own ("shown as"), since no published term is a statement of responsibility. (4) MARC field names held against LoC's field list (Update No. 43): all agree; said in the source. (5) MOVED to after the run: the key's "alone" from a measured build needs a command that compares a project with the key, which is the "how am I doing" page's own reading: built once, with that page. THE GUIDE, first draft: `training/guide/` (his word: there, text first, pictures after the run's fixes), seven steps in the order the build has them (a project from a file; families, where the build stops; what the rules did; the desk; the checks; looking back; the output). FOUND writing it: the front page says no family is worth sorting on the trial (its threshold comes to 85 records), against the lesson: left for the run to judge; Boston was listed on ONE record though it is in three (two Houghton Mifflin, one printed for its author: the mixed case IS planted): A FAULT OF EVERY PROJECT, MENDED 2026-12-23: no collector kept a string's count of records (`source_strings.occurrences` stood at 1, at most 5, on every project), so "N records" on the abroad check and every "in the most records first" on the entity, variants and desk pages was no order; each collect now ends by counting (`CountStringRecordsAsync`), `Align count-records --dataset X` corrects a project already built (run on the trial: 253 strings); pmc-2026 corrected on his word the same day (28,023 strings; the largest now 32,389 records); the older projects (pmc, pmc-2024, pmc-families) are not; places and publishers are not in the key. SEVERAL EXPORTS BEFORE ANY ALIGNING (his word, 2026-12-23: "a user might want to upload more than one export file before they even start aligning"): today New project takes ONE file and a build one `--marc`. TO DESIGN WITH HIM: the page takes several files, each said to be more of the same catalogue or another source with a short name of its own (a source system: record numbers are kept apart by it, the output profile and the export's name are already per system); the collect step reads them all, the build stops for the families ONCE over all of them and matches once; and a file can be added to a built project later (Settings has "load again" for the one). It is also what the training's archive and third set need (three sources into one project, doc 20). A SECOND FABLE USABILITY RUN, asked for by him 2026-12-23: a fresh session works through the training set FOLLOWING THE DOCUMENTATION, and collects every "why couldn't the bench have done that for me". He leaves the timing to me. DONE 2026-12-23 (`reports/usability-run-2/findings.md`, log.md; 48 minutes by the clock, its estimate for a person three hours; 76 strings decided, 10 check rows, the output written; 5 differ from the key, one its own mistake that nothing warned of): the walk can be completed and nothing crashed. THE GUIDE IS WRONG at the desk (Jekyll, Voysey, Lutyens, "Barry, C." are "nothing found", not cards; the tick box of other spellings never showed; bare "Nash, John" was already put on the architect by a rule, a 1948 book among its records, and no check lists it), and in the Thackwray firm's order, Veitch, Longman (two families), "Cambridge, Mass" (not among the four offered). ITS TOP FIVE "why couldn't the bench": (1) INITIALS: "Surname, I." never offered the one person of that surname and initial alive at the record's date, 19 of 55 desk cards; (2) PUBLISHERS: bodies before persons, and one candidate whose place agrees accepted or chosen to begin with (John Murray 113 records, OUP 73 waited); (3) imprint abbreviations and home ("Lond" offered Pakistan); (4) conventions that are no name ("n.p.", "printed for the author", "the Institute" where the record names the body); (5) one sense of dates: dead before, or a child at, the book. BROKE OR SLOW: search finds nothing for "Western Counties"; 8 to 12 s to the next card after each decision; By hand over 10 s; set-aside cards stay in the queue's count; no "cannot tell" on an abroad row; a carried-out family left one entity with eight LoC identifiers; words never explained (minted, vote, single, exact-name, Tray). READ WHOLE AND CHECKED the same day on the untouched trial: the named cards ARE "nothing found" (minted), bare "Nash, John" as a person IS two records put on the architect by `exact-name` (one of 1948), the Thackwray order in the guide WAS wrong; NOT reproduced: search for "Western Counties" (it goes straight to the one card it finds). THE GUIDE CORRECTED (second draft: two places the work is, the wrong Nash as step 3's lesson, families as they are). PUT TO HIM, three lists: (A) the workbench, no rule touched: the card's search to expand an initial and look among the project's own people first; the project's-own label to keep the dates; "cannot tell" on an abroad row and its buttons' count; set-aside out of the waiting count; a third reason for no name (a convention); the words minted/vote/single/exact-name; the statement kinds in order; the Output page saying what still waits; the thin check using the qualifier; 8 to 12 s to the next card and By hand's 10 s; families' years column and stale figures; (B) a NEW CHECK, no rule touched: authors dead before, or children at, their book (to count on pmc-2026 first); (C) RULES, step 4's and his word, each with a dry run: initials against the project's people alive at the date; bodies before persons in a publisher field and one candidate whose place agrees; imprint abbreviations and home for places of publication; conventions that are no name and the record's own body as "the Institute"; never past a death date; titles ("Mrs") kept as evidence. HIS WORD 2026-12-23: "Do in your suggested order" (A and B now, C into step 4, then several exports). A: BUILT AND COMMITTED 2026-12-23 evening (`ea9d8ba`; Alignment 384, Api 95, Workbench 9; seen in the browser: the thin check offers Massachusetts first, the abroad row has its third answer): the desk half (search by surname and initials with the project's own first and alive-at-the-year said; the own label keeps dates; set-aside leaves the waiting count; a third reason for no name that may join the project's list; plain words; the wait for the next card was ONE query run with parallel workers about 150 times a card: 14.2 s to 0.58 s for a common place name in a read-only harness, the real pages NOT yet timed) and the checks half ("The records do not say which"; a split not listed as a pair; the thin check by the name's own qualifier; the Output page says what waits; families' years and recounting; "not counted yet"). LEFT from it: the front page's table by field still counts set-aside names; a form added to the project's not-names is taken off only in Settings; a card whose own name is a surname and initials is searched so only when a search runs; doc 16's pictures of the card are stale; `authority_records` has two identical indexes on `same_as` (one is waste); NOT built from the findings: a proposed split of a family by place, "Longman" and "Longmans" as one family, Boston pre-split by publisher (to weigh). DOCKER stopped answering during the forks' test runs (two leftover test containers; he updated Docker Desktop to 29.10 and it came back): run the test projects one at a time. B: the check being built by a fork. HIS WORD at the thin check the same evening ("could do with a map. Which of the first two is it? ... a map might not answer it"): the store KNOWS which Cambridge in Massachusetts (the entity's LoC n79061258 and tgn 7013527 are both on Wikidata's Q49111): the check is to follow that join and offer the one place, with a map link beside each place; given to the same fork. B COUNTED BEFORE BUILDING and NOT sharp enough as put (`reports/q/dead-before*.sql`): on pmc-2026, authors on a person whose source gives a death before the record's year: 934 people in 1,641 records, and of 45 read about 5 are wrong (Symes, Michael d. 1809 on a book of 2018; Carline; Craxton) and the rest are reprints, letters and artists' catalogues; kept to those with a NAMESAKE in LoC who was alive and adult then: 137 people in 283 records, and of 40 read 4 or 5 are wrong (Morley, Malcolm; Perry, Grayson; Shawe-Taylor, Desmond; Weaver, Thomas), so still about one in nine; the title naming the surname, the method and the gap do not separate them further. On the trial: 7 people. FOR HIM: a list of 137 with eight right in nine, likeliest first, or the same test used where a name is DECIDED (C5: a dead candidate and a living namesake, the living one preferred or the card saying so), or both. HE CHOSE BOTH ("3", 2026-12-23): the CHECK on the narrow condition now (a rule-decided author on a person dead before the record's year, where LoC has a dated namesake alive and adult then; 137 people on pmc-2026; likeliest first; by record as the abroad check is: "it is right" for a reprint, or "it is" the namesake chosen, for the ticked records), TO BUILD when the checks fork has finished with those files; and the same test where a name is decided, as step 4's rule C5. TRAINING DATA: invented titles repeat, so the "reprint, perhaps" hint fires falsely; the key has no publishers or places. `training-run2` kept for reference. WAS STARTED: a fresh agent, its own project `training-run2` made through New project, following `training/guide/`, forbidden the paid helper and every other project; it writes to `reports/usability-run-2/` (log.md, findings.md). No load, reconcile or rebuild beside it. AFTER IT (his word): several exports into one project. WAS, MY TIMING: after the trial's output can be written from the workbench and the learner's guide has a first draft (a run before the guide exists would mostly find that there is no guide), and BEFORE step 4's matching again, so that what it finds can shape the rule changes; no load or reconcile runs beside it, since the run's counts must hold still. THE NEXT FOUR PAGES READ on the trial (2026-12-23): Variants is a search and has work wherever lessons plant two spellings; By hand and Set aside are empty until a learner has worked at the desk, which is right (the guide sends them there after the desk); OUTPUT IS THE GAP: the page says only that the job "write-output" writes it, the workbench can start no job, and the job wants an export file below the back end's folder and a saved output profile, neither of which a project built from a MARC file has been shown to have. TRIED 2026-12-23 by command, into a scratch folder: IT CAN BE WRITTEN. `output-profile --file training/library.marcxml --marc-defaults` drafts 28 rows with 2 undecided (008, the coded dates and language; 245 $c, the statement of responsibility), and `write-records` with it writes 600 works and 600 copies, 1,107 values not placed (those two rows, and 7 names a person said are no name). So the learner's work on the output exists: say what the two rows become, write, look. What the workbench lacks, TO DESIGN WITH HIM: (1) a project's output profile drafted when it is built and shown as a page where each undecided row is decided (today a JSON file and `--put`); (2) a button on the Output page that asks the job to write, with its progress; the job wants the export below the back end's folder of exports, so a build must leave the file there. HIS WORD 2026-12-23: "1 yes 2 yes". BUILT the same day: a build drafts the profile (step `output-profile`, in the job and in `Align build-project`; a profile the project has is never overwritten) and records the export's NAME below the back end's folder of exports (`Align build-project --exports <that folder>`, or `Api__Folders__Exports`, copies the file there as `<project>-<file>`; without it the build says so and the page says why it has no button); `GET/PUT /v1/projects/{p}/output-profile`; the page `/p/{p}/output-profile` (undecided rows first, each decided as a title, name, identifier, statement of a kind, year, maker, publisher, place, subject, genre, or left out with a reason; rows with a table, a second field or a rule for some values are shown and stay in the file); the Output page's "Write the output" (new folder named by date and time, never an existing one; the job's step and last lines, then the folder). NOT YET: seen in a browser on a trial (`training-try10`, with the back end started with `Api__Folders__Exports`); the page does not edit tables (languages, media, locations), series, joined fields, online copies, housekeeping, or a statement's display name; one writing's progress is shown by reloading the page. WAS: plant the two checks
that need cited books (joined, cited); Variants, By hand, Set aside and the Output; the key's `alone` set from a
measured run; then the archive and the Dublin Core set, the guide, and doc 20's step 2, the stranger's path run
whole. ONE FINDING STILL HIS (doc 20): every family falls under the page's "the desk does as well" line on a small
project while big publishers wait at the desk.
RAISED BY HIM 2026-12-22, placed after step 3 unless he says otherwise: Wellcome as a bench project, and names
recognised in archival description (section 3, "Collecting").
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
