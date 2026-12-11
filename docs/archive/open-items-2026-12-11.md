# Every open item read out of the plan as it was on 2026-12-11

The old plan ([00-plan-to-2026-12-11.md](00-plan-to-2026-12-11.md), 8,904 lines) was read in ten parts on 2026-12-11,
each by a separate reader (Claude agents) asked for: A, what the text says is open; B, what waits for the owner;
C, decisions and standing rules; D, facts a later session would need; E, blocks other sessions are told to read.
Their ten reports follow as they were returned, unedited.

**How to read it.** Line numbers are lines of the archived plan. The parts were NOT reconciled against each other:
an item listed as open in one part may have been built later (the old plan's diary ran newest first within
stretches, and its section 7 was older than its section 0). "(unsure)" is the reader's own mark. Nothing here is
an instruction; the selection that matters now is section 3 of [the plan](../00-plan.md). Search this file before
building something that may have been thought about before.

## Part 1: lines 1 to 917

Holds: the short version; the held items answered, the archive collected (2026-11-27 to 29).

Chunk01 = original lines 1 to 917 of docs/00-plan.md, read in full. Original line = chunk line minus 1; the numbers below are ORIGINAL line numbers. Entries here run oldest to newest inside section 0 (2026-11-27 to 2026-11-29).

### A. OPEN ITEMS

From "The short version" (written 2026-11-15), heading "## The short version (written 2026-11-15 at the owner's request":
- Agent-name parser: service endpoint `GET /v1/agent`, playground page and `corpus/agents` are on the working branch, not deployed; "how far each goes has not been checked". Owner wants the agent parser work and a service for it taken up again (section 7, Parsers). L16-19
- `main` (deployed) is behind by the whole alignment toolkit; everything runs on the owner's machine only. L22-24
- Records in the store (doc 12 section 14): the findings list, the collect's matching and record decisions are not built. L28-30
- Pipeline runner (collect strings from a fresh export as a routine step, PMC first): not built. L31
- Write stage (aligned records to Linked Art, export to LUX); before it, publication as a recorded act and the rule that nothing published is ever deleted: not built. L32-33
- Workbench jobs, runs and indexes pages; the trainer moving into the workbench; "Ask for help" at the desk: not built. L34
- Aligning through the vocabularies' own APIs (user with no local indexes): not built. L35
- Wellcome as second project; a QLever loader: not built. L36
- Phase 4 hardening; NuGet publishing deferred by the owner. L37

From "## 0. Resume point (written 2026-11-24 night; the one place" (state line of 2026-11-24/27):
- 63 findings open on the cataloguers' list (as of 2026-11-24). L69 (unsure, old count)

From "- 1, THE HYPHEN FRAGMENTS (summary lines 3 and 14), DONE 2026-11-27":
- "Eliot, T--S--(Thomas Stearns)" left for the cataloguers (initials, not a hyphen). L125
- The matcher takes a topic or a qualified name for a place ("Wells" on a place; "Narcissus (Greek mythological character)" on "Battles Wharf" by exact-name). L128-130 (unsure: item 5 mended part of this)
- Edition-or-series question: editions ("Summer Exhibition (1917 ...)", "International Architectural Exhibition (15th ...)") went by exact-name onto their series; put to item 7. L130-132

From "- THE DESK'S SEARCH AND INITIALS (the owner at T. S. Eliot's card" (2026-11-27):
- A search by any words in any order over ten million labels wants its own text index; waits for evidence that the name search fails often. L138-139

From "- 2, THE MINTING CLASS AND CO-PUBLISHERS (summary line 15)" (2026-11-27):
- Odd members of a split publisher list are minted as they stand ("New York : E.P. Dutton & Co", "distributed by A. Zwemmer", "and 11, Paternoster Buildings"): a place prefix and a role phrase to be read off them, counted first. L146-147, L167-168
- A few bodies with no word of a body whose entity stood from before stay minted as persons ("Alnwick Garden"). L161 (unsure)

From "- 3, THE UNTANGLING FAULTS (summary lines 1, 2, 10 and 17), DONE 2026-11-27":
- Decisions made before 2026-11-27 carry no `folded` and are not unfolded by Undo. L176-177
- Four residues wait at the desk on placeholders of their own: "Houses of Parliament", "Palace of Westminster", "Alfa", "Arts Council Collection, Hayward Gallery". L191-195
- A card opened by its id alone has no list and goes on in all fields. L190 (unsure, may be by design)

From "- 4, THE FIFTH CHECK, "PEOPLE ALIGNED TO A NAMESAKE"" (2026-11-27):
- 73 rows left on the namesakes list (/p/pmc/checks?check=namesakes) for the next desk run. L216
- LOADER FAULT, not mended: a birth written "2000-" is a source's "twentieth century" read as a year (LoC and Wikidata); it will also make date conflicts at the desk; mending needs LoC and Wikidata loaded again. L203-205, repeated L286
- The fifth check reads the first record's year alone (blind to one string naming two people). L302, L329

From "- 5, THE DATE AND SINGLE-CANDIDATE RULES" (2026-11-27):
- Not reached: a "ca." some years out with nothing stated (Pugin). L245
- Not reached: historic counties (Middlesex; Lancashire for Salford); only three of the 372 minted "House (County)" strings moved. L260-261
- Not done: an unqualified string against a variant with a kind ("Gothic style" onto "Gothic style (Writing)"); a clashing place the walk does not resolve (St Peter's, Helperthorpe). L263-264
- "Tatton Park (Cheshire)" went single to queued, not traced. L273
- AAT English-only reload: not measured, decisions that kept their method and changed their concept. L279
- Headings bearing the name only as a variant ("Hardie, William" on "Hardie, Bill, 1916-1995") are left to the desk. L253-254

From "- THE OWNER'S CARD, "Adam, Robert (author)" (string 14015)" and "- "GIVE EACH RECORD ITS OWN", BUILT 2026-11-27 evening (7a18a1e)":
- Stored evidence is as the run wrote it until the next reconcile; a candidate the last run ruled out on the first record is missing from the by-record panel's choices until "Look again" or a reconcile. L297-298, L328-329
- The panel's lookahead reads only stated births: a body or a place that differs by record gets no sentence. L327-328
- No test of the "Decide each record as chosen" handler; the workbench tests do not reach it. L325-326

From "- THE PANEL, LATER THE SAME EVENING (c49cbff and after)" (2026-11-27):
- Ask-an-AI as a second opinion before the press on risky cards, with a record of how often its view and the reviewer's first choice differed: "Not built; to design with him" (item 7). L343-351

From "- THE REPRINT SIGN, BUILT 2026-11-27 night" and "- THE EDITION STATEMENT, the same night":
- After the edition field, the further reprint sign is a lookup outside (Library Hub by title) or a model: not built. L364-365
- A heading told apart by a qualifier ranks below its undated namesake (LoC no2015029990 at 0.85 under namesakes at 1.00). L370-371 (unsure: the unasked fetch and the citing-candidate-first were built after; the ranking itself is not said to be changed)
- The rules do not read the edition statement; the born-too-late veto could leave a reprint out of its first year. L383-385 (the author rule was counted and decided NO, see C)
- `<series>` is shown and not yet used for the publisher hints. L385
- The library export's other uncollected fields (notescsvx beyond its place segment, collation, relcat, accloc) are not looked at. L385-386

From "- ITEM 6 BEGUN, 2026-11-27 night":
- "A candidate whose own source cites a record of the string leads the card": NOT SEEN LIVE (reports/r1.sql: none); to watch for at the desk. L411-413

From "- WHERE THE DAY ENDED, 2026-11-27 late (the owner shutting down). RESUME HERE.":
- ULAN's sources are in the Getty files too and are not read. L442-443

From "- FOR LATER, THE OWNER (2026-11-27, at shutdown): MEASURE HOW WELL THE MATCHING MATCHES":
- Measure the matchers against decisions a person made, before changing anything: PostgreSQL `levenshtein` (fuzzystrmatch) and FuzzySharp 2.0.2 as pmc-2 used, with pg_trgm as a third, beside the present rules. (1) `TitleCitation.Cites`: recall and false matches over hand-decided personal authors, at the present rules and at trigram thresholds. (2) `NameMatcher` / `StringKey`: against human decisions where the name chosen scored under 0.97 or was found only by search. L457-468 ((1) was partly answered by "THE CITATIONS MEASURED", L504-527; the trigram and levenshtein comparison and (2) are not said to be done)

From "- TO BUILD NEXT SESSION, the owner's question at shutdown" (2026-11-27):
- The store should remember where each source's file was loaded from; a step that needs the file looks for it first, and says which file, where it was, that the drive may be unplugged and what to run; a reconcile never fails for it; the workbench says the same on a card. L479-483 (unsure: citations later moved into `load-loc` itself, L629 and L884-891, which may remove the need)

From "- THE CITATIONS AND MORE THAN ONE PROJECT (the owner, 2026-11-28":
- The Linked Art output goes to the external drive: its path a setting, checked before the work begins. Not built. L500-501

From "- THE CITATIONS MEASURED, 2026-11-28":
- Ten queued strings have two citing candidates (Macaulay, Williams: two people; Reeves: LoC's duplicates): for the by-record panel. L526-527

From "- THE ARCHIVE'S AUTHORITY FILE AS EVIDENCE (the owner, 2026-11-28":
- A prior of the collection ("the institution holds this person's papers", or has its own authority record) shown on library cards and counted before it decides: not built; wants the archive in the store first and a count after. L554-556, L727-728
- A seventh check, "a library string decided onto another record than the archive's own authority of that name and dates": not built. L556-557
- 68 library strings still waiting whose names are also in the archive (35 + 8 subject, 25 personal-author): the archive as evidence for them. L546-548

From "- THE WIDER PICTURE, asked by the owner 2026-11-28":
- Opus's findings partly done: 9 labels (vernacular place labels, old firm names); 12 (a clashing place); 15's topics filed as places and the "House (County)" strings. Open then: 5 ask-an-AI (design); 8 the wrong alignments and the duplicates met. L571-575
- A pass through the 750 lines of Opus's entries marking each note done or open, due before the next Opus round. L576-578 (unsure: L916 refers to an entry "THE PASS OVER OPUS'S ENTRIES" as existing)
- Clean slate, not yet and not by wiping: run `pmc-2024` (import as baseline, then rules) and `pmc-fresh` (sources seen for the first time) as projects beside `pmc`, compared string by string. Needed first, not built: (1) the hand decisions (773 by a person, the by-record ones, joined hyphens, notes) exported and replayed onto another project; (2) the published identifiers kept (PMC's URIs are in LUX), told to a fresh project by string; (3) one command that builds a project from its sources end to end (doc 10's pipeline runner, step 4). L586-597
- VIAF: of the archive's 949 VIAF numbers 629 are on no project entity; count whether they resolve through the links LoC records carry (the `same_as` index now exists, schema 19, L737-738), then a table of VIAF's links (cluster, source, id) from the last dump only if many are still out of reach. L598-608

From "- BUILT AND SEEN, 2026-11-28 afternoon, in the order the owner agreed":
- Sixth check "Authors whose book another record cites": 519 rows left, "the owner's, or mine on his word"; after the stretch `find-cited` gave 526 rows for 519 strings (L890). L619-626
- `find-cited` is to be run after every load of citations or reconcile. L620-621
- The by-record panel's line saying which candidate's source cites each record: not seen live. L627-628

From "- ITEM 6, MORE OF IT, 2026-11-28 afternoon" and "- ITEM 6, A THIRD BATCH, 2026-11-28 late afternoon":
- "Same as X" once, where an entity holds two of a card's records: NOT SEEN on a card. L648
- The jump after a decision ("Same as" the entity just chosen at the next card's head): the block seen, not pressed. L664-667

From "- ITEM 6 CLOSED, 2026-11-28 evening, with what is handed on":
- UNMERGE IS NOT BUILT: a merge keeps no account of what it moved, so a way back needs a journal written at the merge. For item 7. L681-682
- Duplicates Opus met: 18 entities whose only identifiers are VIAF and LUX beside a better-identified entity of the same label and class (14 places: Derby, Manchester twice, Leicester, Newark, Amherst; 2 bodies, 2 persons), 21 strings; a list for the desk in the second Opus round, the query reports/w1.sql is the list. L683-686
- Labels made before 2026-11-27, counted (reports/w2.sql), NOT CHANGED: of 22,110 persons 16,013 have no year in the label; 1,001 (1,141 strings) have a LoC heading of the same name with dates; 1,946 are in natural order with an inverted string. A relabelling pass is a decision for item 7 ("labels"). Also TGN's vernacular labels and old firm names (L674). L687-691

From "- THE ARCHIVE'S COLLECTOR, THE DESIGN PUT TO THE OWNER 2026-11-28 evening" and "- THE ARCHIVE COLLECTED, 2026-11-28 evening (d64dace":
- Not in the step: persons and places named in the archive descriptions' free text. L726
- The photographic archive (its EAD, LIDO and the constituents spreadsheet) not yet opened. L726-727, L768
- The output stage is to give the old `archive-authority/<RecordID>` address as the entity's former address (the RecordID is kept on the record for it). L724-725
- 117 archive strings queued because "the identifier is not in the local indexes" (VIAF numbers the store cannot follow): count again with the index, then decide on a VIAF links table. L766-767
- The card for an archive name not seen in the browser. L768
- 3 description codes the authority file does not have. L741 (unsure, a noted oddity)

From "- THE STRETCH STARTED, 2026-11-28 about 18:40" and "- THE STRETCH DONE, 2026-11-29 00:11":
- The 12 subject-heading moves INTO the queue or out of a decision to read, each: "Vettriano, Jack, 1951-", "Day, Lucienne, 1917-2010" (exact-name to queued on another entity); "Grindlay", "Sunderland", "Pierce", "Artur", "Heaton" (single to queued); "Armanni", "William Helburn", "Burt Franklin", "Parsons", "Bishop", "Leigh" (minted to queued). L901-905, L914
- The 19 archive names at odds to be looked at and logged at the desk for the cataloguers (wrong VIAF numbers: Boultbee, Campbell and Lawrence given Alexander Graham Bell's, Webb, Sandby; mistyped dates: Hearst 1836 for 1863, Birley 1922 for 1982, Finberg, Chippendale; "Jennens & Bettridge" a body in the persons' file); some are dates in words and may be no slip. L760-765, L914-915
- The workbench to be started (stopped since the stretch). L915-916
- Then the second Opus round, briefed by "THE PASS OVER OPUS'S ENTRIES". L916
- Archive queue: 204 queued (117 identifier not in indexes, 19 at odds, 68 ordinary); library queue 2,382. L908-911

From "- FOR ITEM 7, READ AT THE OWNER'S ASKING 2026-11-28" (chai-engine):
- Before any use of a model: export a few thousand decided pairs (string, record, candidate, right or wrong) and see what a model says of them; unanswered: whether the weights and licence are open, what machine they need, how a .NET tool calls them. L807-810
- A list of where a learned name reader and the rules disagree; the archive collect found forms the parser misread ("Colvin; Sir; Howard Montagu" mended; "active 1740, died 1779", "born 1757, died 1780 or 1782"). L797-800 (unsure whether the two date forms were mended)

From "- THE OWNER ON THAT READING, 2026-11-28, for item 7":
- A PLAYGROUND FOR AUTHORITIES IS WANTED, to design with him: the name parser back on the public site beside the dates parser, in two flavours shown as two: (a) mechanical, by rules and profiles, on the present linkedart.net host; (b) knowing, a model behind a setting (local served first, hosted as second opinion), with readings made beforehand for visitors with no model. L821-838

From "- A DESIGN NOTE FROM THE OWNER, 2026-11-28, "for adding to design notes":
- Two tiers (always-on site; on-demand back end holding store, workbench functions, model) with an HTTP API between; to settle then: where sign-in lives, long work as jobs, whether workbench pages move to the front end, cold start, the dates trainer's queue and submissions kept in files by the public site. "Nothing to build now", not decided. L841-881

### B. WAITING FOR THE OWNER

- "Not stated anywhere yet": who hosts the workbench for another institution, or whether each runs its own; product, service or open source only, and when; whether PMC serves its own Linked Art publicly after LUX. Short version (2026-11-15), L53-55
- `git push` is the owner's word (commits local on `de-pmc`; "nothing pushed, the branch far ahead of origin", L454). "## 0. Resume point", L73-74
- Entity person/rf8uf86m "Quick, Richard, 1943-2009" (one identifier, no strings): "THE OWNER'S TO REMOVE OR KEEP"; nothing in the workbench deletes it. "- "GIVE EACH RECORD ITS OWN"" 2026-11-27, L317-318; repeated L342
- A bulk fetch of every queued card's candidates from id.loc.gov and the Getty is "THE OWNER'S TO SAY, as a bulk call on others' services". "- ITEM 6 BEGUN, 2026-11-27 night", L414-416 (LoC part overtaken by the bulk file; the Getty/ULAN part still stands)
- The sixth check's 519 rows: "the owner's, or mine on his word". "- BUILT AND SEEN, 2026-11-28 afternoon", L626
- Item 7's design conversations with him: ask-an-AI second opinion (L343-351), edition-or-series (L132), labels and whose form wins (L689-691), unmerge (L681-682), the authorities playground (L832), the two-tier API ("we can discuss all this in depth later", L868).
- "THE WIDER PICTURE": "his rulings to be added here as he makes them"; only the order was ruled (L632-637). The clean-slate plan and the VIAF links table are the assistant's view, not ruled. L564-565, L586-608
- Labels: a pass relabelling about three thousand entities is his decision. "- ITEM 6 CLOSED", L689-691

### C. DECISIONS AND STANDING RULES

- How the plan is kept: section 0 is rewritten at each day's end, never appended to; the day goes to docs/15-log.md, findings to doc 10 section 7.6; section 7 lists what is open and loses an item when done. L60-63 (the chunk itself shows section 0 was appended to instead)
- Branches: `main` is what is deployed; `de-pmc` is the working branch. L23-24
- Owner, 2026-11-15: two uses of equal weight (alignment for transformation; showing cataloguers what their sources could say better); a tool for other institutions, not a PMC tool; this project ends at good Linked Art out, further goals go in another repo. L39-51
- Way of working: the assistant drives the workbench as a user signed in as `claude`; the browser has one sign-in, so say whose a drive is when it begins and ends; SAY BEFORE A RESTART. 2026-11-24, L70-72
- Which model works (owner, 2026-11-25): a session that is not Fable does the desk in volume, the checks' plain rows, small plain fixes and housekeeping, and holds: any change to what the rules decide, any reconcile or pass, reading a diff, a count that decides a build, a new screen or check, a desk decision resting on its own knowledge, a merge that is not plain. Held items are written in the plan a line each; memory file `project-interim-model-scope.md`. L76-83
- Order agreed for the held items (2026-11-27): 1 splitter, 2 minting class and co-publishers, 3 untangling faults, 4 born-after-the-book check, 5 date and single-candidate rules, 6 card wording and buttons, 7 design conversations. Items 1 to 6 are done or closed in this chunk; 7 is open. L85-87
- Owner's ruling on the order, 2026-11-28: rest of item 6; one stretch (archive collect, LoC reload with citations, `find-cited`, one reconcile); the pass over Opus's entries and the second Opus round; then item 7. L632-637, L692-694. The stretch finished 2026-11-29.
- Method worth keeping (2026-11-27): dry-run the rules over the queue before any reconcile with `shadow --method queued --all`, once with committed and once with new rules, compared string by string (reports/shadow_diff.py); count first, then read rows. L230-234
- Hyphenated names (owner's word, 2026-11-27): kept in the store's table `hyphenated_names` (schema 15), by name, as a reviewer's decision; listed for cataloguers under "Hyphens the export lost", said not to be the catalogue's errors. L110-121
- AAT is loaded with English labels only (`load-getty --languages en`); ULAN and TGN whole; language is a project's option. 2026-11-27, L276-280
- Author rule and the edition statement: counted, NO, not built; "dead before the record" alone would be wrong one time in four; these stay at the desk. 2026-11-27, L389-398
- The "one record each" pairing is left as it is (no date required on both sides). 2026-11-27, L283-284
- Records' working dates against a string's life are the desk's, not a mint (finding 93 widened). L265-266
- Citations: every LoC record's citations are read by `load-loc` itself and kept on the shared authority record by URI; only the match of a citation to a project's titles is per project and is never stored on the shared record. Settled with the owner 2026-11-28, L486-501
- The Linked Art output goes to the external drive, path a setting. Owner, 2026-11-28, L497-501
- Rule "cited" (`DecisionMethod.Cited`): in a `namesMakers` field the one candidate whose source cites a record of the string decides; not where two cite, nor one of age for only some records. 2026-11-28, L612-615
- Archive: all of a project's sources are collected before a full reconcile; the cataloguers' identifier on an archive authority is their decision (rule "asserted"), it "defers to PMC archivists", though it may still be added to the list of things thought wrong in source records; at odds only when a birth or death is more than ten years apart (`AssertedYearsApart`). Owner, 2026-11-28, L731-733, L753-755
- A field that names what a record is ABOUT (subject heading, archive name) rules a person out only when born after the latest year the records reach, with no fifteen-year margin. 2026-11-28, L750-752
- No VIAF load as a fourth name index; only its links if needed (the assistant's view, design step 4 "No VIAF load"). L598-601, L723
- Matching changes: "the measure first, then whichever matcher it favours; not a change to make on feel"; "too fuzzy and it matches too much". Owner, 2026-11-27, L457-468
- Models: rules that say why, counted and read, decide; a model's place is the residue and the second opinion; its suggestion in the UI is a lead to check, never a decision. 2026-11-28, L806-807, L828-829
- Owner, 2026-11-28: "we are building a tool for humans to use"; his interest is the UI and the surfacing of the process. L813-815
- Two-tier direction (owner, 2026-11-28, not yet decided in this chunk): the front end keeps no database server and none of the project's data, only small local state in files or SQLite; "nothing a reviewer decides lives only there"; the first back end a machine under his desk over Tailscale; the front end must not break when the back end is off. L841-881
- Clean slate: not yet, and not by wiping; nothing decided by hand is to be asked twice (the assistant's view). L586-594

### D. REFERENCE FACTS

- Last full run at the chunk's end: `run-20261128-233140-u38ysc` (37 min): considered 47,215; overridden 84, matched in store 6,531, accepted 11,442 (vote 5,810, single 2,434, exact-single 3,198), queued 2,556, minted 10,551, lists 698, compounds 15,353; second pass settled 97. L884, L892-893
- Earlier runs for comparison: kfg394 (`run-20261124-131349-kfg394`); `run-20261127-100528-s9t8kg`; `run-20261127-150511-bdamw3` (queue 2,682, schema 19). Diffs: reports/diff-20261127.txt, diff-20261127b.txt, diff-20261127c.txt, diff-20261129.txt (u38ysc against bdamw3). L67, L152, L228, L269, L894
- Queue after the stretch: 2,586 valid queued decisions; library 2,382 (was 2,706), archive 204. L911
- Archive decided for the first time: of 2,082 names, asserted 827, vote 419, single 258, exact-name 217, exact-single 39, minted 118, queued 204; of 18 families, minted 10. Preview: reports/preview-pmc-20261128-183532.csv. L756-759, L907-910
- Schema versions in this chunk: 15 `hyphenated_names`; 16 records-by-title index; 17 `cited_elsewhere`; 18 index for a person's last decisions; 19 index on authority records' links (about seven minutes to build). L112, L354, L619, L641, L738
- Data dumps: D:\datadumps (external drive, must be plugged in for a load; not needed after the read); LoC names `D:\datadumps\names.madsrdf.nt.gz` (7 GB). L277, L431, L889
- LoC full load with citations: `load-loc "D:\datadumps\names.madsrdf.nt.gz"`, 3 h 32 min, 724,396,296 triples, 10,493,874 records; a staged object is cut at 2,000 bytes (`TripleStaging.Indexable`, f549555) after the first load failed at an index row limit of 2,704 bytes. L885-889
- Selective citations command: `dotnet run --project tools/Align -- load-loc-citations "D:\datadumps\names.madsrdf.nt.gz"`. L431
- The stretch script: reports/stretch.sh (reports/ is not in git), progress in reports/stretch/progress.txt. Steps: `load-loc`; `undo-run --run <last run>` then `reconcile`; `collect-records` and `collect-archive`; `find-cited --context persauthorfull`. L772-781. In the plan text the path in step 1 is broken across two lines ("D:\datadumps" then "ames.madsrdf.nt.gz": a \n was eaten), original L774-775.
- Archive sources (read-only): `C:\pmc\2024-03-18\2024-03-11_archive`: `archive-authorities.xml` (2,121 DScribe records: 2,103 persons, 18 families; VIAF on about 950, ULAN on 15) and `archive-descriptions.xml` (9,422). Collected: 2,100 strings, 5,091 relations, 7,212 occurrences. Command: `collect-archive --authorities <xml> [--descriptions <xml>]`. L537-541, L698-705, L734-741
- Old pipeline (pmc-2 branch: `Archive/Authorities.cs`, `Processor.cs`) published `<base>archive-authority/<RecordID>` and `<base>archive/<id>`; those addresses are in LUX. L706-707
- Store size: about 22 GB (authority records 20, PMC's own data about 2); citations about 19 million at 129 bytes, about 3 GB; laptop had 165 GB free. L495-497
- AAT English-only: 57,322 concepts, labels 545,837 to 221,740. L277-278
- Citations measured (reports/citations-pmc-20261128-135322.csv; `citations-report --namesakes`): where a rule or a person decided, the citing record is always the one chosen; the import's 460 disagreements are the import's errors. L504-520
- Align commands named: `shadow --method queued --all`, `preview` (writes nothing), `find-cited`, `cleanup-parts --apply`, `resplit-headings --apply`, `undo-run`, `collect-records`, `load-getty --languages en`, `citations-report --namesakes`. Various
- Library export: `<edition>` on 1,958 of 63,392 records and `<series>` on 4,611, collected from 2026-11-27 (`HeritageExampleCollector.NamingFields`). L374-377
- Figures the assistant set itself ("my figure"): `MakerLifeYears` 95; `NamesakePerson.YearsBefore` 15; `AssertedYearsApart` 10. L199, L252, L755
- Counting queries kept in reports/: i1.sql (namesakes), j2.sql, j3.sql, k1.sql, k2.sql, m1.sql, m4.sql (reprint, edition), p1.sql (edition rule), r1.sql, u1.sql (auction), w1.sql (duplicates: the desk's list), w2.sql (labels), x1 to x3.sql (stretch diff), arch1.py and arch1.sql (archive overlap: 621 of 2,081 archive names also in the library, on 1,576 strings).
- VIAF counts: of 23,548 project entities with a VIAF identifier only 164 have no LoC, ULAN or Wikidata identifier beside it; of the archive's 949 VIAF numbers 320 are on a project entity and 629 on none; VIAF dumps stopped August 2024. L598-605
- pmc-2's fuzzy matching: `levenshtein(label, @label)` in `UlanClient`; FuzzySharp 2.0.2 in `AuthorityService`, `ViafClient`, `DbCon`. L459-462
- chai-engine: github.com/yale-ch/chai-engine (Apache 2.0, Python), Rob Sanderson's; README read, code not. L788-790
- Test counts quoted: full loop of eight projects, 3,263 tests, green on 2026-11-24. L73

### E. NAMED BLOCKS

- No block in this chunk is headed exactly "Held for Fable". The nearest is the paragraph beginning "**Which model is working** (the owner, 2026-11-25: ...", original L76-83, ending "What is held is written here, a line each, and Fable takes it up with the owner:"; no held lines follow it.
- "**Fable's answers to the held items** (2026-11-27 on; the order agreed with the owner: ...": original L85-87, with its bulleted entries running from L89 to the chunk's end, L916.
- "THE PASS OVER OPUS'S ENTRIES" is not a heading in this chunk; it is only referred to at original L916 ("briefed by "THE PASS OVER OPUS'S ENTRIES" above"), so the entry is elsewhere.
- "## 0. Resume point (written 2026-11-24 night; the one place to read first)": original L65; all of L65-916 is section 0.
- "- WHERE THE DAY ENDED, 2026-11-27 late (the owner shutting down). RESUME HERE.": original L426-455; superseded as a resume point by "- THE STRETCH DONE, 2026-11-29 00:11", L884-916.
- "## The short version (written 2026-11-15 at the owner's request; kept current with section 0)": original L3-58.

## Part 2: lines 918 to 1850

Holds: the second Opus round reviewed, the clean slate, pmc-2026 (2026-11-29 to 12-01).

Chunk02 = original lines 918 to 1850. Original line = chunk line + 916 (chunk line 1 is the header). All line numbers below are ORIGINAL. Entries in this chunk run oldest first (2026-11-29 morning to 2026-12-01). I read the whole file.

The last entry (1814-1849, "THE IDEAS OF 2026-11-29 TO 12-01, GATHERED IN ONE PLACE") is the chunk's own consolidated open list. Most of A appears there too; I cite the fuller source entry where there is one.

### A. OPEN ITEMS

Authority loads and parser
- Not checked whether the Wikidata loader has learnt the Wikidata type updates made by hand outside it (docs 10 and 11); a reload would lose them as the LoC dates were lost. 2026-11-29, "WHAT THE RELOAD LOST, FOUND 2026-11-29 morning", 936-938.
- The dates parser does not read "active in England from 1765, died 1775" or "active 1784-1789, died 1795" at all (two flavours of the parser, item 7). 2026-11-29, "THE TWO SMALL MENDS, 2026-11-29 early afternoon", 994-995.
- No reconcile was run in `pmc` for the two mends (`namesAgents`, "active X, died Y"): some forty strings wait for the next reconcile (unsure: `pmc` was later superseded). Same entry, 996-997.

From the second Opus round (project `pmc`)
- Seven strings standing by "cited" on a catch-all "[Author of ...]" heading (Lloyd, David; Lord, John; P, R; Rogers, Alan; Spencer, Catherine; Williamson, Elizabeth; Williamson, Paul) are decided again only at the next reconcile; not touched by hand (unsure: `pmc` only). 2026-11-29, "FABLE ON THE SECOND ROUND, 2026-11-29 evening", 1005-1010.
- Sixth check (`find-cited`) holes not built: the editor's heading for the author's book (Gilbert Scott), "family" in a title (Carline), a forename that differs (Gross), and the move that makes a twin of an import entity that is the person already. Same entry, 1013-1015.
- Wrong Wikidata items on person entities: no check built; about a dozen rows "for the desk by name" (namesakes: Carlisle, Anne; Cole, Shaun; Stalker, John; Davies, William; Wolff, Janet; Green, Anthony; Duncan Macmillan; another name: "Couturier, Sonia, 1969-" holding Sonia Rykiel, "Richardson, J. S."). Counts in reports/z2.sql, z4.sql. Same entry, 1016-1023.
- Archive VIAF numbers, not built: (a) VIAF's merged clusters (the table of VIAF's links, item 7); (b) the rule in waiting "an unreachable identifier and one ULAN record whose description states the string's dates in its own words", to dry-run on a fresh project. Same entry, 1035-1038.
- Other wrong publishers of the first round not done, each wanting its records read: Merrell, Black and White, Pall Mall, Black Dog, ICA Jaipur, Unicorn, Longman & Co. 2026-11-29, "THE ROUND'S SMALL ITEMS, 2026-11-29 night", 1063-1064.
- Kinds for the cataloguers' log ("the identifier is wrong", "the dates are wrong") not built; all 13 logged are "other". Same entry, 1064-1065 (first noted 979-980).
- The 13 logs made that morning stand on 38 rows (every record the name stands in): not tidied. Same entry, 1057-1058.
- An archive card's ordinary candidates show in STORED evidence only after the next reconcile. Same entry, 1052.

Clean slate: replay and published addresses
- Replay does not carry what was done to ENTITIES (merges, identifiers removed or added on an entity's page, class or label changes); "for `pmc-2024` that matters and is to be counted when it is built". No count is recorded (unsure). 2026-11-29, "THE CLEAN SLATE, PREREQUISITE 1 BUILT, 2026-11-29", 1113-1116.
- A strictly raw build (no cleaned-subjects table, no replayed decisions, no published addresses, no 2024 string forms) as the hand-free baseline: mentioned, not built (unsure whether wanted). 2026-11-29, "ARE THE HAND DECISIONS RIGHT? The owner", 1325-1327.
- `published_as`: the address is shown on no page and read by no export; which of `pmc`'s entities are in fact in LUX (27,770 created 2026-10-18 by the 2024 import) is not marked; `pmc`'s 1,308 merged-away ids are not kept as second addresses. 2026-11-29, "THE CLEAN SLATE, PREREQUISITE 2 BUILT, 2026-11-29", 1138-1141.

Rules and counts not finished
- Name-match mend: nothing moved in either project (51 of 5,064 in `pmc-fresh`, 19 of 404 in `pmc`); the same reading for the 390 where `pmc`'s entity is undated is not done (needs the labels topic of item 7) (unsure: `pmc` and `pmc-fresh` only). 2026-11-29, "THE NAME-MATCH FAULT COUNTED AND MENDED, 2026-11-29", 1244-1249.
- `pmc-2024` against `pmc`: the 254 "different things" and the 652 "only it undecided" not read. 2026-11-29, "`pmc-2024` BUILT, REPLAYED, MATCHED AND COMPARED,", 1419.
- 2024's exclusion for a title starting "*" not taken (50 records, 45 strings, 44 in `pmc`; the 2024 code tested another title). 2026-11-30, "THE 2024 EXCLUSIONS AS A MANIFEST RULE,", 1443-1445.
- Some 2,400 strings `pmc` lacks, mostly records of class IN PROCESS, still unexplained (2,069 by `pmc-2026`'s count, line 1520). Same entry, 1447-1448; repeated 1831-1832.
- A left-out record's occurrences still feed the rules that read a string's records (a journal's run of years): "to be looked at". Same entry, 1455-1456.
- `pmc-2026`'s collect left out 6,588 photographic-archive records against 6,579 counted beforehand: nine more, not looked into. 2026-11-30, "`pmc-2026`'s COLLECT, as it ran (09:47,", 1512-1513.
- The 7,615, kind G (740 strings where `pmc`'s record is not among the candidates; authors 341, publishers 222): no reading recorded (unsure). 2026-11-30, "THE 7,615 READ BY KIND, 2026-11-30 afternoon", 1560.
- Cards of exactly two candidates with the same label from two sources (245 counted: "Latour, Bruno" in ULAN and LoC): to count over the whole queue and read before proposing a rule. Same entry, 1569-1571; repeated 1830-1831.
- Places written "England-Ipswich" (78) not built. 2026-11-30, "THE REST OF THE 7,615 READ, AND", 1600-1601; repeated 1831.
- Fuller forename, or forenames without the surname, find nothing in search (about 194 strings; "Hill, J W" and "Barrington Julian Warren"): waits on the full-text index. Only the middle-initial variant is built, at the desk and not in the rules. 1600-1601, 1639-1641, 1782-1786.
- The same search fixes (the article, titles) are owed to `pmc` only if `pmc` is still worked on. 2026-11-30, "THE SEARCH FIXES, DRY RUN AND A", 1643.
- `redecide-dated` to be folded into `redecide`; tests of `redecide`. 1615-1616, 1832.
- A string that is nothing but a bracketed qualifier ("(Firm)") as no name: to count. 1828.
- An author with no candidate to be given the desk's search by words. 1828-1829.
- The word index for the other sources (Wikidata, TGN, LCSH, AAT have none; LoC and ULAN have), made by a load. 1717-1718, 1829.

Agreed and next (owner, 2026-12-01)
- Full-text index over the authority labels (Postgres full-text search), tried on ULAN first, for candidates a person chooses among and never a silent answer. Measure first: what the server has, index time and size over 19 million records. To be made by a command of the tool, not by hand. "2026-12-01 afternoon, in hand and agreed", 1770-1775; 1803-1806; 1817-1818.
- On-demand trial after it: a card's title asked of LoC's works, the contributors read, one whose surname is the string's offered as a candidate with the reason; a dozen cards first; no key, three seconds between calls (robots.txt). Built ONCE, for the desk and as a tool for the AI helper. "2026-12-01 later (12d6686; workbench tests 3)", 1790-1796; 1808-1812; 1818-1819.
- The card's "LoC works" link: the search address is from memory of id.loc.gov, not tried. 1788-1789.
- Goal-shaped user run by a fresh agent on `pmc-2026` as "claude", with a store check beside it that the agent does not see; after the owner has played with the desk longer and after the runs in hand. The draft brief is at 1719-1729. "A USER RUN BY A FRESH AGENT, AGREED,", 1709-1732.

The build
- `redecide --method exact-name` over every field to go into `build-project` as a step after the reconcile, and to be said in doc 10. 2026-12-01, "THE 27 EXPLAINED: THE ORDER OF THE", 1755-1756; 1837.
- Order-of-the-build dry run on the other fields of `pmc-2026` (reports/order-dry/): 72 name matches come out otherwise, 53 to the desk; NOT to be applied as it stands. Many are one thing in two entities ("Exhibitions" on AAT and LoC, "Edinburgh", "Ireland", "Travel", "Great Britain") and want merging first (check "Entities that may be one thing"). 1797-1802; 1824-1825.
- A project made by `build-project` has no members: copy the builder's memberships or ask. 1660-1661; 1837-1838.
- A command to remove a project (destructive; there is no way to empty one). 1457-1458; 1838.
- The exclusions (`LeaveOut`, `RolesNotMade`, `PublisherStatements`) and the body words have no page; manifest JSON only. 1455; 1838.

The desk and workbench
- By hand page (`/p/<project>/by-hand`): no test of the page; no mark for "read again and stands"; no filter by field. 2026-11-29, "THE PAGE "DECIDED BY HAND" BUILT, 2026-11-29", 1349-1350; 1822.
- Desk test lost coverage: a waiting card whose stored evidence names an entity since merged ("now merged into", one action for two rows of one entity), and the entity's page listing what waits under its name; to be given a case of their own. 2026-12-01, "THE DESK, 2026-12-01 midday, more from the", 1702-1705; 1822-1823.
- A check for an identifier held by two entities: 5 pairs in `pmc-2026` (earlier counted 6; `pmc-fresh` 7, `pmc` 58, `pmc-2024` 85, not sorted by cause). 1671-1672; 1823-1824.
- Four workbench changes from the owner's first hour (23e2848, 17d1ce1, 576d859, 15b23a4) were not seen in the browser by the assistant (unsure whether seen since). "THE OWNER'S FIRST HOUR ON `pmc-2026` AT", 1676-1677.
- A link from a card to "this entity is the same thing, wrongly typed" without leaving it. 1826.
- The Checks page's lists made behind it, as the card's now are. 1827.
- Nothing leads from a record's title to the source's record of the work (LoC's works are not loaded): covered by the on-demand trial. 1785-1786.

House rules, families, vanilla project
- Auction houses (several entities and branches, his ruling): a HOUSE RULE in the manifest, one string decided to several entities by its records' places, made at the desk. Not built. 1833-1834.
- Families of strings found before the desk: names that recur inside a project's strings shown as families, each to be made a house rule, one thing, or left. Not built in this chunk. 1835-1836.
- Vanilla project, none built: an empty default manifest and the PMC's as a file of the project (`manifest --use-default` gives PMC's today); the manifest readable and changeable on a page with rules born at the desk; a MARC reader whose field map is the project's; the same export built with an empty manifest as the test; a second source (an openly licensed MARC set from another art library). Proposals (a) to (c) at 1503-1507 are "none agreed". 2026-11-30, "THE VANILLA PROJECT, a thing to hold", 1478-1508; 1839-1842.
- "Add a source to a standing project", the photographic archive its example (lift its `LeaveOut` line and collect again): to design. 1299-1302; 1841-1842.

LUX and item 7
- LUX corrections data may be gathered in a form of our own (per published address: what 2024 said, what `pmc-2026` says, the kind, the evidence); not started. Raw material: the 1,250 clashes and `match-published`'s differing pairs (1,164 for `pmc-2026`). 1647-1651; 1276-1278.
- Still on item 7's list from before: labels; the unmerge journal; the AI helper itself; VIAF links and merged clusters; the name-parser playground. 1846-1847.

Small debts
- Credit to Yale for the cleaned-subjects table (`pmc_subjects_csv.sql`) wherever it is described (the collector's comment, doc 10) and in whatever is published from it. 1465-1467; 1848.
- The full loop over every test project (last run 2026-11-29 night). 1848-1849.
- Pictures in doc 16 after the 2026-12-01 changes to the card and the merge page. 1849.

### B. WAITING FOR THE OWNER

- User run by a fresh agent: how many things; whether it may merge and change kinds or only propose; whether Fable or another model plays the user. The draft brief is his to change before it runs. 2026-12-01, "A USER RUN BY A FRESH AGENT, AGREED,", 1730-1732; 1820.
- Before that run: "consider whether indexing the other sources by word would help" (his request; to decide then). 1717-1718.
- To see the list of 72 order-of-the-build name matches (reports/order-dry/) before anything is applied or merged. 2026-12-01, "2026-12-01 later (12d6686; workbench tests 3)", 1802.
- Whether settling the name's waiting strings after a desk act feels right: "to watch with him". 1695; 1825.
- Membership of `pmc-2026` for the sign-in "claude": given by an owner on /p/pmc-2026/members; the assistant never signs in as "local" (unsure whether given). 2026-12-01, "`pmc-2026`'s ADDRESS CONFIRMED, the owner, 2026-12-01", 1658-1660.
- A command to remove a project needs his word. 1457-1458.
- LUX: delivery and form wait until he has approached the LUX team. 1647-1651.
- The Linked Art output after alignment: "his to open". 1847.
- (Unsure, `pmc` only) 52 authors on a person of other years and 15 more by exact-single are "the desk's to read". 2026-11-29, "THE "DIFFERENT THINGS" READ BY KIND, 2026-11-29", 1275.

### C. DECISIONS AND STANDING RULES

- 2026-11-29 (assistant's lesson): before a reload of any source, search the docs for every write made to `authority_records` outside its loader. 936-938.
- 2026-11-29: LoC undated persons are dated through Wikidata by the store (`DateLocPersonsThroughWikidataAsync`); an LoC names load runs it at its end; run Align `date-loc-through-wikidata` after a Wikidata load. 927-928.
- 2026-11-29 (owner): entities that stand for no string and no record (386 in `pmc`) are "left out for now": kept out of the export, no check. 1047-1048.
- 2026-11-29 (owner, "yes to all"): the clean-slate design. Hand decisions are replayed after the rules run in each project; the comparison is string by string; which project goes forward is decided on the disagreements, no threshold. 1067-1078.
- 2026-11-29 (owner): the LUX corrections are a one-off data set or report for this project, NOT a workbench feature; they belong with decision 15 (the export's shape). 1085-1091.
- 2026-11-29 (owner): the photographic archive (3,598 artist records, class PHOTOGRAPHIC ARCHIVE) is left out for now: "a good use case for adding an additional source later". 1299-1300.
- 2026-11-29 (owner): the hand decisions stand; they are kept and replayed into every project as they are; edge cases are not gone over again unless something new points at one. 1353-1355.
- 2026-11-29 (owner: "yes build the rule"): the dated-string rule. A string stating a person's years does not take by name an entity stating none while a source has a record of the name with those years. Persons only. 1357-1361.
- 2026-11-30 (owner): `pmc-fresh` over `pmc-2024`. The import is left out of the project that goes forward; it is kept (the earlier database, and `pmc-2024` as the record of what 2024 published) for the LUX corrections. 1436-1438.
- 2026-11-30 (owner): the project going forward is `pmc-2026`; the cleaned-subjects table is kept ("it reflects work done by Yale to help us") and is to be credited as Yale's. Address https://data.paul-mellon-centre.ac.uk/pmc-2026/ confirmed 2026-12-01. 1463-1467; 1657.
- 2026-11-30: `pmc-fresh` stays as the measured baseline, worked on by no one; `pmc-2024` likewise as the record of 2024. 1476; 1427-1428.
- 2026-11-30 (owner, the vanilla project): someone else's project starts as a dump of MARC records with no special rules. Rule for now: anything new that is the PMC's own goes in the project's manifest or files, never in the reconciler or a page's text, and a PMC-shaped thing is said to be so. Each rule keeps the case it came from in its comment. Placed among item 7's design topics, before the on-demand back end, not before `pmc-2026` is settled. 1478-1508.
- 2026-11-30 (owner: "apply it"): the namesake rule. In a field that names makers, an undated person's name does not silently take the project's entity where two or more dated candidates of the name are alive at its records, or the only one alive is not the entity's own record. 1592-1598; 1612.
- 2026-11-30: `redecide` never touches a person's decision, an override or the import's. A standing decision is not reconsidered by a run. 1613-1615; 1246-1247.
- 2026-12-01 (owner): the LUX corrections' delivery is parked; data may be gathered, no Linked Art output or format work for it; "not to be raised again as a next step". 1647-1651.
- 2026-12-01 (owner): a waiting card shows the string as the rules read it NOW; the stored card is a link (`stored=true`). 1686-1688.
- 2026-12-01 (owner): after a desk act the name's waiting strings are looked at again and those the rules put on the entity just decided are settled, each reported in the banner with a link to undo. 1689-1695.
- 2026-12-01: the body rule. A string plainly a body's by its wording does not silently take a person-typed record or an unconfirmed person-classed entity (`ProjectManifest.BodyWords`, the assistant's list). 1696-1698.
- 2026-12-01 (assistant's rule after a fault): tests and a commit are joined with "&&", never ";"; a restart follows a test pass that has been read. 1699-1701.
- 2026-12-01 (owner): full-text and work-lookup candidates are for a person to choose among, never a silent answer; the work lookup is built once, for the desk and the AI helper. 1770-1773; 1808-1812.
- 2026-12-01 (owner): the ideas list at 1814-1849 is to be kept up as more ideas come. 1814-1816.
- Marked MOOT for the project going forward: a check for the dated strings left to the desk in `pmc` (22) and `pmc-2024` (117); the 417 undated authors on the import's undated headings in `pmc`. 1460-1461; 1843-1845.
- Figures marked as the assistant's own, not the owner's: `LongDeadYears` = 25; `NameMatcher.TitlesAfterAName` (sir, dame, lady, lord); `BodyWords`. 1235-1236; 1590-1591; 1697.

### D. REFERENCE FACTS

- `pmc`'s last full run: `run-20261129-103725-aump4w` (46 minutes); outputs in reports/stretch2/; diff against bdamw3 in reports/diff-20261129b.txt. Considered 47,215: overridden 84, matched in store 6,514, accepted 11,445, queued 2,566, minted 10,555. 939-943.
- `reports/` is not in git. 1105.
- Hand decisions export: reports/hand-pmc-20261129.json (1,437 decisions, 100 record decisions, 127 overrides, 16 hyphenated names, 574 notes; claude 1,360, local 71). Commands: Align `export-decisions [--out file]`, `replay-decisions --dataset <other> --file <json> [--apply]`; code in Reconciliation/HandDecisions.cs. 1093-1110.
- Published addresses: table `published_as` (schema 20), `MatchPublishedAsync`, Align `match-published --dataset <new> --from pmc`. A project is made by `manifest --use-default --dataset <name> --base <address>`; Align stops and asks for `--base` for a new project other than `pmc`. 1121-1137.
- `build-project` (Align): make the project, [import], library collect with strings (`collect-records --create`, `HeritageExampleCollector.Primaries`), archive collect, one reconcile, both collects again, `find-cited`, `stats`. Output under reports/build-<project>-<time>/; the first failure stops it; it refuses the working project without `--yes`. About 2 to 3 hours. 1157-1160.
- Sources: the library and archive exports of 2024-03-11; keywords read through Yale's cleaned-subjects table `pmc_subjects_csv.sql`. 1153-1156; 1161.
- `pmc-fresh`: run `run-20261129-142331-emuuk5`, outputs reports/build-pmc-fresh-20261129-142124/. Dry replay: agree 667, differ 45, undecided 706 (94 per cent agreement where the rules decide). After the replay: queue 9,275, minted 14,101. 1169-1210.
- `pmc-2024`: run `run-20261129-171745-e7vb8s`, outputs reports/build-pmc-2024-20261129-171320/. Import: 27,443 entities, 35,407 strings decided. Dry replay: agree 99, differ 530, undecided 796. Queue 3,727. Against `pmc`: 254 different things. 1389-1412.
- `pmc-2026`: run `run-20261130-094908-bp7xk4`, outputs reports/build-pmc-2026-20261130-094715/. Built with `build-project --dataset pmc-2026 --base https://data.paul-mellon-centre.ac.uk/pmc-2026/`, no import. Considered 76,769; entities 69,571; strings 86,348. Dry replay: agree 666, differ 49, undecided 704 (reports/replay-pmc-2026-20261130-124031.csv). Against `pmc` (reports/c14.sql): same thing 43,657; only `pmc-2026` undecided 7,615; different things 1,638. 1515-1540.
- `pmc-2026`'s desk over time: 8,616 queued and 12,417 minted after build and replay; 9,338 after the namesake rule; 9,454 queued and 11,931 minted after the search fixes (2026-12-01). The queue's second look then read 9,506 and settled 306. `pmc` for comparison: 84,131 strings, queued 2,487, minted 10,682. 1540; 1618; 1667; 1778-1779.
- `match-published` for `pmc-2026`: 64,185 entities take an address (30,632 by identifier, 33,553 by strings); 1,164 pairs differ; 5,084 in use without; 1,877 of `pmc`'s claimed by none. 1535-1537.
- "Different things", `pmc-fresh` against `pmc`, by kind (reports/c7.sql, c8.sql): clash 1,250 (imported 962), same label and no common source 342, another class 99, other label 104; about 560 of the clashes are `pmc` on an undated heading and fresh on a dated one. 1253-1262.
- The 7,615 by kind (reports/e1.sql to e4.sql): A 598, B 457, C 1,875, D 2,826, E 66, F 1,051, G 740. Of 3,502 import answers on the card, 3,141 are an undated string on an undated heading: "some 4,700 guesses not taken", not knowledge lost. 1547-1568.
- "The search finds nothing" causes (reports/e7.sql, e8.sql; 1,041): middle initial 202, fuller forename or other 194, leading "The" 101, title of honour 100, "England-Ipswich" 78, other 325, no local record 34. 1582-1585.
- Namesake count (reports/n1.sql, n2.sql): 4,157 undated authors stand by name; LoC has one person for 3,127; two or more dated fitting people for 708. 1592-1596.
- What 2024 skipped (branch `pmc-2`, `LinkedArt/PmcTransformer/Library/Helpers.cs` `ShouldSkipRecord`, `Processor.cs`): id "Q$", title starting "*", medium "Journal", class PHOTOGRAPHIC ARCHIVE with a corporate author starting "Paul Mellon Centre", MISSING, ORDERED, UNAVAILABLE, IN QUARANTINE; no group for a "Printed for" publisher; no Person for a former owner or donor. Now `ProjectManifest.LeaveOut`, `RolesNotMade`, `PublisherStatements`, read by `collect-records --create`; a record left out is kept and only yields no strings. 1311-1317; 1449-1454.
- `pmc-2026`'s collect: 74,669 strings made; left out 6,588 photographic archive, 523 journals, 298 missing, 90 ordered, 4 unavailable, 1 in quarantine, 1 by the verification program; 2,704 values no string is made of. 1510-1512.
- The earlier (2024) database: local Postgres, database `pmc-linked-art`, password from the environment's `pmc-db-pwd` (branch `pmc-2`, `LinkedArt/PmcTransformer/DbCon.cs`). `LINKEDART_LEGACY_PG` is composed in the shell for the one command and written nowhere; used by `build-project ... --import-legacy`. The worktree at Temp/pmc-2-worktree lost its files; `git -C <worktree> checkout -- .` brings them back. 1305-1309.
- `redecide`: `Align redecide --dataset X --method <rule> [--context c] [--apply]`, dry unless `--apply`, a file per run to reports/. Methods used: exact-name, minted (asked of the sources without the string's own entity), queued (`Reconciler.ReconsiderQueuedAsync`). Safe to run again: it decides only what comes out otherwise. `redecide-dated --dataset X [--apply]` is the one-rule older form. 1364; 1612-1616; 1633-1634; 1653-1655.
- Dry runs: `shadow --with-store` includes the project's own entities (needed to try a store-stage rule); `shadow --method minted --all` WITHOUT `--with-store` for minted strings (their own entity answers otherwise). 1238-1239; 1622-1623.
- Why a run's name matches go stale: a string matched by name early in a build took the one entity there then was (two "Christ's Hospital", "Philip Mould Ltd." and "Mould, Philip"); a run's second pass looks only at queued strings. Hence the `redecide --method exact-name` step. 1746-1756.
- Server: PostgreSQL 15.2; pg_trgm, fuzzystrmatch and unaccent available, not installed. Authority records: LoC 10.5 million (labels 942 MB, label index 3.8 GB), Wikidata 5.0 million, TGN 3.0 million, LCSH 468 thousand, ULAN 405 thousand (label index 162 MB), AAT 57 thousand; the table 25 GB. 1803-1806.
- LoC lookups need no key: the owner's 2024 `LocClient.cs` (branch `pmc-2`) called id.loc.gov's suggest service with three seconds between calls. 1794-1796.
- By hand page: `/p/<project>/by-hand` (`ByHand.cshtml`; store `HandReviewersAsync`, `HandDecisionsAsync`); the owner's 39 differing are at /p/pmc/by-hand?by=local&differing=true. 1339-1351.
- ULAN types some firms as persons ("Hazlitt, Gooden and Fox", "The Fine Art Society, Ltd.", "Matthiesen Ltd.", "The Henry Moore Foundation"): the origin of the body rule. 1678-1680.
- Queue shape of `pmc-2026` at 8,616 cards, by number of candidates: one 1,104; two 2,024; three 1,389; four 830; five 1,542; six or more 1,722. 1577-1581.

### E. NAMED BLOCKS

- "THE IDEAS OF 2026-11-29 TO 12-01, GATHERED IN ONE PLACE" (the owner, 2026-12-01: "the list to work from ... To be kept up as more come"): 1814-1849. This is the only block in the chunk that sessions are told to maintain.
- No "Held for Fable" block and no entry 'THE PASS OVER OPUS'S ENTRIES' lies in this chunk. They are only pointed to:
  - 998-1000 ("THE SECOND OPUS ROUND STARTS HERE ... Its brief is the next entry"); the entry that follows in this chunk is Fable's review of the round, not the brief.
  - 1002-1003 ("THE SECOND ROUND, IN BRIEF" in "the block below").
  - 980 ("group C of the pass below").
- Draft brief for the fresh-agent user run ("MY DRAFT OF THE BRIEF, for him to change before it runs"): 1719-1729, inside the entry at 1709-1732.

## Part 3: lines 1851 to 2764

Holds: word index, works lookup, house rules, the user run, the families and their helper (2026-12-01 to 02).

Chunk03 = original lines 1851 to 2764 (original line = chunk line + 1849). Every entry in it is dated 2026-12-01 or 2026-12-02. Format per item: text | date | entry heading | original line of the entry's start.

### A. OPEN ITEMS

**Word index and desk search**
- The rules do not use the word index: an author with no candidate could be given the desk's by it (the 400 of the middle initial and fuller forename). | 2026-12-01 | "THE FULL-TEXT TRIAL, DONE AND WIRED TO THE DESK" | 1851
- The word index is a trial: not made by a load or by `init` (`Align index-words --source X` by hand). | 2026-12-01 | same | 1851
- The desk's search to ask the AAT, LCSH, TGN and Wikidata word indexes too: "a change waiting on the next restart" (unsure whether it went live). | 2026-12-01 | "THE USER RUN'S CHOICES SETTLED, the owner" | 1921
- Rule idea, to count: a string that is nothing but a bracketed qualifier ("(Firm)" as corporate author) is no name. On the list of ideas. | 2026-12-01 | "THE OWNER'S AFTERNOON AT THE DESK read against" | 1864

**LoC works lookup**
- Read what the `lookup-works` run over `pmc-2026`'s 8,057 undecided personal authors found; its completion is not recorded (taken up again 2026-12-02, reports/lookup-works-2026-b.txt). | 2026-12-01 | "THE LOOKUP THROUGH THE WORK, BUILT" | 1896 (retake noted at 2630)
- Judge on hundreds whether a card candidate the work names (forename agreeing) is accepted by a rule; it is now shown only (11 of 11 in the trial). | 2026-12-01 | same | 1896
- Make the title match less crude: "&" and "and", a leading article, "begins with" in place of "contains", the record's date beside the work's. | 2026-12-01 | same | 1896
- The lookup as a tool of the AI helper. | 2026-12-01 | same | 1896
- Other sources of works (British Library, Library Hub) where LoC has none (28 of 60). | 2026-12-01 | same | 1896
- The works section of the card was "not seen in the browser by me" (unsure). | 2026-12-01 | same | 1896

**House rules (auction houses)**
- The desk's side of a house rule: seen on its strings' cards, and made from a card ("decide this string by its records' places"). | 2026-12-01 | "THE HOUSE RULE, THE PART THAT IS NOT THE WORKBENCH" | 1974 (again 2017)
- House rules for the other five houses to be split (Sotheby's, Phillips, Foster, Agnew, Arts Council): headings read from the index, each put to the owner; their old overrides retired or re-pointed. | 2026-12-01 | "WHERE THE SESSION STOPPED, 2026-12-01 afternoon" | 2017
- Say on the card that the records decide, where a string stands by an override or by hand but its records are house-ruled. | 2026-12-01 | "THE HOUSE RULE, THE PART THAT IS NOT THE WORKBENCH" | 1974
- An entity for the house as a whole, standing for no string, branches related to it: my proposal, "if he takes that" (see B). | 2026-12-01 | "THE AUCTION HOUSES AS A PROJECT'S SPECIAL CASE" | 1942
- Look up how others (LUX, other collections) use ULAN's "Christie's (general entity)" 500301723. | 2026-12-01 | same | 1942
- Not in the Christie's rule, the same house by their look, waiting or decided otherwise: "Christie and Manson" (publisher, no brackets), "Christie, Manson and Woods", "Christie, Manson, & Woods [Christie's]". | 2026-12-01 | "CHRISTIE'S OLDER NAMES FOLLOW THE HOUSE RULE" | 2146
- The five old Christie's overrides remain in the table as fallback, deciding no record (unsure whether to remove). | 2026-12-01 | same | 2146
- `house-rules --take-back` does not restore a string's own earlier decision. | 2026-12-01 | "THE OLD HOUSE RULES FOUND" | 1994
- The house by place made on the Families page (choice 3): still the manifest's `Houses` by hand. | 2026-12-01 | "THE FAMILIES PASS, STAGE TWO'S FIRST HALF" | 2235
- Give Christie's to the user-run agent, to set its way beside the owner's. | 2026-12-01 | "THE USER RUN STARTED" | 1929 (again 2017)

**User run (fresh agent as "claude", thirty things)**
- Check the 18 decisions the report lists; the first is "Marlborough Gallery" (corporate author) standing on the New York company though one of its three records is a London catalogue. | 2026-12-01 | "THE USER RUN FINISHED" | 2037
- Count each of the twelve patterns and place it on the list of ideas; only (3), (4), (8) were checked against the store. | 2026-12-01 | "THE USER RUN'S REPORT READ WHOLE" | 2076
- Left by the run: a second "Edinburgh (Lothian)" unmerged; "Luxembourg" set aside with a question (the page could not tell city from country). | 2026-12-01 | "THE USER RUN FINISHED" | 2037
- Fault: opening /signout did not sign "local" out. | 2026-12-01 | same | 2037
- Pattern 1, not done: a bare name against a longer one ("Moggerhanger" for "Moggerhanger House"); a misspelling. Not seen in the browser. | 2026-12-01 | "PATTERN 1 OF THE USER RUN, FIRST PART BUILT" | 2157
- Pattern 2 open: the "same thing" ticks leave out real siblings and offer others; "unticked" means three things; the settling after an act. | 2026-12-01 | "THE USER RUN'S REPORT READ WHOLE" | 2076
- Pattern 3, not done: a misspelling ("Chesnut"); the jump to the card on a single hit (nothing says "nothing else is waiting"). | 2026-12-01 | "THREE OF THE USER RUN'S CLAIMS CHECKED" | 2105
- Pattern 4 remainder: "may name two people" for an auctioneer, a dealer of two LoC headings, a book's subject; "a reprint, perhaps" of a sale catalogue. | 2026-12-01 | "THE USER RUN'S REPORT READ WHOLE" | 2076
- Pattern 5: two sources' records of one thing not joined (ticked together by hand six times); a greyed row cannot be ticked. | 2026-12-01 | same | 2076
- Pattern 6: the deciding fact not on the page: TGN's place type (peak beside inhabited place), a record's place and years, LoC's page behind a bot wall, a Wikidata item pasted twice. | 2026-12-01 | same | 2076
- Pattern 7: other strings' placeholders listed as candidates above the real record; an empty placeholder left behind. | 2026-12-01 | same | 2076
- Pattern 8 remainder: "3 identifiers" when two were ticked, the third a Wikidata item never shown. | 2026-12-01 | same | 2076
- Pattern 9: long cards, the deciding line in the middle; "its own source cites a record of this string" absent once where it applied. | 2026-12-01 | same | 2076
- Pattern 10: the "none of these" form: label box appended to; "It is a" starting at "type" for a heading shaped like a person; an address typed twice. | 2026-12-01 | same | 2076
- Pattern 11: words not understood ("finding 110", "prominence", "override 1.00", ALIGNED and CONFIRMED, the rules' names). | 2026-12-01 | same | 2076
- Pattern 12: a wrong record and a right name are two acts; a misspelling is loggable only from the string's card. | 2026-12-01 | same | 2076

**Dates parser**
- Not done, counted: "born 1525-1526, died ..." (7); "active 1784-1789, died 1795" and "born ca. 1750, active 1769-1774" (7); working dates open at one end ("active from 1703", "op 1797-", 16); "17th century" alone (6); "b 1919-" read as not before 1919 (2). | 2026-12-01 | "THE DATE READING MENDED IN THE DATES PARSER" | 2123
- The whole queue and the minted re-decided after the date change: "see the next entry when the run is read"; never reported here. Only the archive's 76 were dry-run (3 decided); `redecide --method queued --context archive.name` not recorded as applied (unsure). | 2026-12-01 | same | 2123

**Removing projects**
- The workbench's remove-project button (owner of the project only, the name typed). | 2026-12-01 | "REMOVING A PROJECT, BUILT AND NOT USED" | 2172
- Another clean-slate run wanted, to draw the house rules out of the strings themselves (unsure whether the families pass on `pmc-2026` counts). | 2026-12-01 | "THE OWNER'S TWO OBSERVATIONS" | 2165

**Families: finder and page**
- Finder faults that stand: a stray-word family ("archive", "photographic", "harding", "ernest", "fisher", "messrs", "thos"); two houses joined by a shared name ("Ernest Brown & Phillips", Robinson & Foster); "X and Y" joint imprints not split ("and" is no joiner). | 2026-12-01 | "THE FAMILIES PASS, A FIRST TRIAL OVER THE STRINGS" | 2192 (also 2212, 2297)
- Abbreviations not found (BBC against "British Broadcasting Corporation"); the owner: left for now. | 2026-12-01 | "THE FAMILIES PASS, STAGE ONE BUILT" | 2212
- `build-project` to run the families pass and stop for a person before the reconcile; the reconcile to read `Families` at a build, before the first decision. | 2026-12-01 | "THE FAMILIES PASS, STAGE TWO'S FIRST HALF" | 2235 (again 2444)
- A thing's own label typed by a person. | 2026-12-01 | same | 2235 (again 2261)
- Moving many names at once on the page. | 2026-12-01 | "THE FAMILIES PAGE HELPS SORT" | 2261 (again 2270)
- Guess (`Families.SuggestThings`) known rough: "Christie, Manson & Woods International Inc." falls in with "Christie, Manson & Woods"; the name alone and its "(Great Britain)" form not guessed together; twelve letters at most. | 2026-12-01 | same | 2261
- The "letters are a first guess from the longer phrases" sentence still shows beside the helper's letters (unsure whether the redo removed it). | 2026-12-01 | "THE HELPER'S FIRST REAL ANSWER" | 2297
- The place of a helper's records-to-check finding matched to the card's own grouping of records. | 2026-12-01 | "THE RENAMED-BODY TICK; RECORDS TO CHECK" | 2374
- Scroll place not mended: the layout writes `<main data-keep-place="">` on every page; only a form or page that asks should keep its place; look at each page that posts to itself (the desk's "something else" search, the record ticks, the entity page). | 2026-12-01 | "THE SCROLL PLACE, FOUND AND HALF MENDED" | 2386
- Fault seen: the entity "National Gallery (London)" is of class PLACE. | 2026-12-01 | "SEVEN FAMILIES KEPT, AND WHAT THEY WOULD DO" | 2444

**Families: AI helper**
- Tools for the helper: the sources' word search, a source's record, the project's string search for missed variants, the works lookup. Persisting disagreement marks what needs a source. | 2026-12-01 | "ASK AI AT THE FAMILIES, A FIRST VERSION" | 2270 (again 2310, 2417)
- No refusal fallback for either model: a decline is only said on the page. | 2026-12-01 | "THE FAMILIES PAGE REDONE, THE HELPER BEHIND" | 2310
- The desk's own per-string "ask AI" (item 7): one card to one model, the other checking, proposing and keeping nothing. | 2026-12-01 | "THE OWNER ON THE HELPER" | 2328
- List prices used for the cost line (Opus 5.5 $4/$20 a million, Fable 5.2 $8/$40) to be checked against the bill. | 2026-12-01 | "WHAT A HELPER CALL COSTS, the owner" | 2396
- Cost levers not taken up: effort (high for both), Fable only as checker, a cached fixed instruction, a batch pass over many families at half price. | 2026-12-01 | same | 2396
- Family answers kept before the relations change have none (earlier ones also lack the records list and the tick): a family must be asked again. | 2026-12-02 | "RELATIONS BETWEEN THE BODIES OF A FAMILY" | 2550
- An Align command to load agents' answers into `family_advice` marked as an agent's: proposed, not built; nothing of the agent trial is in the store (unsure). | 2026-12-02 | "CHRISTIE'S KEPT WITH ITS RELATIONS; FIVE ROUNDS READ" | 2632
- Agent trial, not compared: the relations and the facts in the reasons. | 2026-12-02 | "THE AGENT TRIAL FINISHED AND COMPARED" | 2699
- "Christie, Sharp and Harper": agreed by one model giving way, not by evidence; needs a source. | 2026-12-02 | "CHRISTIE'S KEPT WITH ITS RELATIONS; FIVE ROUNDS READ" | 2632

**Families: relations**
- Still owed: a plain-named body tied to an entity by a person; correcting a kept relation's words (now kept or struck whole); marking one checked; a store row between entities (when editing on the entity's page is wanted). | 2026-12-02 | "RELATIONS: THE ENTITY'S PAGE (READ ONLY)" | 2614
- Check whether the loaded LoC name records carry earlier and later headings, so "unchecked" could become "checked" from a source. | 2026-12-02 | "RELATIONS ON THE ENTITY'S PAGE, the owner's question" | 2600 (again 2614)
- The end of a relation that is a house-ruled string should link to the house rule's default (London), not the string's fallback: "Connected bodies" shows wrong bodies for Christie's South Kensington and Christie's East. | 2026-12-02 | "CHRISTIE'S KEPT WITH ITS RELATIONS; FIVE ROUNDS READ" | 2632
- Seven bodies named only in words (Christie's Inc., Christie's Scotland Ltd, Edmiston's, CCA Galleries, Phaidon Press, Royal College of Art, Henry Moore Foundation) to be tied to entities; the rule's Paris, Amsterdam and Hong Kong houses have no relation (add by hand). | 2026-12-02 | "CHRISTIE'S ASKED AGAIN WITH RELATIONS, READ WHOLE" | 2571
- Nothing of the relations is said as Linked Art yet. Mapping agreed: `part_of` to `member_of`; `succeeded_by`/`merged_into`/`absorbed` to `caused_by` (each Formation and Dissolution needs its own identifier); `renamed_to` one Group with two Names, dates in our own data; `published_with` the role pattern. | 2026-12-02 | "LINKED ART'S ANSWER TO THE FOUR QUESTIONS" | 2731
- "X in association with Y" as a relation of the two bodies to the book's publishing, both named, the statement kept as written (unsure how far `published_with` covers it). | 2026-12-02 | "THE PURPOSE THAT SETTLES THE FAMILIES, the owner" | 2468

**Families: join, decide, part**
- PART / DIVIDE not built and nothing applied: "an identifier follows its thing"; a new entity where the thing has none (Tate Britain with its LoC and ULAN identifiers and the 64 records' strings; Sotheby Parke Bernet Group); the mixed entity relabelled ("Tate Britain" to "Tate Gallery"). | 2026-12-02 | "PART AS A DRY RUN: THE ENTITIES ARE MIXTURES" | 2741
- `families-apply` to be mended to carry identifiers when it moves strings: LoC and ULAN "Sotheby Parke Bernet & Co." stayed on "Sotheby Parke Bernet Inc." when the London strings moved to Sotheby's (Firm). | 2026-12-02 | same | 2741
- The one clean part case not applied: "Mr E D Foster" (apart, 2 records) off "Foster and Son (London, England)". | 2026-12-02 | same | 2741
- Ten things still held after the apply: six with no name decided, for the desk to begin (Philip Wilson for Sotheby's, two; Leigh and Sotheby; National Gallery Company; Tate Gallery Publications; St Ives Printing); four to part (Tate Gallery with Tate Britain on the entity "Tate Britain"; Christie's London firm with the American company on "Christie's (general entity)", a 2024 tangle to take apart identifier by identifier). | 2026-12-02 | "JOIN AND DECIDE APPLIED TO THE EIGHT KEPT" | 2720
- `families-check` and `families-part` cannot see Christie's: its strings are house-ruled record by record, so the entity a string "stands on" is only its fallback. | 2026-12-01 | "SEVEN FAMILIES KEPT, AND WHAT THEY WOULD DO" | 2444 (also 2741)

### B. WAITING FOR THE OWNER

- Whether ULAN's general Christie's record stands for any branch ("Not sure, depends how used that identifier is elsewhere"); my proposal of a whole-house entity is unanswered. | 2026-12-01 | "THE AUCTION HOUSES AS A PROJECT'S SPECIAL CASE" | 1942
- "Murray, John (author)" on "Murray's Handbook for Scotland (1894)" (string 2778466): may a person put the firm on a personal-author field by hand, and is the record "for the cataloguers"? "his call". | 2026-12-01 | "'MURRAY, JOHN (AUTHOR)' ON 'MURRAY'S HANDBOOK'" | 2181
- Which of `pmc` and `pmc-2024` are removed: his word, each by name. | 2026-12-01 | "REMOVING A PROJECT, BUILT AND NOT USED" | 2172
- Whether the reconcile should decide "X in association with Y" as two publishers (823 strings): "his to say". | 2026-12-01 | "ASK AI AT THE FAMILIES, A FIRST VERSION" | 2270
- `RenamedIsOne`: the library default TRUE is mine, "for him to change". | 2026-12-01 | "THE RENAMED-BODY TICK; RECORDS TO CHECK" | 2374
- The relations of his other kept families (all but Christie's): "his to ask for and keep". | 2026-12-02 | "RELATIONS BETWEEN THE BODIES OF A FAMILY" | 2550
- The DIVIDE rule ("an identifier follows its thing"): "to put to him, not built". | 2026-12-02 | "PART AS A DRY RUN: THE ENTITIES ARE MIXTURES" | 2741
- All 869 families asked again by agents or API once the rules settle: only on his word; he has no API budget for it. | 2026-12-02 | "CHRISTIE'S KEPT WITH ITS RELATIONS; FIVE ROUNDS READ" | 2632
- The other five houses' rules, "each put to him". | 2026-12-01 | "WHERE THE SESSION STOPPED" | 2017
- The reconcile's reading of a thing "at a build, before the first decision": put to him, not answered here. | 2026-12-01 | "SEVEN FAMILIES KEPT, AND WHAT THEY WOULD DO" | 2444
- Whether he will test the pre-set letters, which he doubts help. | 2026-12-01 | "ASK AI AT THE FAMILIES, A FIRST VERSION" | 2270

### C. DECISIONS AND STANDING RULES

- 2026-12-01: The works lookup is "shown not accepted": it decides nothing. Owner: a rate-limited run taking hours or days is acceptable if it reduces human work later. (1896)
- 2026-12-01: The lookup asks only where the work is the record's own (main title whole and in order), and the agent's surname and first forename or initial must agree with the string. (1871, 1896)
- 2026-12-01: Auction houses are a project's special case: several entities, several branches. Christie's, Sotheby's, Phillips, Foster, Agnew and the Arts Council are split; the other twenty-six old `groups.json` rules stand. (1942, 2017)
- 2026-12-01: Christie's house rule: no place means London; "King Street" is London; anywhere else, including a sale at a country house, is London. Sotheby's and Phillips go the same way. (1942, 1994)
- 2026-12-01: A house rule lives in the project's manifest, not in the reconciler. It decides record by record (`record_decisions`, method "house") and leaves a record a person decided. (1942, 1974)
- 2026-12-01: The old Christie's overrides "should now follow the new rules". (2146)
- 2026-12-01: Improvements to date reading go into the Linked Art timespan parser; count, then change. (2123)
- 2026-12-01: A project must be removable completely. `remove-project` lists first and removes only with `--remove --confirm X`; which project goes is the owner's word, by name. (2165, 2172)
- 2026-12-01: The families pass sits before the reconcile; house rules emerge from the strings, not from a prepared table. (2059, 2212)
- 2026-12-01: In a UK art library "National Gallery" alone means London's; variants with a place qualifier are kept separate, never settled onto another name by likeness. (2212)
- 2026-12-01: A family's decision is one act: each name takes a letter (same letter, one thing) or stands apart, or the family is left. Kept in the manifest (`Families`), the project's own knowledge, made through the workbench. (2235)
- 2026-12-01: Replacing a project's rules with the library's (`manifest --use-default`, the "PMC library rules" button) keeps `Families`. (2328)
- 2026-12-01: The helper proposes and saves nothing; a person presses Keep. I do not say what a family is as `claude` on `pmc-2026`; I press "Ask AI" only once to test, and keep nothing. (2235, 2297)
- 2026-12-01: Helper models: `claude-opus-5-5` asks, `claude-fable-5-2` checks (`Workbench:AdvisorModel`, `AdvisorCheckModel`); either may go first. A second opinion is worth having, a third seldom. (2310, 2417)
- 2026-12-01: The helper's key comes from `deploy/workbench/.env` (git-ignored, beside `.env.example`); I do not make the file or see the key. (2270)
- 2026-12-01: Renamed body, one thing or two, is family-specific with a project default (`RenamedIsOne`), a tick sent to the model. (2374)
- 2026-12-01: The helper's word on a string's card is read live from the kept answer, not copied into notes. (2374)
- 2026-12-01: Scroll restore is needed for some submits and not others. (2386)
- 2026-12-02: The purpose: Linked Art as an engine for discovery and inference (LUX and more), not a replacement for the system of record. What the models teach (predecessor and successor chains, branches) is to be expressible as Linked Art. (2468)
- 2026-12-02: A family holds sameness and relation. The Christie's house rule stands, each house its own entity, with relations saying how they connect. (2468, 2497)
- 2026-12-02: Questions for Linked Art's Slack are posted by the owner, not by me; where the site has no example, he asks. (2497)
- 2026-12-02: Relation kinds are a fixed list: `renamed_to`, `succeeded_by`, `merged_into`, `part_of`, `published_with`, `other`, `absorbed`, `joint_venture_of`. Ticked means kept; helper relations are marked "unchecked". (2550, 2614)
- 2026-12-02: `families-apply` rules: a thing's entity is the one holding most of its records; an entity holding only the thing's names is merged in; from a mixed entity only the thing's strings move; waiting strings follow as the person who kept the family; a house-ruled string is left to the rule; a thing with no name decided is held for the desk; two different things on one entity are held till parted. (2660)
- 2026-12-02: Part rule (proposed; "carry on with your suggestion"): an entity is what its identifiers say; named as two sides, held. (2741)
- 2026-12-02: Sub-agents are a fair stand-in for the API for surveying a few dozen families, not for all 869. (2686, 2699)
- 2026-12-01: User-run rules: a fresh Fable agent, browser only, signed in as "claude"; it may merge and change kinds; the store is checked after. The Chrome is the agent's while it runs. (1921, 1929)

### D. REFERENCE FACTS

- Word indexes: `Align index-words --source X`, tried with `search-words`; built CONCURRENTLY (a plain build held off writes to the authority table for ten minutes). ULAN 51 s / 27 MB; LoC 597 s / 418 MB; Wikidata 236 s / 144 MB; TGN 166 s / 128 MB; LCSH 93 s; AAT 77 s. All six indexed 2026-12-01. (1851, 1929)
- Works lookup: `Authorities/LocWorks.cs`, `Reconciliation/WorkLookup.cs`; tables `work_lookups`, `work_agents` (schema 21). Resume with `Align lookup-works --dataset pmc-2026 [--context persauthorfull] [--limit n]`; safe to stop and rerun. About four strings a minute, a day and a half for 8,057. Logs: reports/lookup-works-2026.txt and reports/lookup-works-2026-b.txt. (1896, 1921, 2630)
- On-demand trial: reports/ondemand.py, ondemand-trial.txt, ondemand-trial2.txt; 13 of 60 cards gained evidence. (1871)
- User run: reports/user-run-brief.md, user-run-log.md, user-run-report.md, reports/pick.sql, reports/store-check.sql. Baseline before it: identifiers on two entities 5; no-decision strings 0; two-decision strings 0; decisions onto a merged entity 0; waiting 9,161; decided by "claude" 720. (1929)
- Old house rules: C:\git\digirati-co-uk\pmc-luxuthority-strings\groups.json, 128 strings to 32 authorities; 113 stand in `pmc-2026` as overrides, 59 of them of the houses. (1994)
- Christie's identifiers: LoC no97020660 = Christie's International PLC (parent); n50076801 = Christie, Manson & Woods (London); n78030892 = CM&W International Inc. (New York); ULAN 500301723 = "Christie's (general entity)", linking both LoC headings; ULAN 500371691 = "Christie's London". (1942)
- House rule commands: `Align house-rules --dataset X [--apply|--take-back]`; code `ProjectManifest.Houses`, `Reconciliation/HouseRules.cs`. Applied on `pmc-2026`: 16,899 records stand by a house rule. (1974, 2123, 2146)
- A command uses the project's SAVED manifest; `manifest --use-default` saves the library's rules. (2146)
- Auction-house counts on `pmc-2026`: Sotheby 62 strings / 4,706 records; Foster 16 / 2,069; Phillips 29 / 1,532; Bonhams 6 / 799; Agnew 37 / 595; Colnaghi 25 / 212. (1942)
- `source_strings.occurrences` is how often a string was collected (1 for 86,303 of 86,323), not its record count. (2105)
- Date change: 107 readings changed of 23,637 dated strings; of the archive's 76 waiting names, 30 were "not comparable" and 46 "conflict" before. (2105, 2123)
- Waiting-name count: of 9,103 waiting strings, 3,036 share a name with another waiting string (1,299 names). (2157)
- Projects in the store after `pmc-fresh` was removed: `pmc`, `pmc-2024`, `pmc-2026`; 19.4 million source records. `Align remove-project --dataset X [--remove --confirm X]`. (2172, 2187)
- Families finder: reports/families.py (trial), reports/g1.sql; `Align families --dataset X [--top N] [--seed "..."]`; page /p/<project>/families. `pmc-2026`: 16,512 body strings, 13,283 folded names; 982 families, 869 after splitting lists and joiners (313 strings with a semicolon, some 950 with a joining phrase). (2192, 2212, 2270)
- Schema 22: table `family_advice`, one row a family, the latest answer chaining the ones it checked. (2337)
- Helper cost: Fable checking Sotheby's (43 names): 6,632 tokens in, 16,838 out, 159 s, about $0.73. `max_tokens` 64,000, streamed. Phillips' four rounds: $0.26, $0.17, $0.30, $0.14. Christie's five rounds: about $1.53. About 15,000 tokens a family asked and checked by API. (2406, 2417, 2632, 2699)
- Agent trial: reports/agents/ (fetch_prompts.py, <family>.ask.opus.json, <family>.check.fable.json, compare.py, compare.txt). The prompt is read at /p/<project>/families?handler=Prompt&seed=X (`FamilyAdvisor.Compose`). 1.26 million tokens for twenty agents; 17 of 216 names sorted otherwise than he kept. (2660, 2699)
- Kept families: Agnew, Christie's, Sotheby's, National Gallery, Foster, Phillips, Tate, and an eighth not named in the text (probably "knight", unsure). Christie's kept 2026-12-02 11:57: 4 things, 17 apart, 25 relations; reports/christie-advice.txt. (2444, 2632)
- Family commands and outputs: `Align families-check` (reports/families-check.txt); `Align families-apply --dataset pmc-2026 [--family K] [--apply]` (reports/families-apply-dry.txt, families-apply-done.txt); `Align families-part` (reports/families-part-dry.txt). (2444, 2660, 2741)
- State after families-apply, 2026-12-02: live entities 70,078; waiting 9,077; placeholders 11,922; identifiers on two entities 5. Applied: 5 merges, 3 strings moved, 27 strings decided (2,350 records). (2720)
- Mixed entities: "Tate Britain" holds LoC n80046785 "Tate Gallery", LoC nr00020808 "Tate Britain (Gallery)", ULAN 500266827; "Sotheby Parke Bernet Inc." holds five identifiers of three bodies. (2741)
- Linked Art sources: schemas/linked-art/1.0 (group.json, core.json, text.json), examples/cached; Rob Sanderson's Slack answer in docs/upstream-issues.md section 7; upstream issues #387, #179, #781 (name dates), #493, #572 (role pattern), #662, #250, #669. (2497, 2528, 2731)
- The owner works signed in as `claude` in the Chrome I drive: "by claude" on a family or decision does not say who made it. (2433)
- Test counts at the end of the chunk: alignment 236, workbench 5. (2614)

### E. NAMED BLOCKS

None. The chunk has no "Held for Fable" block and no "THE PASS OVER OPUS'S ENTRIES" entry. Two entries are cited by name from other entries:
- "THE USER RUN STARTED, 2026-12-01", original lines 1929-1940: holds the store-check baseline that "WHERE THE SESSION STOPPED" (2017) says to compare against.
- "HOUSE RULES EMERGE FROM THE STRINGS, the owner, 2026-12-01", original lines 2059-2074: cited by "THE OWNER'S TWO OBSERVATIONS" (2165).

The chunk also refers several times to "the list of ideas" and to "item 7" (the desk's ask-AI), both of which live outside it.

## Part 4: lines 2765 to 3681

Holds: families applied, the two-tier model, an export analysed, MARC and the Met, FAST, the reading for the output (2026-12-02 to 03).

Chunk04 holds original lines 2765 to 3681 (original line = chunk line + 2763). Entries run 2026-12-02 to 2026-12-03, oldest first within this chunk. Line numbers below are ORIGINAL line numbers.

### A. OPEN ITEMS

Families (PMC)
- `families-apply`'s move does not carry identifiers as divide does: owed. 2026-12-02, "DIVIDE AS A DRY RUN; A CLEAN SLATE NOW OR LATER", L2783.
- Abbreviations are not found by the families on their own ("ucl", "british broadcasting corporation" share no word with the name): "still owed". Later "Bring in another word" lets a person join them by hand (L2907), so the automatic part is (unsure). 2026-12-02, "THE 2024 TABLE IS REDUNDANT: THE FAMILIES REPLACE", L2823-2825.
- "Mr E D Foster" was minted as two placeholders "E D Foster" (one per field): the desk's to join. 2026-12-02, "THE 53 RETIRED; THE 2024 TABLE NO LONGER", L2836.
- Left in code after removing `import-overrides`: the type `PmcLuxOverrides` (used by `export-overrides`, tests, the legacy importer). Left on purpose (unsure whether to remove later). Same entry, L2841.
- Publishing phrases kept as things ("Published for X by Y", "Country Life for the National Trust", "with the assistance of the Arts Council") are placeholders for now: TO COME BACK TO: split into two bodies and a relation (published_with), together with the 823 "in association with" strings. 2026-12-02, "THE FOURTEEN APPLIED; A FAMILY FOR ANY WORD", L2917-2919 (first noted L2885-2890, "TWENTY-ONE FAMILIES KEPT; WHAT THEY WOULD DO").
- 8 overrides of the 2024 table remain in `pmc-2026`: "agnew's (london)", "british council (london)", "british library (london)", "rijksmuseum (amsterdam, netherlands)", the Charterhouse building (these five go when those families are kept again with their subject names); "sothebys" (no apostrophe, outside the family); place words "peterborough" and "worcester" (keywords:sub, not the families' business). 2026-12-02 evening, "TWENTY-NINE FAMILIES KEPT; THE WAITING PAGE THAT NEVER", L2976-2978.
- Families page waiting-page fix (4b887d2, 85c5b82: page sent for once, ten-minute cache, "Look now" link) "not seen in a browser by me: his next asking is the test" (unsure). Same entry, L2985.
- London Christie's entity is still labelled "Christie's (general entity)" (ULAN's label): a relabel at the entity's page. 2026-12-03, "APPLIED; CHRISTIE'S CLEAN; THE FAMILIES IN THE BUILD", L3007-3008.
- 47 strings of a family thing wait in `pmc-2026` (their things have no name decided): the desk's. Same entry, L3006.
- The reconcile's mixed-group trim (a family string accepted onto a group WITHOUT the records named as another side, 82528cf) NOT YET SEEN TO FIRE, even on the clean slate: "its output may simply not say; to check in the code before calling it dead". 2026-12-03, "THE CLEAN SLATE READ: pmc-families, BUILT FROM THE EXPORTS", L3353-3354 (built at L3009-3013).
- `pmc-families`: 29 things with no name decided (100 strings: 46 minted, 35 queued), e.g. Cambridge Scholars, "Published for ... by Yale University Press": one desk decision a thing (28 things). Same entry, L3350-3353, L3359-3360.

Two-tier model / uploads (design, nothing built in this chunk)
- To settle: where sign-in lives and how the back end trusts the front end (a signed token per request); what the UI shows when the PC is off or asleep; a job must outlive the browser tab; back-up of the PC's store. 2026-12-03, "THE TWO-TIER RUNNING MODEL, ASKED AGAIN AND WIDENED", L3051-3053.
- Terminal steps (load an authority file, create/build a project, reconcile, apply the families, remove a project) to become JOBS with roles; uploading large exports through the front end. Same entry, L3041-3044.
- Fetch of an export by address (https / presigned S3), not built: https only, public addresses only (checked after each redirect), size limit kept while reading, time limit, presigned address never logged, only hash/size/date kept, unpacking limited, fetch as a job with progress. 2026-12-03, "UPLOADS, HIS FURTHER THOUGHTS", L3066-3071.
- "Down for maintenance" while an authority file loads: TO BUILD WITH THE API SPLIT: back end holds one maintenance state (set at load start, cleared when indexes are back or after a failed load is looked at); front end shows one plain page; match/build jobs refused or wait; a load refused while a job runs; doc 17's reissue line gains it. 2026-12-03, "DOWN FOR MAINTENANCE WHILE AN AUTHORITY FILE LOADS", L3442-3447.

Export analysis (step 2)
- `MarcKnowledge` field list is "from my own knowledge of MARC 21; to be checked against the Library of Congress's format documentation when built" (not said done). 2026-12-03, '"WHAT DO WE ACTUALLY HAVE HERE": THE EXPORT ANALYSED', L3094-3095.
- Not built: the confirmed proposal saved in the manifest (where each context is read from: `FieldReading` plus the context's rule, one form for MARC's rules and the helper's answer); a person confirming it; the ONE general reader replacing the two hand-written ones; the helper's agreed answer turned into readings for a non-MARC export. 2026-12-03, "THE PROPOSAL FROM A PROFILE, MARC BY RULE" L3224-3226; "THE HELPER READS A PROFILE: ONE CALL ON" L3252-3254; "STEP 3 BEGUN: A MARC EXPORT GATHERED BY" L3301.
- Profile does not offer PMC keywords' single-hyphen subdivision mark as a divider: left for the proposal step; " : " is offered for MARC 110 because of "(Firm : 2001)": the proposal must know MARC there. 2026-12-03, "THE ORDER AGREED; THE PROFILE OF AN EXPORT", L3169-3171.
- The helper was not shown placeholders such as "s.n.": a field's values that are mostly brackets and abbreviations should be put before it. It also asks for the list of roles (role "publisher" sends a personal name to publishers, "addressee" to subjects). "THE HELPER READS A PROFILE", L3245-3249.
- PMC export not re-asked after the profile's divider count was mended (would be three more calls); PMC's publisher list rule stands as is; the corpauthor list rule does nothing (5 of 43,953 hold ";"). 2026-12-03, "TWO MODELS BY TURNS UNTIL THEY AGREE", L3277-3279.
- `advise-export` names no fallback model in case of a refusal (nor does the workbench's helper): a refusal is reported and the run stops. Same entry, L3280-3281.

MARC / Met trials (step 3)
- Subject reading must carry the vocabulary ($2 or the second indicator) so "Home" is not always lcsh (not said mended; unsure). "THE PROPOSAL FROM A PROFILE, MARC BY RULE", L3215-3217; again "STEP 3 BEGUN" L3300.
- 880 (other-script) fields not read: 1 record in the auction set, 5 in publications; too few to shape a rule: left. "WHILE FAST LOADED AGAIN: THE AUCTION SET'S OWNERS", L3490-3491.
- Met auction set (`reports/samples/met-auction`) not taken through a build. Its 653 "Collection of ..." (737 of 1,220 records, 2,660 values, 312 recurring) asks for: a reading for an UNCONTROLLED field a person confirms (the phrase round the name is a role); names given-name first; COUPLES (one string, two people); the Linked Art meaning is PROVENANCE, not "about" (a step 4 question); mostly minted persons. Nothing built. Same entry, L3483-3489; also L3378-3381.
- The 8 names where the blind reconcile DIFFERS from the cataloguer (seven undated persons: Alexander, Christine; Allen, James P.; Fox, Dan; Gordon, Robert; Jones, Julie; Miller, Lisa; Rooney, Julia; "Brown, Robert L., 1944 October 6-"; the Met's Department of Musical Instruments): unread one by one. 2026-12-03, "THE MET PUBLICATIONS BUILT WITH NO RULES OF", L3310-3313.
- FAULT OF THE LoC LOAD, not mended: LoC's record for "Schimmel, Annemarie, 1922-2003" has an Arabic-script variant as its label in our table; to look into how many records have a non-Latin label chosen. 2026-12-03, "THE RECORD'S OWN IDENTIFIER AS THE CATALOGUER'S DECISION", L3339-3341.
- "Hauser, Walter" ("1961-"), "Holmes, Mary Tavener" ("1985-"), "Aanavi, Don": exact labels held yet minted in the blind baseline: to read why (guess: a date veto against the record's year, unverified). Same entry, L3341-3343.
- The 14 subjects that differ in the blind measure, read by number only: about half the SAME thing in another vocabulary where the entity lacks the link (AAT/LCSH "Jade (rock)", "Painters (artists)"; "Alexander, the Great"; "Byzantine Empire"; "Joel ben Simeon"); about half real misses (neighbouring LCSH numbers "Symbolism", "Sufism", "Statues", "Neoclassicism (Architecture)", "Cooking (Herbs)"; "Shakers" on a place; "Hildesheim (Germany)"). Not read further. 2026-12-03, "TWO RULES ON HIS WORD, AND SUBJECTS MEASURED", L3391-3396.
- Genres not measured blind against the cataloguer (unsure; only "asserted 88" given later). "THE MET PUBLICATIONS BUILT WITH NO RULES", L3319-3320.
- LoC genre/form terms (id.loc.gov/authorities/genreForms) are a namespace the store does not key: ignored for now. "TWO RULES ON HIS WORD", L3400-3401.
- Trial projects `met-pubs` (blind baseline, kept) and `met-pubs-ids` (addresses https://data.example.org/...) are "mine, removable; to remove after". "STEP 3 BEGUN" L3294; "THE SECOND MET TRIAL" L3365-3366.
- Met reconcile of the clean run took about 40-45 minutes against 21 for the wrong run: "slower, not looked into". 2026-12-03, "THE MET PUBLICATIONS WITH EVERY IDENTIFIER USED: THE CLEAN", L3615-3616.
- Whether the 14 identifiers on the entity "Art" are all one thing: not read. Same entry, L3617-3618.
- Whether ULAN's "Coecke van Aelst ... the elder" record is the same man as LoC's: not read. 2026-12-03, "THE MET TRIAL WITH THE DATES RULE, READ", L3657-3658.
- "Jade (rock)" read as a thing in a place: a fault of the qualifier reading (the bracket is AAT's own disambiguation), not mended; one subject string reaching two things, unread. Same entry, L3674-3675.

FAST
- FAULT OF THE FAST LOADER, found, not mended: a "(DLC)gf..." link is given the NAMES address by `AuthorityUris.Loc` (only "sh" goes to subjects), so some 3,000 FAST genre headings point at addresses that do not exist. To mend with the next FAST load (33 minutes; batch it). Same entry, L3676-3679.
- FAST uniform titles (130) not loaded: no kind for a work. 2026-12-03, "FAST: THE FILE IN HAND, THE LOADER BUILT", L3427.
- A WORRY TO CHECK: a subject given ONLY by a FAST number whose FAST record names no LoC heading is decided onto an entity carrying only the FAST number, where ordinary matching might have found AAT. Same entry, L3434-3435.
- FAST attribution (ODC-By wording from OCLC's page) "to go in docs and wherever FAST data shows": not said done (unsure). 2026-12-03, "FAST TO BE LOADED", L3407-3408, L3416.
- FAST load wrote 1,947,120 against the source's 1,947,101: the 19 taken to be headings in two files, unconfirmed. 2026-12-03, "FAST LOADED, AND LOADED WRONGLY THE FIRST TIME", L3450-3451.
- FAST geographic headings are written broadest first ("New York (State)--New York--Cloisters Gardens" against "Cloisters Gardens (New York, N.Y.)") and read as at odds. Same entry L3470-3471; proposal at L3665-3672 (see B).

Flaky test / desk
- Workbench test `Two_of_the_projects_entities_ticked_together_are_shown_what_will_happen_and_confirmed` fails about half its runs: the desk page for corpauthor "Chris Beetles Ltd" shows the PUBLISHER string's placeholder. POSSIBLY A REAL DESK FAULT (a card showing another field's placeholder as the string's own): to read with the desk (step 6); until then a failure of this test alone is run again, and said. 2026-12-03, "A LINKED RECORD'S DATES, ON HIS WORD; AND", L3642-3649.

Linked Art output (step 4) reading
- Every claim of the research agent's LUX reading is to be checked at its source before it is built on. 2026-12-03, "STEP 4'S READING BEGUN: HOW LUX GETS LINKED", L3499-3500.
- NOT READ: the other Yale units' configs and mappers (YCBA, YUAG, Peabody); the crosswalk's (timathom/marc2linkedart) pages on dates, places, complex works, extent. Same entry, L3532-3533; again L3574.
- LUX's checklist of mistakes it corrects in the library's records (scalar/list, https for http on vocab.getty.edu, attributed_by for assigned_by, superseded AAT ids, marcgt URIs as types, image URLs in representation, Collection Item flag missing, empty defined_by): a test apiece when our output is built. Same entry, L3527-3531.
- Leeds survey (agent's reading of C:\git\uol-library) "TO BE CHECKED in the files before anything is built on it"; none checked by me. 2026-12-03, "THE LEEDS REPOSITORIES SURVEYED", L3535-3536, L3574.
- Leeds's Markdown tests (source JSON beside expected JSON, readable by a curator): worth copying for the output step. Same entry, L3572-3573.
- An output mapping as the "other half" of a `FieldReading` ("this context, in this record, is its author / publisher / subject / former owner"); the user supplies an address base, a ROLE table, the holding body, a default language, which notes (manifest knowledge). Design thought, not built. Same entry, L3563-3568.
- To settle whether LUX's PMC dump is the old output or a later one: fetch a few records from LUX by PMC identifier and compare with C:\pmc\full_output (to do with step 4). 2026-12-03, "LUX's OWN SETTINGS FOR PMC, READ", L3591-3594.
- What the three statement kinds `PmcMapper` drops are (aat 300435438, 300055863, 300055458): to look up, not from memory. Same entry, L3586-3587.
- First three tests of our own output: member_of for a group's parent (not part_of); a Set classified aat 300375748 and 300025976 loses the second; which statements LUX does not want. Same entry, L3598-3599.
- An activity stream for PMC as a later improvement (our collects already know "what changed since the last export"). Same entry, L3596-3597.
- Own discovery environment (QLever likely) loaded with our Linked Art: "for later". 2026-12-03, "THE ORDER, AND THE MET SETS IN HAND", L3115-3116.

Met samples licence
- No licence is stated in the Watson Library repository; the library's website page refuses automated reading (429). The terms are to be read on the page; until then the samples are for experiments only, never committed or republished. Same entry, L3124-3128.

### B. WAITING FOR THE OWNER

- The 113 rows of the 2024 table in `pmc-2024` and the 124 in `pmc`: retire them too? (Asked with the 60 of `pmc-2026`, which he answered by keeping families; these two projects were not answered here: unsure.) 2026-12-02, "THE 53 RETIRED; THE 2024 TABLE NO LONGER", L2844-2846.
- Keep again, with their subject names, the families not yet kept again (Agnew, British Council, British Library, Rijksmuseum, Charterhouse and others of the 21); he said "I'm going to stop doing families now". 2026-12-02, "SUBJECT NAMES BUILT; THE CHRISTIE'S TANGLE READ" L2935; "TWENTY-NINE FAMILIES KEPT" L2971, L2976-2978.
- Relabel the London entity "Christie's (general entity)": "a relabel at the entity's page, his". 2026-12-03, "APPLIED; CHRISTIE'S CLEAN; THE FAMILIES IN THE BUILD", L3007-3008.
- `pmc-families`: its name and address (https://data.paul-mellon-centre.ac.uk/pmc-families/) are mine, "to confirm or remove"; "whether to keep pmc-families (it is the cleanest PMC project) or remove it: the owner's". L3021-3023 and "THE CLEAN SLATE READ" L3363.
- Size limit on a file FETCHED by address as well as on an upload through the front end: TO CONFIRM. 2026-12-03, "UPLOADS, HIS FURTHER THOUGHTS", L3062-3063.
- His word is needed for each download of an open sample (Smithsonian, Harvard, Cornell, Columbia, Princeton, Yale Orbis, Open Book Publishers: none downloaded; only the Met sets approved). '"WHAT DO WE ACTUALLY HAVE HERE"', L3096-3106.
- The helper's ten questions for the cataloguers (reports/profiles/advice-2024-03-11_library.txt): "worth his reading". "THE HELPER READS A PROFILE", L3251.
- FAST loaded or not: decided (yes). Still his: whether to load LoC genre/form terms ("to load? small; id.loc.gov"). "THE MET TRIAL WITH THE DATES RULE, READ", L3679-3680.
- PROPOSED, HIS TO SAY (1): the same words in the same field of the same record under several vocabularies (15 genres given as FAST, AAT and LoC genre/form) go on ONE entity, for concepts (Type) only, not persons or bodies. Same entry, L3660-3664.
- PROPOSED, HIS TO SAY (2): a FAST record that names ONE LoC heading as its source IS that heading written another way: where the named heading fits, the FAST record's form is no objection (5 strings: "Gilliam, Sam", "Schimmel, Annemarie", three FAST places, "Brady, Mathew B."). I prefer three narrow linked-record rules to one general one. Same entry, L3665-3672.
- HIS TO SAY (3): allow type Event in the subject context, as for meetings (two events as subjects wait). Same entry, L3673-3674; first raised L3471.
- The 60/8 remaining overrides and "sothebys": no explicit question, but "sothebys" stays outside the family (unsure whether his). L2872, L2978.

### C. DECISIONS AND STANDING RULES

- 2026-12-02: THE 2024 TABLE (pmc-lux authority-strings / groups.json) IS REDUNDANT: where a family is kept its word stands and the override it covers is retired; a forward project carries no 2024 overrides; a vanilla project never has any. L2812-2816.
- 2026-12-02: the 2024 file is no longer an input: `import-overrides` removed from Align; `export-decisions` leaves out overrides whose source is "pmc-lux/..."; the tool is to create that knowledge itself, with AI help, so no project needs a "booster-start file". Overrides made by a person at the desk ("Always, in this field") remain. L2829-2843.
- 2026-12-02: keeping a family at the Families page retires every override that names one of its names (and says how many). L2849-2851.
- 2026-12-02: a hold ("things kept as different") compares only the things of ONE family (763a6d3). L2900-2901.
- 2026-12-02 (owner's answers): divide first, then join/decide, workbench stopped; a kept family speaks for the same body named as a SUBJECT, but a bracketed subject string is a name of its own for the person to place (never by stripping the bracket), and a subject string counts only where it already stands on a body (class Group). L2893-2917, L2925-2934.
- 2026-12-02: Bonhams: Fable's reading kept (a renamed body is one thing; history kept as relations); owner "inclined towards Fable" for the helper where the models differ. L2922-2923, L2936-2938, L2961.
- 2026-12-02/03: clean slate not before the reconcile reads the kept families; then done as `pmc-families`. After divide, run `house-rules --apply` again (record decisions are kept by entity). Deciding a string again touches no record decision. L2776-2782, L2946-2947, L3002-3004.
- 2026-12-03: `build-project` stops for a person (exit 3, `families-kept`) when nothing has been said of the project's families; `--from reconcile` / `--from <step>` resumes; `--families-from <project>`; `--no-families`; after the reconcile it runs `house-rules --apply`, `families-divide --apply`, `families-apply --apply` twice, `families-check`. L3016-3020.
- 2026-12-03: THE AGREED ORDER (owner: "Yes, that plan looks good! Please start."; then "This order sounds good to me" for six steps): (1) read the clean slate; (2) the profile and proposal of an export; (3) MARC built in, a Met set through to decided strings; (4) read LUX pipelines and Leeds, then a THIN Linked Art output for two collections; (5) THE API SPLIT, one block, nothing beside it; (6) the desk again. The export analysis comes before the Linked Art output. L3109-3123, L3146, L3177-3182, L3197-3198.
- 2026-12-03: NO NEW WORKBENCH PAGES in steps 2 to 4 (until the API split); what a person must see is a report file or the terminal; if a step needs a page, the split moves earlier and I say so. L3189-3191.
- 2026-12-03: the two-tier deployment stays a design note; the owner continues on the laptop "until we really want to share with others"; the APIs can still be built and run split on one machine. L3147-3149, L3177-3180.
- 2026-12-03 (owner): preferred way in for an export is a LOCATION the back end fetches from (https, presigned S3); upload through the front end for small files with a limit; AUTHORITY FILES LIVE ON THE DESK MACHINE, fetched by the back end itself, never uploaded. L3055-3065.
- 2026-12-03 (owner): the platform analyses an export to work out what it is; AI-assisted; MARC pre-knowledge baked in; rule for MARC, the helper for the rest. L3073-3078, L3252.
- 2026-12-03 (owner): `advise-export` may use more than one paid call, two models by turns (Opus 5.5 asks, Fable 5.2 checks) until two answers running agree; `--calls` default 4, never more than 6. A new KIND of paid call needs his word before the first. L3224, L3256-3264.
- 2026-12-03: downloads need his yes each time, stating file, source, size ("the standing rule"). L3413-3414.
- 2026-12-03: Met sample sets kept in reports/samples/ (git-ignored), never committed or republished until the terms are read. L3126-3128.
- 2026-12-03: the photographic archive is left out as a source of its own (as he decided); `title` is not gathered as persons. L3246-3247, L3266-3268.
- 2026-12-03: a MARC record's own identifier ($0) is the cataloguer's decision (DecisionMethod.Asserted) for person, family, body, meeting, subject, genre; dates more than ten years out, two things reached, or an identifier the store lacks wait for a person. `met-pubs` is KEPT as the blind baseline. L3326-3337, L3397-3399.
- 2026-12-03 (owner: "yes change the two matching rules"): when the record the cataloguer named is of a kind the context allows, a LINKED record of another kind is no veto; the MARC meeting context takes Group or Event. L3383-3386.
- 2026-12-03 (owner: "sounds right, as long as it doesn't undo good work elsewhere"): where the NAMED record is in the store, not at odds and its own dates agree, a LINKED record's conflicting dates do not hold the name back; not where the named record has no dates or the identifier is a bare number. L3632-3637.
- 2026-12-03 (owner): load FAST. FAST is read only as an identifier, NOT added to a project's sources to search by name; a FAST record is the same as the ONE LoC heading it names, and as nothing when it names none or two (b77993c); A LOAD MUST BE THE WHOLE FOLDER (a load retires FAST records it did not write). L3405, L3427-3430, L3460-3462.
- 2026-12-03: BUILD ALIGN BEFORE COMMITTING A CHANGE TO IT (the test projects do not build the tool). L3421-3422.
- 2026-12-03 (owner): the bench appears DOWN FOR MAINTENANCE while an authority file loads; NO BUILD OR RECONCILE BESIDE AN AUTHORITY LOAD (kept by hand for now). L3437-3441.
- 2026-12-03: a check to keep on every trial: NO ENTITY SHOULD HOLD DOZENS of identifiers. L3466.
- 2026-12-03: the owner allows a second database job beside a long one. L3295.
- 2026-12-03 (owner: "Yes, we want it aligned"): the output carries `equivalent` from the first day. L3600-3601.
- 2026-12-03 (owner): LUX IS ONE USE, NOT THE USE: the output is fully aligned standard Linked Art in its own right; a consumer's wants are a DELIVERY PROFILE on top (LUX: a tarball of JSON files named by identifier plus its three corrections; our own QLever discovery; Laertes's import); tests against linked.art first; docs do not call the tool a LUX preparation tool. L3603-3611.
- 2026-12-03: a failure of the flaky workbench test alone is run again, and said. L3649.

### D. REFERENCE FACTS

- `pmc-2026` as built: entities 69,571, decided 85,612, unresolved 736, queued 9,062, minted 11,877; 975 human decisions, 116 overrides; house rule 16,899 record decisions (London 15,884; South Kensington 564; New York 353; Scotland 55; Paris 22; Monaco 15; Amsterdam 4; Hong Kong 2). L3029, L2959-2961, L3355-3362.
- `pmc-families` (clean slate, 29 families from `pmc-2026`, no desk; exports of 2024-03-11 and Yale's cleaned keywords): entities 69,999, decided 85,604, unresolved 744, queued 9,912, minted 11,999; house rule 16,899; families-check 0 / 0 / 100; 76 things on one entity, 28 on none; join 22 entities merged, 125 waiting strings decided (8,669 records); reconcile 2 h 47 alone (3 h 40 with a job beside). Log reports/build-pmc-families.txt. L3346-3358.
- 29 family rules kept in `pmc-2026` (list at L2972-2976 and L2861-2863).
- Backup of the whole 2024 override table: reports/overrides-pmc-2026-backup-20261202.txt. L2834.
- Families reports: reports/families-divide-dry.txt, families-check-2.txt, families-apply-done-2.txt, families-divide-done-2.txt, -done-3.txt, house-rules-done-2.txt, families-apply-dry-6.txt, families-divide-dry-6.txt, families-subjects.txt (122 keyword strings name a body of a kept family, 59 exact, 63 bracketed). L2767, L2873, L2897, L2925, L2956, L2986.
- Christie's entities: London "Christie's (general entity)" g7fpp4ss (LoC n50076801); New York n78030892 on new entity "Christie, Manson & Woods International Inc."; "Christie's International PLC" xcetfe3b; Tate: "Tate Gallery" LoC n80046785, "Tate Britain (Gallery)" LoC nr00020808 / ULAN 500266827. L2939-2950, L2789-2790.
- Families commands: `Align families --seed`, `families-check [--rules]`, `families-apply [--apply]`, `families-part --apply`, `families-divide [--apply]`, `families-subjects`, `overrides-retire --dataset pmc-2026 [--apply]`, `house-rules --apply`; page features `Families.Holding` (Find any word; more than 300 names refused), `Families.Join` / `FamilyRule.Also` (bring in another word). L2904-2913.
- Full test loop on 2026-12-03: Agents 101, Alignment 238, Dates.Service 24, Dates 1,461, Examples 943, ExamplesSite 55, LinkedArtNet 486, Workbench 5 (alignment 248 by the end of the day). L2997-2998, L3460.
- Export tooling: `profile-export --file <export> [--out reports]` (`ExportProfiler`, no store needed; writes proposal-<file>.txt too); `advise-export --file <export> [--model] [--compose-only] [--calls] [--first <answer.json>]` (exit 4 on no agreement); outputs in reports/profiles/ (profiles, proposal-*.txt, advice-2024-03-11_library.txt/.json, advice-<file>-<n>-<model>). Code: Alignment/Import/ExportReading.cs (`FieldReading`, `MarcKnowledge`, `ExportProposer`), `ExportAdvice`, `MarcCollector`; Align `manifest --use-marc`, `collect-marc [--create]`, `build-project --marc <file>`. L3150-3157, L3200-3209, L3229-3232, L3258-3264, L3284-3290.
- Cost of export advice on PMC's library: first call 17 cents (10,812 tokens in, 6,423 out, 64 s), about 77 cents in all for three answers; agreed answer: six fields (persauthorfull, corpauthor, publisher, place, keywords, medium). L3233-3234, L3269-3272.
- PMC library export: 63,392 records, 23 fields; archive authorities 2,121 (46 fields); archive descriptions 9,422 (81); one non-UTF-8 byte in the library file; archive files use undeclared HTML named characters and declare ISO-8859-1. 364 of 52,473 publishers hold ";". L3159-3165, L3274.
- Met samples: reports/samples/met-auction (1,220 records, binary MARC) and reports/samples/met-pubs (3,945 records), from github.com/Thomas-J-Watson-Library/Marc-Record-Sets at a825c258 (not the latest issue; no licence stated). Scripts reports/marc_peek.py, reports/marc_653.py. L3124-3137, L3475.
- Met blind baseline `met-pubs`: 3,904 records, 12,389 strings, accepted 5,414, queued 838, minted 1,768, entities 13,966; names measure 1,753 identified: 1,566 agree (89 per cent; 99.5 per cent of the 1,574 decided onto an authority), 166 queued, 13 minted, 8 differ; subjects 1,926: 1,871 agree (97 per cent), 33 queued, 8 minted, 14 differ; a subdivided heading's $0 is the WHOLE heading's (857 of 857). L3303-3311, L3387-3391.
- `met-pubs-ids` with every identifier and the dates rule: queued 454, minted 1,723, accepted 7,067, entities 13,789, largest entity 14 identifiers ("Art"); names asserted 1,750, queued 21; subjects asserted 2,983, queued 92; genres asserted 88, queued 33; 25 strings still wait on an identifier. Logs reports/build-met-pubs.txt, reports/build-met-pubs-ids.txt. L3619-3630, L3653-3659.
- FAST: file FASTAll.marcxml.zip at D:\datadumps\fast\ (208 MB; nine MARCXML files, 4.2 GB unpacked; data of 9 October 2024; ODC-By; downloaded by the owner because OCLC's Cloudflare refused an automated download); source https://researchworks.oclc.org/researchdata/fast/; `load-fast <folder>` (`FastLoader`; source "fast"; address http://id.worldcat.org/fast/<number without leading zeros>, `AuthorityUris.Fast`); load about 31-33 minutes; 2,016,250 read, 1,947,120 written, 1,724,310 same as one LoC heading; log reports/load-fast.txt. L3418-3432, L3450-3452, L3613-3615.
- An authority load drops and rebuilds the authority table's indexes (same_as index over 21 million rows ran many minutes); queries beside it time out. L3438-3440.
- Leeds clones: C:\git\uol-library\ (linked-art-docs, -transformations, -schemas, -api; source-schemas), fetched and fast-forwarded 2026-12-03. L3494-3497.
- LUX: Yale library's MARC conversion spec is github.com/timathom/marc2linkedart ("Yale Library MARC 21 to Linked Art crosswalk", v2.6); PMC's LUX settings: project-lux/pipeline-configs subs/sources_cache/pmc.json (dump pmc/pmc-export.tgz, totalRecords 185000, no activity stream, merge_order 1); project-lux/data-pipeline lux_pipeline/sources/yale/pmc/mapper.py (PmcMapper); library clean-up checklist in lux_pipeline/sources/yale/library/mapper.py. L3503-3505, L3578-3587, L3527-3528.
- Old PMC output on disk: C:\pmc\full_output, 186,092 files (library object 54,957 + work 54,957, concept 25,178, person 22,779, group 14,126, archive 9,105, place 2,866, archive-authority 2,121, set 3). L3588-3590.
- Open MARC sample sources found (none downloaded): Smithsonian https://library.si.edu/data (313 MB, about 1.8 million records, mostly CC0); Harvard, Cornell, Columbia, Princeton (CC0); Yale Orbis (ODC-BY); Open Book Publishers; URLs at L3099-3106.
- Laertes: github.com/azaroth42/linked-art-editor (Apache-2.0; profiles, SHACL shapes, golden corpus of 244 records): our output could be its import. L3138-3144.
- Commits named: 763a6d3 (one-family hold), 6d29119 (family for any word), 9f03d59 (subject names), b4a13f5, 4b887d2 / 85c5b82 (waiting page), 82528cf (families in the build), 65b6ede (MARC collect), 1713d13 (asserted identifiers), 28cbd00 (two rules), eade1ee (subjects/genres asserted), 582b471 (FAST loader), b77993c (FAST links mended).

### E. NAMED BLOCKS OTHER SESSIONS ARE TOLD TO READ OR APPEND TO

None in this chunk (no "Held for Fable" block, no "THE PASS OVER OPUS'S ENTRIES"). The chunk only refers back to an entry outside it: "A DESIGN NOTE FROM THE OWNER, 2026-11-28" (cited at L3037 as "above"; the two-tier design).

## Part 5: lines 3682 to 4632

Holds: Getty remade, step 6 the desk, step 5 the API split, the end of the output (2026-12-05 to 11).

Source: C:\git\tomcrane\linked-art-net\reports\plan-tidy\chunk05.md, read whole (951 lines). Original line = chunk line + 3680 (chunk line 2 = original 3682). The chunk has 950 content lines for a stated range of 951, so numbers could be one out towards the end. All line numbers below are ORIGINAL (docs/00-plan.md).

Entry headings used below (date, original start line):
- [GETTY] "GETTY REMADE ITS VOCABULARIES ON 2026-12-07: WHAT BROKE AND WHAT WAS MENDED" (2026-12-11, 3682)
- [S6] "STEP 6, THE DESK, BEGUN 2026-12-11" (3707)
- [P4] "STEP 5, PIECE 4: THE WORKBENCH A FRONT END ONLY" (2026-12-11, 3864)
- [P3-CARD] "STEP 5, PIECE 3: THE DESK, SECOND HALF: THE CARD BEHIND THE API" (2026-12-11, 3887)
- [P3-ACTS] "STEP 5, PIECE 3: THE DESK, FIRST HALF: ITS ACTS BEHIND THE API" (2026-12-11, 3914)
- [P3-LISTS] "STEP 5, PIECE 3: THE OTHER LISTS BEHIND THE API" (2026-12-11, 3928)
- [P3-CHECKS] "STEP 5, PIECE 3: THE CHECKS BEHIND THE API" (2026-12-11, 3941)
- [P3-FAM] "STEP 5, PIECE 3: THE FAMILIES BEHIND THE API" (2026-12-11, 3966)
- [P3-MERGE] "STEP 5, PIECE 3: COMPARE AND MERGE BEHIND THE API" (2026-12-11, 3990)
- [P3-ENTITY] "STEP 5, PIECE 3: THE ENTITY PAGE BEHIND THE API" (2026-12-11, 4008)
- [P3-SEARCH] "STEP 5, PIECE 3: SEARCH AND ENTITIES BEHIND THE API" (2026-12-11, 4031)
- [PARKED] "PARKED BY THE OWNER UNTIL FRIDAY 2026-12-11 (said 2026-12-08). RESUME HERE." (4052)
- [P3-BEGUN] "STEP 5, PIECE 3 BEGUN: THE PROJECTS RESOURCE, AND THE FIRST THREE PAGES BEHIND THE API" (2026-12-08, 4071)
- [RULES] "THE RULES AGREED; PROGRESS AND ESTIMATES FOR EVERY JOB; THE TRIAL PROJECTS REMOVED" (2026-12-08, 4099)
- [P2B] "STEP 5, PIECE 2 (SECOND HALF) BUILT: A PROJECT BUILT AS ONE JOB" (2026-12-08, 4125)
- [P2A] "STEP 5, PIECE 2 (FIRST HALF) BUILT: WHAT RUNS BESIDE WHAT, MAINTENANCE, AND THREE MORE KINDS OF JOB" (2026-12-08, 4159)
- [DOCS] "THE DOCUMENTATION SITE BUILT LOCALLY; WHERE IT WILL BE PUBLISHED" (2026-12-08, 4192)
- [P1] "STEP 5, PIECE 1 BUILT: THE BACK END, JOBS, ONE KIND OF JOB, THE DOCUMENTATION'S FIRST PAGES" (2026-12-08, 4204)
- [AGREED] "THE API SPLIT AGREED; A LIGHT FRONT END; AN API FOR OTHERS, DOCUMENTED" (2026-12-08, 4245)
- [STOPPED] "WHERE THE SESSION STOPPED, 2026-12-05 EVENING" (4283)
- [DESIGN] "STEP 5, THE API SPLIT: THE DESIGN I PROPOSE, 2026-12-05 EVENING" (4302)
- [AFTERLOAD] "AFTER THE LOAD: BOTH MET SETS, THE WHOLE PMC OUTPUT, THE ADDRESS SHAPE, THE FULL TEST LOOP" (2026-12-05, 4355)
- [LOCEND] "THE LoC NAMES LOAD ENDED, 2026-12-05 19:48" (4401)
- [LINKS] "PMC'S LINKS DECIDED: ONLY THE 53 WEB-SITE RECORDS ARE ONLINE COPIES" (2026-12-05, 4419)
- [BOOKSELLER] "THE BOOKSELLER, THE MERGER, AND PMC'S KINDS OF LINK" (2026-12-05, 4436)
- [DEPARTURES] "THE THREE DEPARTURES MENDED: SERIES, PAGES AND SIZE, ONLINE COPIES" (2026-12-05, 4460)
- [PATTERNS] "DOES THE OUTPUT FOLLOW THE LINKED ART SITE'S PATTERNS? CHECKED" (2026-12-05, 4505)
- [BYRECORD] "THE BY-RECORD NAMES, SERIES, THE SHAPE OF ADDRESSES; AND THE LoC NAMES LOADING AGAIN" (2026-12-05, 4527)
- [RELATIONS] "RELATIONS, WHICH ENTITIES, THE WAITING NOTE, AND ROLES OF THE COPY: BUILT" (2026-12-05, 4564)

A. OPEN ITEMS

Getty
- `load-getty` (GettyVocabLoader) still reads the old-model N-Triples; Getty's downloads are now Linked Art JSON-LD and CSV ("in progress"). A new reader is needed BEFORE THE NEXT GETTY LOAD; keep the old files. [GETTY] 3700
- The mended ULAN pull (SourcePull.UlanAsync, reads the Linked Art record) is NOT TRIED through the back end against Getty; records pulled before keep what they had until pulled again. [GETTY] 3696
- tools/Corpus/Importers.cs (the dates corpus) still asks the old Getty SPARQL address (404 now); not mended. The examples site's About page was left as it is. [GETTY] 3703

Step 6, the desk (all 2026-12-11)
- NOT BUILT, the entry's own closing list: "entities no record names" as a list; names in the other (direct) order; the helper measured against decided cards, its spend capped, "do this for me"; AI on the subject headings LoC does not have whole; the 246 minted strings the works name; the /help guide's text for all of step 6; doc 16's pictures to retake (stale since the card gained the help line and the lists). [S6] 3856-3860
- Known-names lists, NOT DONE: the direct-order form of a name ("Brian Sewell" does not meet "sewell, brian" under the store's keys; to do by the name parser's reading, as he asked 2026-12-05); an order by fewest rivals within a part; the minted strings (only queued ones are listed); other classes' dates. [S6] 3768-3771, 3795
- Known-names lists: an act pressed from one of these lists was not looked at on the real store (a test presses one). [S6] 3794
- Desk AI helper, NOT DONE from the design: measuring against cards a person decided (BEFORE anyone relies on it); spend shown and capped; "do this for me"; a follow-up exchange; the teaching manner; speaking unasked before a merge; web search; the /help page does not describe it. [S6] 3815-3818
- Route 1 (`POST desk/{id}/ask-helper`, button "Ask AI about this card") has never been pressed: no real answer seen. [S6] 3803-3805
- Works lookup, STILL TO DO (from the entry "THE LOOKUP THROUGH THE WORK"): the title's match made less crude; other sources of works where LoC has none; the lookup over fields other than personal authors; what the works say is NOT yet in the AI helper's question. [S6] 3837-3839
- 246 MINTED strings where a work names one who may be the person and no such candidate: in no list yet. [S6] 3825-3826
- The 28 family things of `pmc-families` (each needs ONE desk decision, "decide the first" on the Families page): desk work, left for the user testing. [S6] 3840-3841
- Queue filters proposed and not built: "two sources, the same years" (66 counted on pmc-2026), "one candidate with the name exact" (426). Only the same-name lists were built. (unsure: not in the closing NOT BUILT list) [S6] 3711-3713, 3737-3739; origin [RELATIONS] 4577-4579
- Undo fault (a) mended; strings with no valid decision counted 0 on pmc-2026 only, not on the other projects. [S6] 3721-3722
- Person-decided cards showed no candidates (mended via `CandidatesBehindAsync`; 988 of 1,838 have them). Not known how long it had been so; doc 16's pictures of decided cards may predate it. [S6] 3855
- The once-flaky test (network; now NoWeb) should not fail again: "say so if it fails again". [S6] 3733
- NEXT: the owner's MANUAL TEST and the Opus runs; the full loop before a push. [S6] 3861-3863

Step 5 leftovers
- The two programs have NOT been run on two machines; no container or service file for the back end (deploy/api holds only .env files); the desk machine over Tailscale (m920t) is where it was to go. [P4] 3880-3882
- The pair boxes are still worked out in the Review markup (the order, pins and "why it waits" moved later). (unsure) [P3-CARD] 3897-3900
- Not looked at on the real store: the confirm step of a merge, and the share panel with records part decided. [P3-CARD] 3906-3907
- A card takes 2 to 4 seconds from the back end; not measured against the page as it was. [P3-CARD] 3904-3905
- The entity's `onChecks` calls the first check `away` where its list's address says `places`: to make one word of the two "when Review moves". Not said done. (unsure) [P3-CHECKS] 3951-3952
- CheckLists: a cancelled first asking lets the next start its own making (the first count of checks took 24 seconds). To mend: keep the one making for whoever asks next. [P3-CHECKS] 3960-3962
- `pull` on the entity page runs inside the request (some seconds); to revisit as a job if a cheap front end's time-out bites. [P3-ENTITY] 4025-4027
- The overview's button and sentence name the PMC library rules; to become a choice among the starting rules (the vanilla project). Not said done. (unsure) [P3-BEGUN] 4094-4096; [PARKED] 4067-4068
- In maintenance the workbench should not OFFER what decides or matches by hand ("mine, to confirm when the pages move"); the back end's 503 refusal is built, the not-offering is not said done. (unsure) [RULES] 4104-4106
- The helper's asking state is in the back end's memory: a restart forgets an asking in flight. (noted, not mended) [P3-FAM] 3984-3985
- Job progress: a first authority load has no total and no history. Would help next: readers reporting bytes read of the file's size; collect and the output's writers giving their totals. [RULES] 4116-4119
- An Align command run directly is not seen by the job rules (a terminal load sets no maintenance; a terminal reconcile runs beside a load job). Kept by hand; ends when the direct commands do, or Align could look at the jobs table first. [P2A] 4185-4187
- PMC's own collects (collect-records, collect-archive) are not job kinds; whether PMC is re-collected through its own rules file is a question for the vanilla principle. [P2A] 4187-4189
- A fault's stack trace goes into a job's lines, with the machine's paths in it. [P2A] 4189-4190
- Align's own `build-project` still starts itself again for each step (the job runs in one process). [P2B] 4128-4129
- Before the docs site is published: raise the package versions (`npm audit` reports 8 advisories; Astro 5.18 vs 7.4, Starlight 0.37 vs 0.43; sharp, zod, esbuild, i18next). No deploy workflow yet. [DOCS] 4197-4202
- Piece 1 OPEN: a removed project's jobs stay listed (to decide); fetching written documents through the API; the client key is all that guards the back end, so it stays on a private network. [P1] 4242-4243

Output (step 4), 2026-12-05
- 16 of 185,525 PMC documents fail the 1.0 schema: 10 Periods (`equivalent` typed Period where the schema wants Activity; not yet looked up upstream) and 6 Groups (a Formation `caused_by` a reference typed Dissolution, e.g. group/b8wpc2fr). Not changed. [AFTERLOAD] 4375-4382; [PATTERNS] 4507-4509
- The met-pubs-ids reconcile took 49 minutes after FAST was loaded and 19 after the names load ("store" stage 1,699 s, then 90): NOT ESTABLISHED WHY; to watch at the next load. [AFTERLOAD] 4360-4363
- PMC output NOT PLACED: 3,913 values of 16 kinds (HIE, no code, "not identified", locations with no name, years, accession notes, languages; 6 numbers with no series). (unsure whether to be worked) [AFTERLOAD] 4368-4369; [RELATIONS] 4623-4626
- PMC's saved profile has 5 undecided rows (relcat, HIE, no code, AAU, ORI; 69 rows in all). [BYRECORD] 4552; [AFTERLOAD] 4366
- MARC's defaults leave 490/8XX (series) undecided: which of "as written" and "as authorised" to take is a person's. PMC's note code SER stays a name. [DEPARTURES] 4481-4483
- Series, the work's number as an Identifier and the folded series address are the session's own choices (the site says nothing); no file format is written for a digital copy. [DEPARTURES] 4472-4473, 4495
- `absorbed` stays in words only; `renamed_to` across two entities, `published_with` and `other` have no structure; a relation's date is in words only. [BOOKSELLER] 4442-4445; [RELATIONS] 4588-4595
- Departures from the site's patterns not mended: (d) a former owner is a statement on the copy and `about` for a sale catalogue (the pattern is provenance activities; the entity is not linked, acquisition documents not built); (e) no Set for the collection, no owner or keeper on a copy; (g) who said a fact is one note in words, not an AttributeAssignment; (h) a period is minted as a Period with an AAT concept as its equivalent. [PATTERNS] 4516-4522; [RELATIONS] 4607-4608
- Met record 1159436890 has "Bonhams" as maker and as publisher on TWO entities (group/tcfbpah7, group/ugmuatkf): names are decided per field. TO COUNT. [PATTERNS] 4523-4524; [AFTERLOAD] 4398
- 137 PMC relations have one end only a name (mostly bodies not among the project's names): true gaps, in words only. [BYRECORD] 4546-4547
- An existing project's entities are NOT re-addressed when its address shape changes (a migration with redirects: not built, not proposed). [BYRECORD] 4558-4560
- The closure of `write-entities --entities named` follows relations without end (108 groups for one entity); "to watch"; the discovery run then wrote 68,618 of 69,879, so it did not spread far. (unsure) [RELATIONS] 4621-4622, 4628-4630

B. WAITING FOR THE OWNER

- The attribution wording Getty now asks for (licence now CC0), wherever Getty is credited: "to decide with him". [GETTY] 3706
- To press the paid "Ask AI about this card" button once. [S6] 3804-3805, 3862
- Whether reviewers (not only operators) may ask the paid helper route. [S6] 3817-3818, 3862
- Once hundreds are decided from `works-level` and `works-first`: whether a rule may accept the candidate the work names (a rule change: his word); and the 246 minted: a list of their own, or a rule. [S6] 3835-3836, 3862-3863
- "The step-5 questions still open": a stranger's 404 on a project one has no part in (it used to send one to sign in); "Replace with the PMC library rules" keeping output and addresses as well as families; GETs that fetch; pull as a job. Asked 2026-12-08, not answered. [P4] 3883-3884; [PARKED] 4065-4066; [P3-BEGUN] 4088-4091
- Whether a GET should call out and write at all (the comparison asks a live source for up to six unknown identifiers and keeps the answer; the place check's deciding screen fetches a missing Wikidata item), or the page should ask with a button. [P3-MERGE] 3996-3998; [P3-CHECKS] 3953-3954
- The two-machine trial and a service file for the back end on the desk machine: "a step for the owner to call, since it touches the server". [P4] 3880-3882
- Delete the unused LINKEDART_PG and ANTHROPIC_API_KEY lines from deploy/workbench/.env (the session does not read the file). [P4] 3876
- Whether a "last seen" for users is wanted (sign-in no longer records anything; it would be the back end's, from X-Acting-For). [P4] 3873-3874
- Copy the ANTHROPIC_API_KEY line into deploy/api/.env. (unsure: not said done in this chunk) [P3-FAM] 3974-3975
- Whether Api__Owners__0 is set in his deploy/api/.env (no default). (unsure: not said done in this chunk) [PARKED] 4059-4060
- pmc-2024 and pmc-2026 (clean-slate measurements): his to say whether they are tests and removable. [RULES] 4121-4122
- Publishing the docs site at this repo's GitHub Pages: not until he says; a second npm download to raise versions is his word. [DOCS] 4197-4202
- Pushing: nothing pushed since 45a126e; the owner pushes. [PARKED] 4054
- The `caused_by` reference type (Dissolution refused by the 1.0 schema; docs/upstream-issues.md section 7): his to raise upstream. [AFTERLOAD] 4380-4381, 4397; [STOPPED] 4288-4289
- The Periods (`equivalent` typed Period; a Period with an AAT concept as its equivalent "wants a decision"). [AFTERLOAD] 4397; [PATTERNS] 4521-4522
- `absorbed` kept in words, not `caused_by`: "told to the owner; his to overrule". [BOOKSELLER] 4442-4445; [AFTERLOAD] 4397
- Whether the relations note (the concise "where a fact came from", one aat Note per source and standing, vs AttributeAssignment) is short enough: to show him on Christie's; his verdict awaited. [RELATIONS] 4593-4594; [PATTERNS] 4519-4521; [AFTERLOAD] 4397-4398
- The job rules of JobRules.cs are the session's to propose, his to change (agreed 2026-12-08). [P2A] 4160; [RULES] 4104

C. DECISIONS AND STANDING RULES

- 2026-12-08: the API split is agreed: the front end light enough for a cheap virtual server beside linkedart.net; the workbench references only LinkedArtNet.Alignment.Client (a test keeps it so: The_workbench_carries_the_client_and_nothing_else_of_ours); everything that computes, reads files or calls a model is the back end's. [AGREED] 4245-4263; [P4] 3864-3866
- 2026-12-08: the API is for other applications too: OpenAPI made from the code; `/v1` from day one; each caller a named client with its own key, saying whom it acts for (X-Acting-For); roles checked in the back end; nothing reachable only by a private door; one shape for errors (problem details) and for lists. [AGREED] 4264-4271
- 2026-12-08: jobs live in the store; the terminal keeps its direct route beside the `job` commands ("Yes to the three questions"). [AGREED] 4246-4247
- 2026-12-08: documentation is kept in sync in the same commit as functionality developed or retired (api-docs/, Starlight); public/openapi/v1.json is written by the API tests (UPDATE_OPENAPI=1) and a test fails while it is stale. [P1] 4205-4206, 4226-4227
- 2026-12-08: an npm download needs his word first each time. Docs to be published at this repo's GitHub Pages, NOT YET; no deploy workflow until he says. [DOCS] 4193-4198; [AGREED] 4276-4277
- 2026-12-08: the job rules agreed: an authority load runs alone and nothing begins while it runs; nothing asked after a waiting load begins before it; one project's jobs one at a time unless they only read; different projects together up to `Api:JobsAtOnce` (2). A job waits, never refused. During a load the site and API are "effectively in a maintenance mode". [RULES] 4100-4106; [P2A] 4160-4164
- 2026-12-08: progress and estimated completion wanted for all jobs, general instrumentation. [RULES] 4101
- `Maintaining.RefusalAsync` (503 "In maintenance") is to be called by every hand-write endpoint; asking the helper is not refused. [P3-ENTITY] 4015-4016; [P3-FAM] 3986
- A build stops for a person as a RESULT, not a state: `done` with `{completed: false, waitingFor: "families", next: "reconcile"}`; asked again with from=reconcile. [P2B] 4131-4134
- The session starts the back end with `env -u ANTHROPIC_API_KEY` (its shell has a key of its own that would win over the .env and be billed). [P3-FAM] 3979-3983
- Who is an owner is the back end's Api:Owners alone (Workbench:Owners is gone). [P4] 3870-3871
- Tests call no one: both test hosts have a fetch that refuses (NoWeb); the helper is never asked by a test. [S6] 3730; [P3-FAM] 3988
- 2026-12-11: no rule accepts on the works' evidence (9 of 9, 11 of 11: too small); it is desk lists only. [S6] 3827-3830
- 2026-12-05/11: "two sources, the same years" is NOT a rule that accepts (he is wary of false positives); it is a filter on the queue. [RELATIONS] 4575-4579
- 2026-12-11: desk lists are values of `method` on the desk, not pages of their own ("Yes, build as a list within the desk"). [S6] 3780-3783
- The desk helper decides nothing: its answer is kept and shown and marks a candidate; an answer is tied to its question by a hash of the string and its numbered candidates. [S6] 3801-3802, 3809-3811
- No new workbench pages until the desk is behind the API. [DESIGN] 4334
- 2026-12-08: pmc-families is the reference build: keep. Kept projects: pmc, pmc-families, pmc-2024, pmc-2026. [RULES] 4121-4122
- Met builds need `--no-families`. No build or reconcile beside an authority load. [AFTERLOAD] 4356-4357; [BYRECORD] 4531
- 2026-12-05: PMC links: only the 53 web-site records are online copies ("the 53 web-site records only, rest stay statements"). [LINKS] 4426
- 2026-12-05: output rules are ROWS OF A PROFILE, changed per use without code; do not polish them in the abstract; the arguable ones (the e-books, "absorbed", the number of a work in a series) are looked at again when an output is driving something. [LINKS] 4431-4434
- 2026-12-05: a bookseller is a second `used_for` Activity classified as the role; "Follow Rob with caused_by": `succeeded_by` and `merged_into` are a Formation `caused_by` the other's Dissolution; `part_of` is `member_of`; `joint_venture_of` is Formation `influenced_by`. [BOOKSELLER] 4437-4442; [RELATIONS] 4582-4585
- 2026-12-05: read Rob Sanderson's answers (docs/upstream-issues.md section 7) before calling an output shape our own. [DEPARTURES] 4461-4466
- 2026-12-05: the shape of addresses is the project's (`ProjectManifest.Addresses`, {"*": "entity"} puts no class in an address), read at minting only. [BYRECORD] 4553-4558
- 2026-12-05: the waiting note on entities is on by default, `--no-waiting` leaves it out (his flag, for a "versioned" run). [RELATIONS] 4567-4568, 4603
- The 2026-12-05 "resume by presenting again" instruction is spent: the three questions were answered 2026-12-08. [STOPPED] 4283-4295; [AGREED] 4245

D. REFERENCE FACTS

- Getty since 2026-12-07: records at https://data.getty.edu/vocab/<vocabulary>/<id> (Linked Art JSON-LD); SPARQL at https://data.getty.edu/vocab/sparql (Linked Art only, no GVP ontology); https://vocab.getty.edu/sparql.json is 404; identifiers unchanged; licence CC0; docs https://data.getty.edu/vocabularies/docs/. [GETTY] 3683-3689
- To start: from the repo root `dotnet run --project src/LinkedArtNet.Alignment.Api` (port 5300, back end first) and `dotnet run --project src/LinkedArtNet.Workbench` (port 5200); docs `npm run dev -- --port 4321` in api-docs (http://localhost:4321/linked-art-net/). start-all.bat builds the two in turn and starts all three. [PARKED] 4061-4064; [P3-MERGE] 4003
- deploy/workbench/.env needs only Workbench__Api__Address and Workbench__Api__Key (plus GitHub's two); the back end's keys, models and folders are in deploy/api/.env (ANTHROPIC_API_KEY, Api__AdvisorModel, Api__AdvisorCheckModel, `Api:DeskAdvisorModel`, Api:Clients, Api:Owners, Api:Folders:Authorities, Api:JobsAtOnce). The terminal and the tests still need LINKEDART_PG in the environment. [P4] 3875; [P3-FAM] 3973-3975; [P3-MERGE] 4004-4005
- Schema: 23 jobs and job_lines; 24 job progress; 25 `desk_advice`. The real store was at 24 on 2026-12-08. [P1] 4208; [RULES] 4107; [S6] 3801
- Full loop at the park (2026-12-08): Agents 101, Api 35, Alignment 278, Dates.Service 24, Dates 1461, Examples 943, ExamplesSite 55, LinkedArtNet 486, Workbench 5. By 2026-12-11: Api.Tests 46, Workbench.Tests 5. [PARKED] 4055-4056; [S6] 3814
- Desk baseline, pmc-2026, 2026-12-11: 9,062 strings wait; one candidate a record 1,049 (name exact 426); one candidate an entity of the project 60; two sources with the same years 66; no live candidate 165; some 7,700 have several. [S6] 3737-3739
- Same-name pairs (a waiting placeholder and the one aligned entity): 1,232 (persons 966, groups 219, places 35, types 12); the first figure of 1,776 was wrong. Lists as seen: dates agree 8; no other candidate 54; one or two others 275; several 634; left out for disagreeing dates 125 (1,096 strings). Methods known-dates, known-alone, known-few, known-many (`KnownNames`). [S6] 3756-3760, 3782, 3789-3791
- Works lists (`WorksNames`; works-first, works-level, works-below, works-absent, works-several): 203, 1,184, 89, 182, 45 over all fields; by `Align works-report --dataset X` (reports/works-report-2026.txt), personal authors: 199, 1,171, 89, 167, 44; works name no one 2,054, only others 1,689; minted 246. [S6] 3820-3826, 3832-3833
- Person decisions on pmc-2026 store no candidates: 975 human, 116 overrides, 720 list decisions, 27 not-a-names. [S6] 3850-3853
- Desk code: Api/DeskEndpoints.cs (18 acts, `POST desk/{id}/{act}`), Api/DeskCardEndpoints.cs (`GET desk`, DeskCardBuilder), Api/DeskCardLayout.cs, `DeskCard.WhyItWaits`, `DeskAdvisor`, `DeskLists`; help routes `POST desk/{id}/ask-helper`, `GET desk/{id}/question`, `GET desk/questions`, `POST desk/answers`, page `/p/{project}/desk-help`. [S6] 3751, 3798-3808, 3843; [P3-ACTS] 3915-3916
- Other API code: Api/ProjectEndpoints.cs, EntityEndpoints.cs, EntityDetailEndpoints.cs, ComparisonEndpoints.cs, FamilyEndpoints.cs, CheckEndpoints.cs, ListEndpoints.cs; Jobs/JobRules.cs, JobEstimates.cs, ProjectJobs.cs, FamilyRuns.cs; Output/OutputRuns.cs; workbench Services/Backend.cs and BackendProjectPageModel. [3928-4244]
- Job kinds: write-output, load-authority (ulan|aat|tgn|loc-names|loc-subjects|loc-genreforms|fast|wikidata), collect, reconcile, build-project (collect, families, reconcile, house-rules, families-divide, families-join, families-join-again, families-check, collect-again, find-cited, counts). Align: `job kinds | ask --kind K --dataset X --arg n=v [--follow] | show | follow | stop | list` (LINKEDART_API, LINKEDART_API_KEY, --as or LINKEDART_API_AS). [P2A] 4168-4170; [P2B] 4126-4127; [P1] 4222-4223
- LoC names load: `Align load-loc D:\datadumps\names.madsrdf.nt.gz` (file of 2026-10-18); 10,493,874 records; 4 h 37 min: read 9 min, index 69, write 130, retire 58, dating through Wikidata 11. The file is read only in the first nine minutes: the D drive can go once "indexing" is printed. Log reports/load-loc-names-20261205.err. [LOCEND] 4401-4408; [BYRECORD] 4529-4530
- PMC whole output, 2026-12-05 evening: reports/out-pmc-library2; 63,392 read, 55,847 works, 58,077 shelf copies, 53 online copies, 1,657 series, 69,879 entities; KEPT reports/versions/pmc-families-20261205-202920 (185,525 documents); the earlier one reports/versions/pmc-families-20261205-150112 (183,868). Records take 10 minutes, entities 3. [AFTERLOAD] 4365-4370; [RELATIONS] 4627
- PMC relations (pmc-families): 429 kept; said in 315 documents; one end only a name 137, both ends one entity 20, neither 7; 9,903 entities say they wait. [AFTERLOAD] 4369-4370; [RELATIONS] 4614, 4626
- Met baselines (the projects were removed 2026-12-08; outputs stay): met-auction 2,331 entities, 2,487 strings all decided; met-pubs-ids 13,765 entities, 16,130 strings, 4 undecided. On disk: reports/out-met-*, reports/versions, reports/output/met-auction-trial.json, reports/samples, reports/samples/met-auction/met-auction-rules-flat.json. [AFTERLOAD] 4357-4359, 4388-4389; [RULES] 4120-4123
- Schema checking: schemas/linked-art/1.0; a scratch checker in reports/schemacheck using LinkedArtNet.Examples' SchemaValidation; validate EVERY document (a one-in-25 sample missed failures). [PATTERNS] 4505-4507; [DEPARTURES] 4499
- PMC `afilecsvx`: 2,647 records, 2,757 links, 33 labels; a profile row matches "[AVAILABLE ON" as `access`. [BOOKSELLER] 4446; [LINKS] 4426-4428
- The owner's other Starlight sites, used as the model: github.com/dlcs/public-docs (on disk C:/git/dlcs/public-docs; Astro 5, Starlight 0.37), github.com/digirati-co-uk/digital-preservation-docs. [AGREED] 4251-4255
- `write-entities --entities named|all`, `--use discovery`, `--no-waiting`; `write-records` leaves `_records-<system>.named`; use a fresh folder for `named`. [RELATIONS] 4596-4603
- A by-record name stands on the entity most of its records were given (`FamilyRelations.EntityOfStringAsync`); "Christie, Manson & Woods": 11,536 records to group/gkx66jw9. [BYRECORD] 4542-4545
- `InitialiseAsync` takes an advisory lock (the back end and an Align command started together had both upgraded the schema and deadlocked). [P1] 4235-4237

E. BLOCKS OTHER SESSIONS ARE TOLD TO READ BY NAME

No "Held for Fable" block and no 'THE PASS OVER OPUS'S ENTRIES' entry in this chunk. Entries here that the memory file or other entries point to by name:
- "STEP 6, THE DESK, BEGUN 2026-12-11" (parts (a) to (g)): 3707-3863
- "STEP 5, PIECE 4: THE WORKBENCH A FRONT END ONLY, 2026-12-11" (memory's "resume at"): 3864-3886
- "PARKED BY THE OWNER UNTIL FRIDAY 2026-12-11 (said 2026-12-08). RESUME HERE.": 4052-4069
- "STEP 5, PIECE 3: THE DESK, FIRST HALF: ITS ACTS BEHIND THE API" (the "first-half entry" with the undo finding, since mended): 3914-3927
- "WHERE THE SESSION STOPPED, 2026-12-05 EVENING": 4283-4300
- "STEP 5, THE API SPLIT: THE DESIGN I PROPOSE, 2026-12-05 EVENING": 4302-4353
- Named here but NOT in this chunk: 'WHEN THE API SPLIT COMES'; "LINKED ART'S ANSWER TO THE FOUR QUESTIONS"; "THE LOOKUP THROUGH THE WORK"; the helper design of 2026-11-14 in section 7; docs/upstream-issues.md section 7; docs/17-end-to-end.md; doc 16's "Pictures last checked".

## Part 6: lines 4633 to 5556

Holds: the Linked Art output, the non-MARC route, the Met auction set, session stops (2026-12-01 to 05).

Chunk06 holds original lines 4633 to 5556 (original line = chunk line + 4631). 27 entries, dated 2026-12-05 back to 2026-12-01, newest first. Items that a newer entry in this chunk says were done are left out.

Entry headings (date, original line), used as short tags below:
- E1 "A RUN TO KEEP, BUILT; THE OWNER ON OWNERS AND ON A PERSON WITH NO IDENTIFIER" (2026-12-05, 4633)
- E2 "THE SECOND COLLECTION (MARC), AND PMC'S CLASS AND COPY LOCATIONS" (2026-12-05, 4666)
- E3 "WHICH ENTITIES AN OUTPUT WRITES IS A SETTING; AND HOW THE UNLINKED ONE IS FOUND" (2026-12-05, 4710)
- E4 "THE FOUR FIELDS DONE; THE MET SETS READ; AN ENTITY NO WRITTEN RECORD NAMES: HIS QUESTION" (2026-12-05, 4729)
- E5 "THE THIN BROWSER BUILT; THE PROFILE TO LIVE IN THE STORE; WHAT THE ORIGINAL DID WITH FOUR FIELDS" (2026-12-05, 4767)
- E6 "THE OUTPUT PROFILE AND THE RECORD DOCUMENTS BUILT, FILE FIRST, FOR PMC'S LIBRARY" (2026-12-05, 4807)
- E7 "THE OUTPUT PROFILE AGREED, FILE FIRST; A RUN TO LOOK AND A RUN TO KEEP; FILES AND A THIN BROWSER" (2026-12-05, 4857)
- E8 "THE OWNER'S FIVE ANSWERS ON THE OUTPUT, AND "LOSE NOTHING" MADE SUBTLER" (2026-12-05, 4887)
- E9 "THE FIRST KIND OF DOCUMENT WRITTEN: A PROJECT'S ENTITIES" (2026-12-05, 4942)
- E10 "SUBDIVIDED SUBJECT HEADINGS IN THE OUTPUT: A REQUIREMENT, THE OWNER" (2026-12-05, 4964)
- E11 "THE OUTPUT'S RULE, THE OWNER, 2026-12-05 (on the entry below" (2026-12-05, 5005)
- E12 "STEP 4 BEGUN: THE ORIGINAL CONVERTER READ, AND THE CROSSWALK AND linked.art CHECKED AT SOURCE" (2026-12-05, 5054)
- E13 "WHY A RECONCILE IS SLOW: FOUND" (2026-12-05, 5142)
- E14 "BORROWED DATES BUILT" (2026-12-05, 5160)
- E15 "WHERE THE SESSION STOPPED, 2026-12-04 EVENING" (5180)
- E16 "SUPPLIED VALUES, AND THE BLIND BASELINE'S THIRTEEN MISSES TRACED TO SIX SMALL FAULTS" (2026-12-04, 5211)
- E17 "THE NON-MARC ROUTE BUILT AND MEASURED ON PMC'S OWN EXPORT" (2026-12-04, 5254)
- E18 "TWO RULES ON HIS WORD, THE AUCTION SET BUILT AGAIN; THE ESTATE-DATE IDEA COUNTED AND NOT WORTH BUILDING" (2026-12-04, 5293)
- E19 "THE AUCTION SET BUILT AND READ: THE FIRST MEASURE" (2026-12-04, 5325)
- E20 "THE MET PUBLICATIONS CLOSED: ONE STRING WAITS ON AN IDENTIFIER (25 BEFORE); THE OWNERS READING BUILT" (2026-12-04, 5361)
- E21 "THE OWNERS FIELD (653): THREE THINGS DECIDED BY THE OWNER, 2026-12-04; AND THE FLAKY DESK TEST NARROWED" (5395)
- E22 "THE GENRE/FORM TERMS LOADED; FAST LOADING AGAIN; THE AUCTION SET COUNTED FROM ITS FILE" (2026-12-04, 5422)
- E23 "THE GENRE/FORM TERMS IN HAND, THE LOADER READY, NOT LOADED" (2026-12-03, 5445)
- E24 "AT SHUTTING DOWN, 2026-12-03" (5457)
- E25 "WHERE THE SESSION STOPPED, 2026-12-03 EVENING" (5469)
- E26 "WHERE THE SESSION STOPPED, 2026-12-02 EVENING" (5497)
- E27 "WHERE THE SESSION STOPPED, 2026-12-01 EVENING" (5523)

### A. OPEN ITEMS

Linked Art output (step 4):
- Count how many queued names have exactly two candidates from two sources whose DATES AGREE (one from the heading, one from a description) and no third; these could be a vote. ULAN's dates in its description ("Hungarian artist, 1886-1962") are not read as a lifespan. Example: "Michael Curtiz", ULAN 500471734 and LoC n82005652. (E1, 4642)
- PMC library output, NOT PLACED 6,999 values of 27 kinds: seriesno 2,361; HIE 1,243; no code 776; "not identified" 1,256; roles not written 720; copy locations with no name 294 (QUA, DUP, FHS, UO); years 266; accession notes not shared out 52; language codes 13. (E1, 4647)
- `compare-output` NOT TRIED on two different real versions (only one exists; the next rebuild gives the second). PMC not kept with `keep-output` (its folder predates the run records; needs the next whole run). (E1, 4660)
- NOT DONE: what changed INSIDE a changed document; a change log in a harvester's form (activity stream), where entrydate and moddate are to be used. (E1, 4662; also E5, 4800)
- Met auction output profile (reports/output/met-auction-trial.json) is not saved in the store; 77 of its 143 rows left undecided (003-008, 035, 040, 33X, 347, 776, 9XX). (E2, 4686; 4708)
- The sale as an Activity with its sellers and date is not built (PMC's DAT 14,500, AUC 1,404, SEL 10,421, Lugt 7,799 are written as notes; the Met auction set names the same sales' owners). "A thing for the two collections to meet on." (E2, 4688; E11, 5046)
- NOT DONE: the original's library Set and Groups (each copy a member of the library's collection; the Centre as a Group); series + seriesno as one; MARC indicators in a row (264's second indicator; all 264 $c taken as the year); 880 (other scripts); MARC $e roles of makers. (E2, 4705)
- Not built: a SETTING OF THE USE for which entities are written: all the project's, or only those the written records name. Default "full" all, "discovery" only the named; the run says how many it left and why. (E3, 4715)
- PMC's saved profile still has undecided rows: seriesno, relcat, HIE, no code, AAU, ORI (class was decided later). (E4, 4736)
- tools/Browse: not looked at in a browser by the session; no tests; nothing drawn specially (a timespan as four properties, a place has no map); LODox Data Viewer (ceur-ws.org Vol-4313 dds-paper5) not opened or tried as the thing that draws a record. (E5, 4781; E7, 4880)
- A workbench built before the profile change drops the `Output` part when saving a project's rules; THE DEPLOYED workbench has its own store and no profile. (E5, 4789)
- `write-records` asks one query a record (whole library about 10 to 23 minutes): to batch when it matters. (E6, 4836)
- Records left out whole: 7,545 by the new writer against 7,505 by the original (reports/pmc_lost.py); 40 APART, NOT YET EXPLAINED. (E6, 4841)
- Three names whose entity is of the wrong class for the row (Comune di Milano a Place as a maker; St Helier, Jersey a Group as a place): alignment faults, for the desk. (E6, 4846)
- NOT DONE: roles of the kinds Production, Provenance, Publication (counted, not written: publisher-as-role 283, printer 131, bookseller 83, binder 8, addressee 5); no check against linked.art's JSON schemas. (E6, 4851; E9, 4960)
- Addresses configurable per project (addresses that do not name a class): not in the manifest; every use of `IdentifierScheme.ClassOf(uri)` to be found and fed from the store first. (E8, 4889)
- An export is one of a series: a later one must say what changed (an entity MERGED into another must be said; the change log of doc 17 section 8). (E8, 4897)
- Where a fact came from (the helper's suggestion a person kept): one short statement on the relation or fact; show the owner the shape on one entity before writing it for all. (E8, 4902)
- AI on subject headings: (a) preliminary reading of headings in the session, no paid calls; (b) the desk's two routes for model help (API on demand; or a prepared prompt file out and an uploaded answers file in, in the family_advice form), for step 6. (E8, 4905)
- THE DASHBOARD: the output profile table as a workbench page (field, count, samples, what it becomes, in or out for each use, counts of the last export). No new page before the split; until then a file in the manifest and a report. (E8, 4937)
- `write-entities` documents do not yet hold: roles; the kept relations of families; the decision behind each equivalent; desk help. (E9, 4952)
- Family relations (`FamilyRule.Relations`) to be written by the model agreed 2026-12-02: branch `member_of` its body; successor, merger, absorption as `caused_by` between a Formation and a Dissolution (each needing its own address); renamed: one Group with both names. (E11, 5018)
- What a desk help call learned of an entity is to go in the entity document; the writer is to take more kinds of fact. Not built (step 6). (E11, 5024)
- Subdivided headings, to design with the owner: (1) keep the KIND of each part (topical, geographic, chronological, form; forms such as "Biography", "Exhibitions", "Catalogs" belong to the work as genre); (2) an indirect place ("Scotland--Shetland") as one place `part_of` another; (3) whether the work is also `about` the parts; (4) AI + LoC for the 2,922 keywords still minted or queued (921 heads, 438 subs): paid, so his word and a count first. Order: (1) and (2) after the thin first form, (4) with step 6. (E10, 4987)
- How the original met a role outside its table: NOT READ (`ParsedAgent`). (E11, 5045)
- A former owner is to be BOTH a statement and the aligned person in a Provenance activity; the Provenance activity is not built. (E11, 5051; E6, 4851)
- The ARCHIVE's records are not written: only the library's are (the original's archive mapping is described at 5082). (unsure) (E4, 4741; E12, 5082)
- NOT READ at source: Yale crosswalk pages on roles, provenance statement, complex headings, events, dates; linked.art's ownership page and a text's subjects. Leeds repositories read by agents, NOT YET CHECKED by the session. (E12, 5116 and 5125; E15, 5206)
- For step 4: the couple and its members (a Group, each spouse `member_of`); "Estate of X" has no linked.art pattern; the roles kept beside names (estate of, collection, supplied by the cataloguer) are to be modelled. (E15, 5204; E21, 5406)
- Compare a few of LUX's PMC records with C:/pmc/full_output. (unsure: not said done) (E25, 5490)

Matching, loaders, performance:
- "Takeuchi, Jun'ichi, 1941-" is now found but QUEUED: one source at 0.90, the name scored 0.85 for the apostrophe. "A small thing left." (E4, 4756)
- LoC name loader, two faults to mend BEFORE the next load of names (needs the D drive; hours): (i) it takes `min()` of a record's authoritative labels and loses the Latin heading (n50004732 "Schimmel, Annemarie"; "Guo li gu gong bo wu yuan"): count first how many name records have more than one authoritative label, prefer the Latin-script one, keep the rest as forms; (ii) "Green, Lara 1991-" (no comma before the date): the undated form is not made. (E16, 5231; E14, 5176; E4, 4759)
- The blind baseline's 3 meetings and 1 body misses: not read further. "Subjects on a neighbouring heading" (E25, 5488) is not taken up again. (unsure) (E16, 5251)
- One-query lookup (`FindEntitiesByLabelsAsync`): safe, but how much it saves is NOT SHOWN; the publications build (1,286s in the store stage) is the measure when next run. (E4, 4764)
- NOT DONE: every query takes and returns a pooled connection ("DISCARD ALL"), so no statement stays prepared; `StoreCandidateAsync` lookups are asked one by one. To measure. (E13, 5156)
- Borrowed dates: in pmc-families (not re-decided) 13 MINTED strings would come to a person under the new rule. (E14, 5167)
- Family surname-heading rule: pmc-families has 4 strings in archive.family on such a heading that a new reconcile would no longer put there; not re-decided. (E18, 5299)
- "Jade (rock)": AAT's own bracket read as a place; the qualifier reading's fault, not mended. (E20, 5369; E15, 5200)
- met-pubs-ids: 81 waiting subjects unread; 15 persons and 13 genres wait with no identifier (desk work). (E20, 5374)
- Estate date as evidence: counted, NOT WORTH A RULE (2 of 63). Not counted: whether Wikidata death dates on linked LoC records would change that. (E18, 5316)
- Non-MARC route, candidate rules: (b) leave-out rules from the helper's "record kinds"; (c) "a role of X sends the name to context Y". (E17, 5286; E15, 5199)
- Non-MARC route: PMC export keywords have one hyphen; the divider would divide inside names. NOT solved. (E17, 5280)
- Non-MARC route NOT DONE: `build-project --export` never run end to end; CSV and JSON; the workbench page (after the split); title and year are GUESSED from field names. (E17, 5290; E15, 5202)
- Stale comment on `AuthorityUris.Loc` ("everything else is a name": genre/form terms are not). (E15, 5202)
- No workbench page for a project's own readings (`manifest --use-marc --rules`); doc 17 says GAP. Must be makeable through the workbench. (E20, 5383; E21, 5398)
- Auction owners: 98 values that say estate, collection or property are not taken by the phrases; 135 names within a phrase are a bare surname or a couple. (E20, 5390)

Desk (step 6):
- The same-name list must match across the ways a name is written (inverted, direct, the archive's "Sewell; Brian (1931-2015)"). Whether direct-order "Brian Sewell" with no comma normalises to the same key is NOT CHECKED: test on the desk's list, with the name parser's reading as the key. (E2, 4669)
- Two lists for the desk: (1) the same name on two of the project's entities, one with an identifier and one without (persons: 1,552 names), dates agreeing or absent first; (2) entities no record of the chosen systems names. Check first what the desk's existing checks already show. The output run's report (entities left out, by reason) is to point at both. NOT COUNTED: how many of the 1,552 the archive's dates would confirm. (E3, 4723 and 4727)
- Flaky test `Two_of_the_projects_entities_ticked_together...`, NOT MENDED here: `Review.cshtml.cs` calls `Desk.LookAgainAsync` (live), which meets two placeholders of the name, and the card may call another field's placeholder its own (Review.cshtml line 846). Where the two become one was not found. (E21, 5415)
- Step 6 list: the flaky test's possible fault; the 219 works findings; 28 family things. Step 5: the API split with "down for maintenance". (E25, 5490)

Families and PMC, from the older stop entries (all unsure: not said done later in this chunk):
- `families-divide --apply` then `families-apply --apply` on `pmc-2026`, on the owner's word "apply". Dry runs again first, compared with reports/families-divide-dry-6.txt and families-apply-dry-6.txt; then `families-check`. (E26, 5502)
- Then: (1) six Christie's house strings (on "Christie's International PLC" and entity "Christie's" jrwed2rq) onto the London entity, first checking that deciding a string again does not close its house-rule record decisions; the London entity's label. (2) Second half of the reconcile's reading: names of one thing decided as one entity as the rules run; the vote not forming groups of two bodies' records; `build-project` running the families pass before the reconcile and stopping for a person. (3) A clean-slate run to measure what the families bought. (E26, 5508)
- LoC works lookup cut off at 3,175 strings asked (reports/lookup-works-2026-b.txt, unread); resume with `lookup-works --dataset pmc-2026`; findings unread. (E26, 5515; E27, 5528)
- Five families to keep again for their bracketed subject names (Agnew, British Council, British Library, Rijksmuseum, Charterhouse); the waiting page's mend untried by the owner. (E26, 5517)
- OWED: publishing phrases kept as things, to split into two bodies and a relation (with the 823 "in association with" strings); the proper scroll-position fix (kept only where a page or form asks); a workbench button for removing a project. (E26, 5520; E27, 5545)
- OWED, none begun: the helper given the read-only lookups as tools; the per-string helper at the desk; rules for Sotheby's, Phillips, Foster, Agnew, Arts Council as houses (better said through the families); the eighteen unsure decisions of the user run and its other patterns (2, 5 to 7, 9 to 12); doc 16's pictures and doc 10's credit. (E27, 5545)
- Still open from 2026-12-01: three more Christie strings not in the house rule; 40 strings the date reading and build order would now decide (NOT applied; "Christie and Ansell" to be left out); the entity "National Gallery (London)" being of class Place. (E27, 5541)

### B. WAITING FOR THE OWNER

- A matching rule for every project: two candidates from two sources whose dates agree, and no third, as a vote. "To count, then his to say." (E1, 4642)
- Whether an entity waiting at the desk should SAY so in its output document ("waiting for a decision; candidates found: 2"): NOT DECIDED, put to him. (E1, 4644)
- Which entities an output writes: he said "I _think_ so. Maybe it's a project setting too"; the setting and its defaults are proposed, not confirmed. (E3, 4711)
- Subdivided headings: the design is "to design with him"; the paid AI + LoC route needs his word and a count first. (E10, 4987 and 4998)
- Addresses that do not name a class: he wants it configurable per project; no design agreed. (E8, 4889)
- The shape of the "where a fact came from" statement: to show him on one entity. (E8, 4902)
- Non-MARC route candidate rules (b) and (c): "his to order". (E17, 5286)
- Bonhams kept with "W. & F.C. Bonham & Sons" APART (Opus's reading) though he leaned to Fable's: to ask him. (E26, 5519)
- His word "apply" for `families-divide` / `families-apply` on pmc-2026. (unsure) (E26, 5502)
- Whether the project's default for a renamed body is "one thing" (set TRUE); whether "X in association with Y" is two publishers at the reconcile too (823 strings). (unsure) (E27, 5541)
- Trial projects `met-pubs`, `met-pubs-ids`, `met-auction`: removable when he likes; a push is his. (E25, 5493; E15, 5208)

### C. DECISIONS AND STANDING RULES

- `pmc-families` IS THE REFERENCE PMC BUILD (from the exports and the 29 families, no desk): not removed, not touched, not re-decided; matching changes are measured against it (owner, 2026-12-03; 5457, 5209).
- The owner pushes; the session does not (2026-12-03; 5457).
- THE OUTPUT'S RULE (owner, 2026-12-05; 5005, 4915): lose no information and add what the tool learned (equivalents, dates, family relations, desk decisions, AI help, TGN coordinates). Made subtler: NOTHING IS LOST BY ACCIDENT; what is left out is a person's decision, seen and counted, and may differ by the use. The output reports what it did not place.
- THE OUTPUT PROFILE (agreed 2026-12-05, "build it file-first for PMC's library"; 4857, 4922): a table, a row a field (or code, or value-kind); written as a kind on work or copy, or left out with a reason; undecided rows counted at every export. A USE is a view of it ("full"; "discovery" leaves out administrative rows).
- The profile lives IN THE STORE (owner, 2026-12-05; 4768): `ProjectManifest.Output`, by source system.
- Two kinds of run (owner, 2026-12-05; 4859): A LOOK (any part, scratch folder, no promises) and A VERSION (whole project, kept, comparable).
- Form of the output (2026-12-05; 4867): one file a document, its path its address below the project's base; a tarball or load file is a delivery made FROM the files.
- The thin browser is a program of its own (tools/Browse), not a workbench page. No new workbench pages before the split (4871, 4938).
- The two collections for the output: PMC's library and the Met auction set (owner, 2026-12-05; 4888).
- PMC keeps the original's addresses (library/work/, library/object/, person/ ...); another project may choose addresses naming no class (owner, 2026-12-05; 4889).
- Names still waiting are written as the project's own entities; exports are a series (owner, 2026-12-05; 4897).
- Any model help at the desk has TWO ROUTES: paid API on demand, or a prompt file out and an answers file in, checked and confirmed by a person (owner, 2026-12-05; 4905). Preliminary AI work is done in the session, not by paid calls.
- Former owner written as what the catalogue is `about`: "OK for now" (owner, 2026-12-05; 4634).
- Compound headings follow linked.art's pattern: a Type whose `created_by` Creation is `influenced_by` its parts, in order (requirement, owner, 2026-12-05; 4964).
- Family relations follow the model agreed with linked.art's editor on 2026-12-02 (docs/upstream-issues.md section 7) (5020).
- Borrowed dates (owner, 2026-12-04, built 2026-12-05; 5160): a date an undated LoC heading borrowed through Wikidata still rules the candidate out, but where the string would MINT, an exact record so marked sends it to a PERSON. The rule sits at the mint, not the veto.
- A family named as an agent is never matched to LCSH's surname heading (" family") outside subject contexts; a name with "Mrs" is always queued, never accepted onto a record that does not say "Mrs" (owner, 2026-12-04; 5293).
- 653 (owner, 2026-12-04; 5395): its meaning is the PROJECT'S to state, not gathered by vanilla MARC rules, and must be makeable through the workbench. A phrase round a name ("Estate of X") is kept as a role and the name within is matched. Couples are one string, one minted entity, not split; modelled at the output.
- Matching rules (owner, 2026-12-03; 5475): the same words in one field under several vocabularies are one CONCEPT; a FAST record's form is no objection where the one LoC heading it names fits; events are allowed as subjects; the LoC genre/form terms are loaded.
- A value wholly in square brackets is the cataloguer's supplied value: the name within is read, with "supplied by the cataloguer" as a role, in both readers (2026-12-04; 5213).
- A house rule wins for the name it covers and the family thing holds for the rest (proposed 2026-12-01, 5536). (unsure whether agreed)
- EVERY PRESS OF "ASK AI" SPENDS HIS MONEY: pressed only as a test, each said to him. He works in the Chrome signed in as `claude` (5552).
- Loads run one after another, with nothing else on the database (5481, 5467).

### D. REFERENCE FACTS

- Output commands: `Align write-entities --dataset X --out <folder> [--limit N]`; `Align output-profile --file <export> --out <profile.json> [--coded "field|sep|pattern"]`, `--show`, `--marc-defaults [--dataset X]`, `--dataset X --put <file>`, `--take <file> [--system S]`; `Align write-records --dataset X --file <export> [--profile <p>] --out <folder> [--use full|discovery] [--limit N]`; `Align keep-output --dataset X --folder <folder> --keep <folder of versions> [--note]`; `Align compare-output --from A --to B [--dataset X]`. (4653, 4783, 4813, 4943)
- Browser: `dotnet run --project tools/Browse -- --folder <output folder> [--base <address>] [--port 5210]`; 183,856 documents indexed in under a minute. (4770)
- Code: src/LinkedArtNet.Alignment/Output/OutputProfile.cs; `EntityDocument.Of`; `OutputProfiles.MarcDefaults`; `RecordNamesAsync`; `CompositePartEntitiesAsync`; `ProjectManifest.Output`, `.Readings`, `.Record`; `MarcKnowledge.Supplied`, `.Within`, `.Tidy`; `ExportAdvice.ToRules`; `ExportCollector`; `NotHerHusband`; `Candidate.DatesFrom`; `FindEntitiesByLabelsAsync`. (various)
- PMC library output baseline (reports/out-pmc-library): 63,392 read, 55,847 works, 58,130 copies, 7,545 left out whole; 69,879 entities, of which 1,591 are named by no other document; twelve place documents. (4647, 4838, 4742)
- Met auction output: 1,220 records, 4,771 files, 11,865 links, none missing; the kept version is in reports/versions (persons 78 of 1,797 with an identifier, groups 115 of 375). (4659, 4690)
- reports/ is git-ignored. It holds reports/pmc_output_profile.py (fills PMC's profile from the original converter), reports/pmc_lost.py, reports/marc_tags.py, reports/marc_owners.py, reports/samples/met-auction/met-auction-rules.json, reports/profiles/advice-2024-03-11_library.json (the helper's paid answer for PMC's library). (4824, 5036, 5385, 5256)
- PMC export of 2024-03-11 has a non-UTF-8 byte at line 1,508,086. (5037)
- The original converter: branch pmc-2, LinkedArt/PmcTransformer; its tables in C:\git\digirati-co-uk\pmc-lux\mappings (library/roles.json 33 roles, common/noteTypes.json, lang-aat.json, lang3-2.json); its output in C:\pmc\full_output. Its faults not to copy are listed at 5091-5096. (5058)
- The store keeps only a thin slice of a record (title, year, name fields, role, identifiers), so record output is a second reading of the export. (5105)
- Subject headings in pmc-families: 16,084 subdivided headings with parts in order (`source_string_parts`); LoC has 197,060 compound of 468,104 subject records, with `components`. (4978)
- Same-name counts on pmc-families: persons 3,149 names shared by 7,365 entities, 1,552 names with one entity aligned and one not; groups 703 (66); places 102 (56); concepts 231 (12). (4719)
- Authority loads: `load-loc D:/datadumps/genreForms.madsrdf.nt.gz --vocab genreforms --version 2026-12-03` (3 minutes, 2,681 records, source "lcgft"); `load-fast D:/datadumps/fast --version 2024-10-10` (31 to 33 minutes, 1,947,101 records); names 10,493,874; subjects 468,104. Dumps are in D:/datadumps; the database is on C:. "lcgft" and FAST are in no project's sources: reached by identifier only. (5425, 5481, 5161)
- 354,980 LoC name records carry "datesFrom" (dates borrowed through Wikidata). (5183)
- Reconcile time by stage: the "store" stage was most of every build (pmc-families 8,873s against 1,250s for all five authority indexes; met-pubs-ids 1,699 of about 2,300s). (5145)
- Met baselines: publications (met-pubs-ids) considered 12,363, accepted 7,095, queued 420, minted 1,715; auction accepted 297, queued 428, minted 1,573 (owners: minted 1,537, queued 401, accepted 125); blind baseline run-20261205-125653-nekvj5 (51 minutes). (4751, 4641)
- Non-MARC route measured against pmc-families (trial `pmc-route`, removed): corpauthor 4,734 in both, 226 general only, 0 hand-written only; persauthorfull 20,840 / 550 / 160; place 2,690 / 43 / 111; publisher 10,685 / 1,961 / 826. (5271)
- Non-MARC commands: `rules-from-advice --file --advice [--out]`; `manifest --use-rules <file>`; `collect-export`; `build-project --export <file> --rules <file>`; MARC: `manifest --use-marc --rules <file>`, `build-project --marc <file> --rules <file>`. (5263, 5381)
- Families state at 2026-12-02: 29 families kept in `pmc-2026`, 8 overrides of 2024 left; `Align families-check --dataset pmc-2026` writes reports/families-check.txt; store at schema 22 on 2026-12-01; projects `pmc`, `pmc-2024`, `pmc-2026` remained. (5500, 5528, 5534)
- Helper: `claude-opus-5-5` asks, `claude-fable-5-2` checks; answers in `family_advice`; a Fable check cost about 0.73 dollars and 159 seconds (Sotheby's), 0.19 (Foster); the key was then in `deploy/workbench/.env` (never read). (5550)
- linked.art facts checked at source: no pattern for a family, couple or estate; provenance is an Activity with an Acquisition part; an auction is an Activity (aat 300054751), its catalogue a LinguisticObject (300026068) `about` the sale. (5118)
- Test counts at last mention: alignment 270, workbench 5 of 5 (2026-12-05); the full loop on 2026-12-03: Agents 101, Dates.Service 24, Dates 1,461, Examples 943, ExamplesSite 55, LinkedArtNet 486. (4664, 5471)

### E. NAMED BLOCKS

No "Held for Fable" block and no 'THE PASS OVER OPUS'S ENTRIES' entry in this chunk. Entries that tell a session to resume, or that other entries cite by name:
- "WHERE THE SESSION STOPPED, 2026-12-04 EVENING": 5180-5209.
- "WHERE THE SESSION STOPPED, 2026-12-03 EVENING": 5469-5495 (cited by E22 at 5423).
- "WHERE THE SESSION STOPPED, 2026-12-02 EVENING" ("RESUME HERE, AND SHOW HIM THIS FIRST"): 5497-5521.
- "WHERE THE SESSION STOPPED, 2026-12-01 EVENING" ("RESUME HERE; this entry replaces the earlier ... of the same day"): 5523-5556 (runs to the chunk's end; may continue in the next chunk).
- Cited from here but not in this chunk: 'WHILE FAST LOADED AGAIN' (cited at 5486), "SEVEN FAMILIES KEPT, AND WHAT THEY WOULD DO" (cited at 5533), "doc 17 section 8" (change log).

## Part 7: lines 5557 to 6460

Holds: 'THE PASS OVER OPUS'S ENTRIES' and the old Held for Fable notes (2026-11-25 to 29).

CHUNK 07 = lines 5557 to 6460 of docs/00-plan.md (original line = chunk line + 5556). I read all 904 lines. Line numbers below are ORIGINAL line numbers.

The chunk holds four things:
- two short entries of 2026-11-30 (L5558-5564);
- the entry "THE PASS OVER OPUS'S ENTRIES" (L5566-5670);
- the whole "Held for Fable" block (L5672-6421);
- the start of "THE SECOND ROUND" (L6423-6460, cut off by the chunk end).

The PASS entry (2026-11-28) is the later text that says what became of each Held note. Under A I list only what it leaves as B (built, untried), C (open, not built), D (rows to work) or E (item 7), plus Held notes the PASS does not mention at all (marked "not in the PASS").

=====================================================================
A. OPEN ITEMS
=====================================================================

--- From "THE PASS OVER OPUS'S ENTRIES, 2026-11-28 night (step 4 of the order" (L5566) ---

Not checked (PASS section A, L5604-5605):
- "Stewart, Ann (author)" read with its forename: "THE FIRST NOT CHECKED: try it" (the parse fault is at L6011). 2026-11-28.

PASS section B, "BUILT, NOT YET PRESSED OR SEEN LIVE" (L5606-5615): each to be tried and reported on.
- L5607: "Same as the entity just chosen" at the head of the card the desk jumps to (role variants; the publisher twin after Keep as local), and its warning where only a candidate links the two (Pope, St Andrew's, Photo London).
- L5609: one "Same as X" where an entity holds two of a card's rows (Claude Lorrain, Ethel Walker).
- L5610: the by-record panel: its lookahead, "none of these: keep as a local authority", search results as choices, which candidate cites which record.
- L5612: the reprint sign and the edition and series fields on a card.
- L5613: the sale-catalogue block where ULAN has two of the name (Abbott, Jones, Wright, Eyre): does it help choose?
- L5614: the fifth and sixth checks worked in volume (73 and 519 rows): the first real test of both screens.
- L5615: an archive name's card: the cataloguer's identifier, "at odds", "not in the local indexes". (The second round at L6423 began trying this; see below.)

PASS section C, "OPEN, SMALL, NOT BUILT" (L5616-5640; "none counted yet"):
- L5617: with a record ticked, nothing by the candidates says the press decides only it; ticking moves the page down.
- L5618: the search box: select on focus ("MITMIT Press"); a page of the project's entities hides the index rows ("Church"); ", S" ignored ("Summers, S").
- L5619: "Same as this" on a placeholder row and on search rows names no target.
- L5620: place groups split on spelling (Boston, Boston Mass); a decided group still says "decide only these"; "1 record or group ticked" for a group of 13.
- L5622: the first row tinted as the lead among several level; "written another way" lists strings without their records.
- L5623: ruled-out rows have no "together" box (Soldi); a group row's "Same as" brings the group's other identifiers unsaid (Cole).
- L5625: Keep as local: class defaults to Person in a body's field; the kept entity keeps a person/ path (Amber Lane Press at person/unrec_ppna3bd5); the label box drops the string's dates; "Known elsewhere" refuses an archive's own page (only listed namespaces pass).
- L5627: logs: no "stray characters" kind; a truncated name needs Log and then Set aside ("Hall,", string 13465); "pe[Neue Staatsgalerie]" read as "pe".
- L5629: banners with one label twice ("Merged X into X"); "seen 1 time" for 13 records; ALIGNED over "None: a local authority"; a refusal to add an identifier that shows nothing; after a merge from a check, back to the entity and not the check's list.
- L5632: "Report the entity" only where the entity is a candidate, not where the hint offers it (Penguin).
- L5633: the publisher's place hint does not read the entity's own label ("Morris Museum of Art (Augusta, Ga.)").
- L5634: the jump out of the chosen list into another field without asking.
- L5635: "event (not usual in this field)" in subject headings.
- L5636-5640, in the rules (none built):
  - the string's own qualifier in the ranking (Museum of Modern Art (Oxford));
  - a clashing place as a rule-out (St Peter's, Helperthorpe);
  - an unqualified string onto a variant with a kind (Gothic style);
  - a "ca." a few years out (Pugin);
  - historic counties (Middlesex, Lancashire) and the 372 minted "House (County)";
  - "Name (City)" as the dealer form (Leger, Miles);
  - a subdivision after a place is a place;
  - "(London)" between a body and its unit (RIBA. Drawings Collection);
  - the record's other fields (Lamport's keyword, Beeston's title);
  - century dates read as the year 2000.
- L5668-5670, the PASS's view of C: too long to build before the round and should not all be built. The round is to say which of C still cost a reviewer time now that A and B are in; those are built after it.

PASS section D, "ROWS TO WORK" (data, at the desk or the checks; nothing to build first) (L5641-5656):
- L5642: wrong alignments on publishers: Penguin Books (N.Z.), Jonathan Cape & Harrison Smith, Country Life Academy, Pilgrim Press (Auckland), John Donald Robb Archive, Merrell & Associates, Black and White Band, Pall Mall Press (Paris), Black Dog, ICA Jaipur, Unicorn Press (Bryan), Longman & Co.; Forde Abbey; the 93 bodies of the check "a body aligned to a namesake elsewhere" not ruled on. (Detail at L5782-5795.)
- L5646, duplicates to merge:
  - the 18 with only the import's identifiers (reports/w1.sql: Derby, Manchester twice, Leicester, Newark, Amherst ...);
  - Edinburgh City Art Centre, Thomas Nelson, George Bell, Arts décoratifs, Nottingham Castle Museum, Virtue, Sutton, Sims Reed, Athens twice over;
  - the entities holding two LoC records (Clark Art Institute and its library, Gemäldegalerie, Bethnal Green, Modern Art Oxford, Galleria Borghese);
  - the Liverpool Biennial placeholders (six or more provisional entities classed person, L6067).
- L5650: topics under place/ (Castles 43 records, Prisons, Archaeology, Americans, Princes; "some 28"): the imported LUX place identifier to be checked, and the class. "NOT LOOKED AT".
- L5652, still waiting:
  - the places not found (Botley, Kirstead, Moggerhanger, Mount Stuart, Brook, Grosmont ...; full list L5740-5744);
  - the counties (Galway, Wexford, Kerry ...);
  - "Mr Wright", "Mr Tait" and the auctioneers of several of the name;
  - Christie, Sharp and Harper (string 7085: person/unrec_j956hax5, class Person on a ULAN group);
  - the six transliteration faults for the cataloguers (Hermitage twice, Moscow Kremlin museums, "Britanskiæi Sovet ...", "Klokov, Sergeæi"; L6339-6344);
  - "Politics" (16 records);
  - "Christian church" (4 records).

PASS section E, "FOR ITEM 7 (design or modelling; not the desk's)" (L5657-5667):
- L5658: Ask-an-AI: the prompt's inputs and the cases where judgement earns its place (body or building, which namesake, a heading against its title, the inversion "Guy, Head", a reprint); the lookups it needs (LoC by title, now the citations; an exact LCSH label; an ISBN registrant). Prompt inputs are listed at L5945-5952.
- L5661: the publisher overview ("helicopter view", reports/q-pubheli.sql) and pre-canned views against a query builder. Design at L5770-5780: a row offers its button only when one entity agrees on place and years.
- L5662, modelling:
  - one firm under successive names (Longman, Marlborough, Seeley, Libson);
  - a person or the firm named for him (Tyas);
  - a body and its building;
  - an edition and its series (Photo London, the Biennale, the Summer Exhibition; no "edition of" relation);
  - works (no class: De profundis, Rake's progress, Ark);
  - form subdivisions and which vocabulary a flattened subdivision goes to;
  - LCSH's changed headings as a table.
- L5666: labels: TGN's vernacular ("Pākistān", "Han'guk"), bare places ("Amherst"), the place on a generic name (Museum of Fine Arts), an old firm name (Marlborough-Gerson), the 3,000 persons counted; unmerge and its journal.

--- Held for Fable notes NOT IN THE PASS (not marked as dealt with anywhere in this chunk) ---

"2026-11-25, carried over from Fable's own list of the night before" (L5674-5678):
- The reconciler's "at home" does not know an entity placed by a library heading ("Windsor").
- The Decide screen's older words on the first check's new kinds of row.
- Namesakes within one country sort into "the same place under another record" and are offered the replace button ("Chippenham", "Highgate").

"2026-11-25, Opus at the place queue (98 to about 30)":
- L5748: "Walterstone" and "Walterstone, near Abergavenny": the open item of three placeholders, not touched.
- L5743: "L (colonnade)" (Sotheby's, no candidates: perhaps a stray), not decided. (unsure)

"2026-11-25 afternoon, Opus at the publisher queue (735 to 565":
- L5825: "Castle Ashby" (a place entity) was among the strings left pointing at a wrong entity through a merged placeholder. The PASS names only four residues taken off (Houses of Parliament, Palace of Westminster, Alfa, Arts Council Collection). (unsure)
- L5794-5795: hints that offer a wrong entity: "Anderson & Garland" for "Garland" (New York); "Electa Napoli" for "Electa". (unsure)

"2026-11-25 evening, Opus, publisher queue continued" (L5850):
- L5857: the card search needs all words to match ("Stanley auction" finds nothing). The PASS's kind filter may answer it. (unsure)
- L5859: auctioneers still queued for want of a first name or place: "Mr Wright", "Mr Cameron", "Messrs Robins", "Mr Hone", "Mr Stewart", "Mr Cauty" and a score more. Some were decided later (L5996-6000). Left there: Abbott, Thomas, Williams, Wilson, Jones, Eyre/Eyres, Wright/Wright James.
- L5869-5874, what was left of the publisher queue (435):
  - short names needing a decision on which firm or which years (Bell, Allen, Macdonald, Seeley, Virtue, Lowell Libson, Blackwell, Viking, Rizzoli, Scala, Museum of Fine Arts, Norton, Studio);
  - about 150 single-record names with no index entry (a local authority each, person or group to be said);
  - old-style "Surname, Forename (publisher)" strings where the candidate's dates disagree.

"2026-11-25 late, Opus, an evidence run on the journeys not yet tried" (L5875):
- L5882: the hint offered four other Museums of Fine Arts but not Boston or Houston, where the records are. (unsure)
- L5895: merge from the entity page has no confirmation and no unmerge; a third provisional "Waterman Fine Art Ltd" is listed with nothing to tell it apart. (Unmerge is in PASS E.)
- L5901-5903: the duplicates check grew from 150 to 161 pairs during a day's desk work. "Whether desk Accepts make duplicates ... wants a count": not counted.
- L5909: after "Not a name" on "Anonymous", the same record's corporate-author "Anonymous" was not offered next. (unsure)

"2026-11-25 night, Opus, the general queue (all fields)" (L5911):
- L5953: "Skip for now" drops the field filter (persauthorfull to all fields). The PASS says only that "just this one" keeps the field. (unsure)
- L5957-5959: "Keep as local authority" for a common name ("Smith, Margaret") would draw every later namesake to it: the label wants a qualifier the matcher respects.
- L5923: skipped and not decided: SOGO, Winstanley and Co (Manchester), Margaret Smith, John Ford (Ackermann), James Russell (Ravilious), Newcastle (Bridgend, Wales).

"2026-11-25 later, Opus, the general queue continued" (L5960):
- L5988-5989: the card offers the building first for a corporate author (Anglesey Abbey). (unsure; modelling in PASS E)
- L5981-5984: the "A misspelling, perhaps" hint frames an older LCSH form, or a singular, as a misspelling ("Paintings, European", "Exhibition"). (unsure)

"2026-11-25 later, Opus, subject subdivisions (keywords:sub" (L6031):
- L6047-6050: the buttons "Same as Derby (England)" and "Same as Derby (Derbyshire, England)" do not say which entity. (The duplicate pairs are in PASS D.)
- L6051-6053: left queued: Galway (County), Wexford (County), Illinois, Windermere (town or lake?), Antwerp, Walmer, Londonderry, Armagh, Down, Kerry, and the form subdivisions.
- L6036-6038: titles of works ("De profundis", "Allegro", "White horse (Frick Collection)") set aside: no class for a work.

"2026-11-25 night, Opus, personal authors (persauthorfull)" (L6075):
- L6083-6086: role variants: "written another way" does not list the other roles of the same name; the desk could offer the role variants together, with their records, to tick. (unsure; partly PASS B L5607)

"2026-11-25 night, Opus, whole subject headings (keywords, 925 queued)" (L6095):
- L6112: the date test ignores a death date a few years out (G.S. Shepherd, d. 1858 against 1861/1862). The PASS covers "1728 or 1732" and leaves "ca." open. (unsure)
- L6107: reports/q-housequal.sql (a LIKE over 10 million index rows) never finished: a count of such headings needs the label index. See L6328-6329 below.

"2026-11-25 night, Opus, whole subject headings continued: the photographic archive's artists" (L6115):
- L6128-6133: HELD: whether the "one record each, neither at odds" pairing rule should want a date on both sides (George Graham, Henry Duke wrongly paired). L6313-6316 later found the decided pairings hold in a sample of 40. No rule change recorded. (unsure)
- L6161-6165: "Tyrone, Thomas, 1634-1704" (string 40852), probably Thomas Tryon (LoC n83051080): logged, not confirmed, still to decide.
- L6146-6148: Forde Abbey: the publisher string of a 2006 garden guide sits on LoC's medieval abbey community: "a probable WRONG ALIGNMENT, not untangled" (also PASS D).

"2026-11-25 night, Opus, whole subject headings, a third run" (L6170):
- L6204: id.loc.gov asks a browser to prove it is not a bot, so a label cannot be checked there by script; an exact-label lookup in the store's LCSH is wanted.
- L6207-6209: "Politics": which vocabulary a flattened subdivision goes to is a policy question, HELD (PASS D and E).
- L6221-6223: "Franco--British": the hyphen turned into the subdivision mark, "the hyphen fault in another form". Not named among the PASS's hyphen mends. (unsure)

"2026-11-25 night, Opus, main headings (keywords:head" (L6224):
- L6241: LoC's record for R. L. Stevenson displays as "R.L. スティーブンソン": a Japanese variant chosen as LoC's display label.
- L6255-6256: two more "Manchester" place entities, each aligned only to a VIAF record (viaf 131384326, 137326658): probable duplicates, not merged (PASS D).
- L6245-6248: "Hogarth ... Rake's progress" and "Ark (London, England : 1950)" skipped (works; PASS E).

"2026-11-26 small hours, Opus, GAUGING THE PATTERNS" (L6260):
- L6270-6277: HELD: whether "one clear LoC candidate plus a record-year check" becomes a rule (259 personal authors wait on one clear LoC candidate; a sample of 30 gave about 24 right and 2 wrong, both caught by the check). The PASS records a born-too-late rule and "an undated author onto a dated heading (146)"; it does not say this one was settled. (unsure)
- L6290-6295: active dates: the exact check is done per the PASS. An OVERLAP check is not recorded as built: 80 strings have a ULAN candidate whose years differ or overlap. (unsure)
- L6328-6329: how many of the 372 minted "House (County)" strings LCSH/LoC hold: needs an exact-label lookup, not a LIKE; not counted.
- L6349-6351: a desk act for a two-value string ("these are A and B") does not exist. The PASS says co-publishers at ";" are now lists (275); the desk act is not mentioned. (unsure)
- L6378-6383: exact-name onto an undated entity: 227 of the 622 person decisions cannot be checked (201 identifiers without dates in the store, 26 no identifiers). No action recorded.
- L6390-6392: exact-name put editions onto the undated series (Biennale di Venezia 56th, RA Summer Exhibition 251st, Coventry Biennial 3rd) (modelling, PASS E).
- L6393-6404: "born after the book": 47 imported person entities; only Hilliard, Carl Winter and Christopher Wood were untangled. Now the fifth check (76 rows, 73 left per L5586): rows to work.
- L6416-6418: for a short publisher name the project's own firms are only in the hint line, and absent when the hint does not fire ("MIT"). (unsure; the publisher overview in PASS E)
- L6419-6421: no way to leave a by-time case (Lowell Libson Ltd then Lowell Libson & Jonny Yarker Ltd; Seeley) other than skipping (PASS E).

Possible faults in the authorities themselves, noted and not reported anywhere (unsure whether they are owed upstream):
- L6167-6168: ULAN, two records for H.T. Baldwin (500011251, 500672196).
- L6219-6221: ULAN, a second William Turner 1762-1835.
- L6242: LoC, Ethel Walker's birth "181-06-09".
- L6435-6437: Wikidata Q53508661 "Gaspare Lopez, -1740" and LoC no2011091383, perhaps a duplicate of Gasparo Lopez.

--- From "2026-11-29 afternoon, Opus, THE SECOND ROUND begins (briefed by" (L6423; continues past the chunk end) ---
- L6431: "accept anyway" exists only on a single row, not on the group (Griffier; "the Soldi gap again").
- L6438-6439: "Same as" from a search row does not carry the card's own identifier across (Hearst: VIAF 84064 added by hand).
- "WHAT AN ARCHIVE CARD LACKS (as a user)" (L6443-6460):
  1. L6444: the asserted group shows only what the identifier reaches; the ordinary candidates of the name (ULAN's, LoC's) are not on the card. Six of ten needed a search to complete them.
  2. L6447: the search's "Accept the ticked as one" boxes cannot include the card's own group: three screens for one act, five times.
  3. L6450: "Identifier added." appears at the top, off-screen.
  4. L6452: the card search "Birley, Robert" does not find LoC's "Birley, Robert, Sir, 1903-1982": a title between forename and dates hides a heading.
  5. L6454: two wordings for "Same as": "Marked as the same entity" (search row) and "Accepted." (the card's button).
  6. L6456: the authority record's own row under "In the records" is the folded "(none given)" group with nothing but a box.
  7. L6458: the entity page still says "seen 1 time" for a string in 11 records (Birley).
  8. L6459-6460: the "Known elsewhere" box's placeholder is one real archive's address (manuscripts.nls.uk/agents/...): "worth a look" against the rule that page text names no one project's data.

=====================================================================
B. WAITING FOR THE OWNER
=====================================================================
- L5558-5563, 2026-11-30, "THE LUX CORRECTIONS SET, the owner's first answers":
  - HE IS TO ASK LUX what form the corrections set should take ("I suspect linked art, but I haven't asked yet").
  - Whether rule-decided corrections go beside hand-checked ones: he is "not sure".
  - My proposal for the rows was put to him and no answer is recorded: a row per published address, with the kind (clash, addition, withdrawal), the evidence, and whether a person or a rule decided; compared against what 2024 published (the import), not `pmc` as it stands.
- L5653 (PASS D) and L5745-5747, 2026-11-25, "Opus at the place queue": several places in one field ("Kingston, Montreal", "Rutherford, Madison, Teaneck", "London, New York & Bombay"): log as "two values in one field" or decide by the first place is "the owner's call".
- L5656 (PASS D), 2026-11-28: "The owner's": person/rf8uf86m "Quick, Richard, 1943-2009"; the 490 clear rows of the sixth check.
- L5767-5768 and L5778-5780, 2026-11-25, publisher queue: the owner's own question, pre-canned queries as views against a query-building search facility, is "something to consider" (in PASS E).
- L6435-6437, 2026-11-29, second round: the Lopez identifiers left out with a note on the entity, "not mine to judge". (unsure whether it is for the owner)

=====================================================================
C. DECISIONS AND STANDING RULES
=====================================================================
- 2026-11-30 (L5564), owner: "Generally I am keen to parallelise our work to use up time spent on long runs."
- 2026-11-30 (L5558-5559), owner: the LUX corrections set includes what 2024 asserted and the project now leaves undecided ("yes I don't see why not").
- 2026-11-28 (L5569-5570): "THE PASS OVER OPUS'S ENTRIES" is the brief for the second Opus round: A is what to trust, B what to try and report on, C what will still be met, D the rows waiting to be worked, E what is not the desk's.
- 2026-11-28 (L5668-5670): C is not all to be built; the round says which of C still cost a reviewer time, and those are built after it.
- 2026-11-25 (L5681-5682, L5875-5876), owner: the desk work is for "perfecting the UI rather than delivering the data"; the whole process may be reset and rerun.
- 2026-11-25 (L5759-5761), owner: the reviewer (Opus) may use web searches and research to work out who a publisher is; "if your research activities are inconclusive or if you're not confident in the results, still skip".
- 2026-11-25 (L5762-5765), owner: perfect the user journey; "not overburden the user with too many ways to control the process, but not to skimp on the tools ... these users can handle complexity, but they won't like frustration or confusion".
- 2026-11-25 (L5810), owner: "Untangling is an important user journey, not just aligning".
- 2026-11-25 (L5834), owner: notice where a page load is over-long and could benefit from query improvement or indexes.
- 2026-11-25 (L5855): the owner's rule that a button names its target; one button for one act (L6138-6140).
- 2026-11-25/26 (L5969, L6261, L6307-6308): the division of work: counts by Opus are read-only and the conclusions are Fable's; rule changes (the splitter, the minting class), reconciles and undoing rule decisions are Fable's and not touched at the desk.
- 2026-11-25 (L5754-5756): Opus presses each card only after reading it and reads each decision back in the store.
- 2026-11-25 (L5950-5952): the Ask-an-AI answer ends in one of the card's own actions, so the person presses it and the decision stays theirs.
- 2026-11-25 onward (L5939-5941, L5988, L6062, L6406-6407), practice so far, case by case and not a ruling: a subject heading goes to LCSH's building, a corporate author to the body (ULAN's repository).
- 2026-11-29 (L6423-6424), owner for the second round: "drive the workbench, following the plan and also noting anything else you spot as a user"; as `claude`, each card read first; archive cards opened with "Look again" first.

=====================================================================
D. REFERENCE FACTS
=====================================================================
1. Opus's read-only queries are in reports/ (git-ignored): q-pubheli.sql (publisher overview), q-opdate.sql, q-cardshape.sql, q-oneclear.sql, q-oneclear-sample.sql, q-rolevariants*.sql, q-activedates.sql, q-hyphenfrag*.sql, q-voteplace*.sql, q-onerecpair*.sql, q-housecounty*.sql, q-housequal.sql (stalls), q-mint*.sql, q-mojibake.sql, q-multivalue.sql, q-exactname-dates*.sql, q-bornafter.sql, w1.sql (the 18 duplicates with only the import's identifiers). Counts read decisions.evidence->'groups' (L6261).
2. Unfolding the placeholder on Undo of "Same as" applies only to decisions from 2026-11-27; older ones are not unfolded (L5573-5574). New persons are labelled with the dated heading in catalogue order from 2026-11-27 only (L5603).
3. Checks: the fifth, "People aligned to a namesake", 76 rows with 73 left; the sixth ("cited"), 519 rows, of which 490 clear rows are the owner's (L5586, L5614, L5656).
4. Minting class by field after the mend: corporate authors as persons 241 to 40; publishers 1,453 to 55; co-publishers at ";" as lists (275) (L5579-5580).
5. The PASS's count: of some 150 notes, about 60 done, 12 built and to try, 40 small and open, 25 rows of data, 15 for item 7 (L5668).
6. Queue sizes on 2026-11-25: whole queue 3,676 to about 3,100; places 98 to 22; publishers 735 to 435; keywords 925 to about 880; keywords:head 348; keywords:sub 64; persauthorfull about 1,270 (L5680, L5703 and the entry headings).
7. Queue by card shape, 2026-11-26 (clear / several level / one at 0.90-0.95 / none above 0.90): personal authors 280/901/21/43; whole subject headings 185/349/28/263; publishers 50/207/59/65; main headings 91/164/9/56; corporate authors 29/71/8/35 (L6262-6266). "Clear" means one group >= 0.95 and no other >= 0.90.
8. Clear ones by source: personal authors 259 of 280 on LoC alone; whole subject headings 92 ULAN alone and 66 LoC alone; main headings 69 LoC alone. The LoC sample was right about nine times in ten (L6267-6277).
9. Role variants: of 1,254 queued personal-author strings, 88 names have 2 to 5 strings (205 strings); 30 have a sibling role already decided (L6283-6285).
10. Active dates: 158 queued strings carry "op"/"fl"/"active"; 65 have a ULAN candidate with the very same years, 80 differ or overlap, 13 have no ULAN candidate (L6290-6295). "op" in the photographic archive means "operated", i.e. active (L6117).
11. "House (County)" subject strings: 372 minted, 207 single, 73 queued, 68 exact-name, 47 vote, 29 human, 16 imported, 12 exact-single, 11 composite (L6323-6326).
12. The "one record each" pairing: 125 vote decisions rest on it (keywords 63, main headings 27, publishers 18, corporate authors 17); a sample of 40 held (L6313-6316).
13. Exact-name onto an undated entity: 693 decisions. Of the 622 person ones: 384 birth year agrees, 10 within the life, 201 identifiers without dates, 26 no identifiers, 2 conflict (L6378-6383).
14. Page times, 2026-11-25, warm: /p/pmc/checks 12.1 s (8.4 s later); /p/pmc 3.1 s; a card 350-620 ms; a card with a search 960 ms; the list 890 ms; site search 930 ms; the duplicates check 4.5 s (L5836-5839, L5904). The PASS says the project home went from 3 s to half a second and the Checks index now keeps counts (L5593).
15. Only Accept, Same as and Accept-together carried ticks: Review.cshtml's submit handler matched handler=Accept|SameAs|AcceptTogether (L5885-5886). A tick carried across a search shows as "tick=by|place|London" in the URL (L5883).
16. The after= fault as diagnosed: a skipped string used as the marker loses the place; a decided one does not (L6171-6173). Mended per the PASS: it begins again from the front and says so (L5581).
17. Untangling path that works: the decided card's "Decide it differently" (search, then "Same as"); on the old entity, "Pull in from the sources", "Remove" the wrong identifiers, then "Merge into another entity" or Compare. About six presses (L6365-6367, L6386-6389).
18. Auctioneers: ULAN's Getty Provenance Index auction houses are in the store. The ZA series is London sales of 1824-34 (Christie, Phillips, Foster, Stanley, Robins, Southgate), so a "Mr X" without a place there is a London auctioneer (L5927-5930).
19. String ids used as examples: Athens 32959 (record 9608154332 was the 13th); Penguin 4152; Cape 5304; Harrison 9420; City Art Centre 4756; Christie, Sharp and Harper 7085; Pearson 12094; Henry Overton 5769; Waterman 8474; "Hall," 13465; Tyrone/Tryon 40852.
20. Entity and authority ids: the old Derry placeholder place/qxak8wp5 merged into Derby place/s8vm42q3; person/rf8uf86m "Quick, Richard"; "Longman & Co." LoC nr2002013989; Hilliard the miniaturist LoC n50035194, ULAN 500028850, Wikidata Q318114 (the judge: Q14945717, LoC no2019030549); Carl Winter LoC n83013551 with Wikidata Q5040977; Photo London LoC no2016153200.
21. Hyphen fragments the rules had put onto real places (removed per the PASS), with their identifiers, at L6296-6308: "Post" (LoC n82161690, TGN 2106910), "Avant" (LoC no2025076556, TGN 2082812), "Still" (TGN 2694923), "Single" (TGN 8000613). The PASS says 16 names were kept (L5578).
22. Subject concepts under place/ carry an imported LUX place/ identifier from the old PMC data; it is not in the store, so it cannot be checked there (L6309-6312).
23. Second round, archive cards accepted on 2026-11-29: Eccardt, Ferrers, Phelps, Gaddi (ULAN 500115669, LoC n82045951 added), Griffier (ULAN 500001157, Wikidata Q1919659), Lopez (ULAN 500017655, Wikidata Q5526608), Hearst (VIAF 84064), Birley, Finberg, Chippendale (L6426-6442).

=====================================================================
E. NAMED BLOCKS
=====================================================================
- "THE PASS OVER OPUS'S ENTRIES, 2026-11-28 night (step 4 of the order, done while the stretch's LoC load ran, reading only)": L5566-5670.
  - Sections: A. DONE L5571; B. BUILT, NOT YET PRESSED OR SEEN LIVE L5606; C. OPEN, SMALL, NOT BUILT L5616; D. ROWS TO WORK L5641; E. FOR ITEM 7 L5657; THE COUNT L5668.
  - It states that it is the brief for the second Opus round.
- "**Held for Fable** (append below; newest last):": the heading is at L5672; its notes run L5674-6421.
  - All notes are dated 2026-11-25 or 2026-11-26 small hours.
  - The last sub-entry is "GAUGING THE PATTERNS" (L6260-6421); its final indented bullets (L6408-6421) are card-usability notes.
  - No note in the block is itself marked as dealt with, except "a fault found and MENDED" (L5750). The status of the rest comes only from the PASS entry above it.
- "2026-11-29 afternoon, Opus, THE SECOND ROUND begins (briefed by "THE PASS OVER OPUS'S ENTRIES"; ...": starts at L6423 and runs past the end of this chunk (L6460), so its remainder is in the next chunk. It sits directly after the Held block and may be an appended part of it; the chunk does not say.

## Part 8: lines 6461 to 7361

Holds: the second Opus round, the old standing blocks, old sections 1 to 6, the start of section 7 (2026-11-24 to 29).

Chunk 08 = original lines 6461-7361 (original line = chunk line + 6459). All 902 lines read. Line numbers below are ORIGINAL. "Fable's" = the text hands it to Fable.

### A. OPEN ITEMS

Second round at the desk, Opus, 2026-11-29 (diary entries)

Entry "2026-11-29 afternoon, Opus, the second round continued: the archive names" (6461)
- 6471: Brescianino left undecided: ULAN has two records, which one is not plain.
- 6473: Skipped: "Master of the Magdalen Legend (active 14th century)" (three ULAN records, century wrong); "Herring, Senior; John Frederick" (three project entities of the name, two provisional and empty: a duplicates tangle for the checks).
- 6478: Fable's: follow VIAF's redirects (merged or abandoned clusters), which would reach most of the 112 archive names; count how many archive VIAF numbers are such (Mantegna: archive 95706403, others use 27084155).
- 6483: A search row for a project entity shows its label and source names but not the dates or labels of its records; bare labels ("Scott, Samuel") mean opening the entity.
- 6487: "Same as" from a search row does not carry the card's own identifier (the cataloguers' VIAF) to the entity.
- 6488: For the labels pass: labels taken from LoC's odd forms ("Bartolo, di Fredi, 1330-1410", "Spagna (Artist), ...") and natural order ("Antonis Mor" though ULAN has "Mor, Antonis").

Entry "2026-11-29 later, Opus, the archive's unreachable-VIAF names finished" (6492)
- 6501: Rule in waiting, Fable's: where the cataloguers' VIAF is unreachable and one ULAN record's description states the string's dates in the same words, that record is theirs (would have taken most of the 112).
- 6511: 8 archive names skipped: Master of the Magdalen Legend; Herring senior; William De La Cour active 1716-1750; Gaugain (1748 against 1756); John Green ca. 1729-1757; J. Pringle; Clifton Tomson (possible duplicate, ULAN record dying 1831); "Clark (active 18th century); of Eton" (unsure: 6553 says "Clark, of Eton" was later decided on the cataloguers' VIAF). Archive queue 87 here, 84 in the brief.
- 6517: The project's Collings holds a Wikidata item dated 1738-1838 beside ULAN's "active 1784-1789, died 1795"; the Wikidata dates look wrong.

Entry "2026-11-29 evening, Opus, GROUP B TRIED (the things built" (6521)
- 6526: Fable's, "may matter": how many of the 266 strings the rule "cited" decided in run aump4w rest on an undifferentiated LoC record (e.g. n84008171 "Morrison, John"; the sign is bracketed "[Author of ...]" citations).
- 6529: The "one record each" pairing fault again: ULAN "Morrison, John, British painter, born 1904" grouped with LoC "Morrison, John, 1904-1998" (an Australian writer), same birth year, two men.
- 6536: By-record panel rough edges ("Young, John (author)", 14284): the lookahead sentence is unchanged after the three records are decided; the choices list "Young, John, 1755-1825 (ulan + loc)" and "(ulan)" as two groups for one man.
- 6539: The reprint sign says the author "may have died long before" for a gap of three years ("Davies, Peter (author)", 14321); the wording should want a long gap.
- 6545: The card's "In this project already ... Same as Ross, William" line offers an easy wrong press at the top of twelve level candidates (string "Ross, William" in keywords).
- 6550: The jump banner after a decision ("Same as the entity just chosen") was not read: STILL TO SEE.
- 6551: NOT YET TRIED: the sale-catalogue block where ULAN has two of the name.
- 6553: Fable's: the rule that reads "the other year of a doubt" reads ULAN's record but not a project entity dated from it (Barret the elder: "dates conflict (1732-1784 vs 1728-1784)").
- 6556: Skipped: "Brooks; William (1818-1892)" (nothing of those dates); Bronckorst (logged).
- 6557: Two project entities hold ULAN 500029224 ("Brooks, William" and "Brooks, William Tray"): for the duplicates list.
- 6559: "Search this project" does not find archive strings written "Surname; Forename" ("Ross, William" misses "Ross; William (active 1753)").
- 6562: "Same as" has three banners for one act ("Marked as the same entity.", "Accepted.", "Accepted together, with 3 identifiers.").

Entry "2026-11-29 evening, Opus, THE FIFTH CHECK ("People aligned to a namesake")" (6565)
- 6576: Residue: each emptied entity stays "aligned", standing for 0 strings, with nothing on it (ten more; the Quick entity kind of 2026-11-27). The brief says some 25 that night, after every remove and move.
- 6578: Fable's, a loader or source fault: Harold Donaldson Eberlein, LoC and Wikidata both say born 1964 (the year he died); LoC's date came from that Wikidata item.
- 6582: Fable's: the fifth check reads the first year of every field; it still lists a person whose archive file begins before his birth (Sewell). More will appear as archive names are decided.
- 6585: A check row wants "this string is not this person" beside its identifier boxes (Fraser, John: "Remove the unticked" would strip the right identifiers).

Entry "2026-11-29 evening, Opus, the fifth check continued (72 to 62)" (6591)
- 6596: Fable's: count imported Wikidata items on person entities that disagree with the entity's other identifiers (Basquiat on Beardsley, Willie Cole on Kirstein, Trenton Doyle Hancock on Francis Bacon: looks like one import fault).
- 6602: Fifth check, 62 rows left. Skipped as the row could not tell: Kahrl; Fraser, John; Boswell, James; Burke, John; John Gifford; Gravier, Yves; Goldie, George; Monaldini, Venanzio; Johnson, Hugh; Mary Dorothy George; Davies, William.
- 6606: Johnson, Hugh: LoC "born 2000", a century read as a year, the loader fault Fable found on 2026-11-27 (unsure whether mended).
- 6609: The fifth check wants a third answer, "this string is someone else" (takes the string off and decides it afresh, as "Decide it differently" does). Met five times: Fraser, Boswell, Burke, Gifford, Sewell's archive file.

Entry "2026-11-29 evening, Opus, THE SIXTH CHECK ("Authors whose book another" (6614)
- 6622: Fable's: leave undifferentiated LoC headings out of both the sixth check and the rule "cited" (sign: a bracketed "[Author of ...]" citation).
- 6623: "William Adam" (subject heading of a guide to Mellerstain) left a person entity with the import's VIAF and LUX only, not merged into Adam, William, 1689-1748: "a merge for someone who knows".
- 6630: An entity page shows only "no record of it in the store" for a Wikidata item; a reviewer would not think to press "Pull in from the sources" on an entity that looks aligned.

Entry "2026-11-29 late evening, Opus, THE SIXTH CHECK worked through A to S" (6633), holes in the check or the rule "cited", Fable's
- 6644: Catch-all headings (Alexander, David; Brooks, Alan; Fisher, Richard; Mackay, Margaret; Morrison): leave out any heading whose citations open with a bracketed "[... of" (also "[Compiler of ...]").
- 6647: A firm offered for a person (Gordon Cooke, Lowell Libson, Peter Nahum, Philip Mould): the check does not compare classes.
- 6649: A title that matched without being the book: Carline, Richard ("The Carline family" matched "DNB entry for Carline family"); Palmer, Samuel (a title that is the name with dates slipped past the name-only guard).
- 6652: The editor's heading offered for the author's book (George Gilbert Scott's memoir to the son; Boswell's Correspondence to the son of 1806-1857).
- 6656: The forename differs: Gross, Peter (editor) offered "Gross, Jean-Pierre".
- 6657: The entity is probably the person already (Purkis, Reddaway, Palmer): the row wants "give the entity this record", offered only where the entity has no LoC record or the sources link; moving makes a twin.

Entry "2026-11-29 night, Opus, THE SIXTH CHECK FINISHED as far as" (6662)
- 6672: 12 rows left "for Fable or the owner": Alexander, Brooks, Mackay; Boswell, James (author) (three Boswells, neither offer right); Carline; Gross; Palmer, Samuel; Purkis; Reddaway; "and the rest as listed".
- 6677: Fable's: a move may leave an import entity that is the same person with no strings (a twin); the move could offer to merge it.

Entry "2026-11-29 night, Opus, GROUP D, the first round's wrong publisher" (6683)
- 6690: NOT DONE: "Pilgrim Press" (23 records, Derby) and "John Donald" (7, Edinburgh) are still on wrong entities; the right firm is in no index. Probably the same kind, left: Merrell, Black and White, Pall Mall, Black Dog, ICA Jaipur, Unicorn.
- 6691: On a string the import decided onto a wrong entity, "Keep as local authority" is prefilled with the wrong entity's label and "keeps the entity"; there is no plain "none of these, and not the one it is on now".
- 6696: Emptied wrong entities stay aligned and standing for nothing (Penguin Books (Firm : N.Z.), Jonathan Cape & Harrison Smith, Country Life Academy).

Block "THE SECOND ROUND, IN BRIEF, for Fable (2026-11-29" (6699-6721): notes not marked as dealt with
- 6712: An archive card shows only what the cataloguers' identifier reaches.
- 6713: A search's "together" boxes cannot take in the card's own group.
- 6721: NOT TRIED: the jump banner "Same as the entity just chosen"; the general queue.
- Its other points (items 1-7) repeat the entries listed above; none is marked done.

Section 0 standing blocks, dated 2026-11-24 unless said (possibly stale against the 11-29 entries)

"**Next, in order.**" (6748-6758)
- 6748: (1) The desk in volume: place queue (92; reports/q-placequeue.txt; next plain ones "Bern", "Geneva", "Málaga", "Valencia", "Essen", "UK"/"United Kingdom", "Athens" by record), then publishers (735) and the other fields.
- 6750: (2) The checks' remaining rows: the fourth (rows of several), the first's 31, the duplicates (150 pairs).
- 6752: (3) Small things left rough: the Decide screen's older words on the new kinds of row; namesakes within one country sorting into "the same place"; the card coming back part-way down after "the record is wrong"; the mend note's wording for a district; the reconciler's "at home" not knowing an entity placed by a library heading.
- 6755: (4) The cataloguers' list carried on; the export's handling of not-a-name, by-record and doubt; the succession of bodies; help on a set.
- 6756: Housekeeping long due: section 7 pruned; doc 12 for the checks, the Decide screen, the Compare page, the ways out, decisions by record; doc 16's scenarios and pictures, stale.

"**Commands on return**" (6804-6873)
- 6818: The desk session script (written 2026-11-07 for the owner): holder pairs, place names with the map (ids 65756, 65782, 53131), ten strings each from publisher, corpauthor, keywords:sub and place, and the things built on the 13th and 14th "each once if not yet seen" (unsure whether ever run).
- 6856: Command 3: collect the records again after the next library export (collect-records ... --collect 2024-03-11 ...). The publisher strings without a record and the cataloguers' report ("Art, Baroque--Italy--ome", headings cut at a full stop) wait on it.
- 6848, 6863: Commands 2 and 4 are standing procedure, but they name wzkhhb (2026-11-14) as the last full run. Section 7 in this chunk has later runs (ykb9jd, t52ndf, kfg394) and the diary has aump4w, so the block is stale.

Sections 1, 2 and 5
- 6885: Agent parser has the library and tests only; service endpoint, playground, corpus and trainer are open (Phase 5; section 7, parsers).
- 6903: 3 of 183 site examples blocked by site id collisions (SiteIssue, docs/upstream-issues.md). The text also says "182 validated", which does not add up with 3 blocked.
- 6907: Phase 2 leftovers are in section 7 (parsers).
- 6910: Phase 4, hardening and release: open; items in section 7 (housekeeping and release).
- 6914: Phase 5 open: (3b) the remote half of the sources; (4) the pipeline runner with PMC as first instance; (5) workbench steps 3 to 7; (6) the Wellcome instance; (7) publishing, the LUX export (decision 15); (8) the QLever loader.
- 6980: One-way streets (owner's question, 2026-11-07), named and not solved: a published URI the store can still delete (undo-run, cleanup-orphans); an equivalent withdrawn after publication arrives as an absence, not a retraction; a merge is permanent and a split does not exist; a string's identity cannot say "in this one record it means someone else"; a corrected catalogue spelling arrives as a new string and nothing retires the old; an authority dump reloaded with records merged or retired under our equivalents. To settle before the write stage is designed.
- 6982: "Collecting strings from a fresh export and the write stage are designed, not built" (as the text says).

Section 7 (blocks of 2026-11-23 and 11-24)

"**The ways out, BUILT 2026-11-23**" (7062)
- 7079: A set-aside string has no way to be decided record by record (doc 12 section 14 step 3); "Kingston" waits on it (unsure: decisions by record were built in "The second batch", 7356, but the tie to set-aside is not stated).
- 7080: A report on an entity is a note and a list, with no check that it was put right (unsure: the second batch built "a report from the desk shown and closed on the entity's page").
- 7080: The cataloguer's doubt ("?") kept as data (unsure: the second batch only has the card say it is the cataloguer's doubt; "Next, in order" still lists the export's handling of doubt).

"**The owner's five, 2026-11-24: where each stands**" (7084)
- 7115: The VIAF and LUX identifiers that came with the Gwent heading are still on "Newport (Wales)", unverified: pull, and remove if they are Gwent's.

"**The same day, after the owner's "Agree to all"**" (7124)
- 7134: Loose items the pass align-through-headings (run-20261124-122043-y6bp64) gave, left: "Russia" (the Empire), "Waltham Abbey" (the house), "Mile End" (Mile End New Town).
- 7135: NOT ACTED ON: some 28 entities classed as places that are not ("Castles", "Brass", "Princes", "World War, 1939-1945", "Sun", houses Wikidata types as bodies).
- 7137: Places the import put on a namesake abroad by a library heading ("Stuttgart (Ark.)", "Hove (Belgium)", "North Wales (Pa.)", "Gloucester (Mass.)"...): to look at in the first check (unsure: Milano, Sevilla and Zaragoza were mended later; the others are not named).

"**The reconcile of 2026-11-24, run t52ndf, READ; a second begun**" (7149)
- 7165: Still to do: the two "Compton (Surrey)", on an entity with only VIAF and LUX, to check (not reported done in the later blocks).
- 7177: To look at: "Jefferson" (1 record) and "New Brunswick" (2), bare names possibly on the wrong namesake (not reported done).
- 7180: "Dorset" and "Shropshire" hold the unitary authority's Wikidata item where the county is meant; "Russia" the Empire's, "Turkey" the Ottoman Empire's. Seen, not mended.

"**The owner at the duplicates check, 2026-11-24 evening**" (7193)
- 7195: Compare page's leave-out boxes and added-entity search "seen on the two entities for Leeds, not pressed"; the entity page's waiting-strings list "seen on Leeds, not pressed".
- 7197: Line 7197 is a broken fragment ("As it was put before the build: the page said of a VIAF or LUX identifier only"), to delete in the tidy.

"**Working alone, 2026-11-24 evening**" (7202)
- 7227: The place queue stopped at a usage limit (queue 3,681, 92 places); next plain ones as under "Next, in order".
- 7243: The mend note says "aligned by the import to a namesake" when the fault was a district for a town: to reword.

"**The fourth check worked as `claude`, 2026-11-24 late afternoon**" (7245)
- 7249: Wrong offers left: "Brass" (no place); "Strassburg (Germany)" offered a Strassburg in Bavaria; "Abertillery (Wales)", a second entity of Abertillery, to merge.

"**The owner of the new group, 2026-11-24**" (7253)
- 7256: Still as it was: the Decide screen's older words ("Also called ...", "in United Kingdom") on rows of the new kind; a few namesakes within one country sort into the second group ("Chippenham (Cambridgeshire, England)", "Highgate (Birmingham, England)").
- 7257: Small and left: a record's name shows twice on its line in the third answer's list.

"**The owner at "Milano (Tex.)", 2026-11-24**" (7260)
- 7270: A choice of label on the Decide screen when every string goes is still not built.

"**The first check widened, BUILT 2026-11-24**" (7276)
- 7283: NOT BUILT: the Decide screen's words and the check's opening paragraph describe the first kind only; to word for both kinds "if the owner wants".
- 7286: Loose items the pass gave ("Wicklow (Ireland : County)" a municipal district, "Dalkeith (Scotland : Parish)") are among the 56 rows, to put right there (unsure).

"**After the second reconcile, 2026-11-24, at the desk as `claude`.**" (7316)
- 7323: Seen and not built: after "the record is wrong" the card comes back part-way down the search results.
- 7324: Seen and not built: the reconciler's "at home" does not know a project entity placed by a library's heading (Windsor's own entity), only a gazetteer's chain.

### B. WAITING FOR THE OWNER

- 6791, "**Decisions owed by the owner:**" 15, the LUX export's shape (THE IMPORTANT ONE, owner 2026-11-19; doc 10 7.5 item 2). It is to carry the place hierarchy and the succession of bodies, and opens the next phase. Ask the LUX team: does a source reload replace by URI; are records absent from a full dump retired; how does LUX take an equivalent we withdraw. With it: merged-away identifiers (merged_into on 381 entities, and the hand merges) written as equivalents of the survivor; the dead LUX identifiers; a reviewed Wikidata contribution export of confirmed local authorities.
- 6798, same block: 16, "Mr Hone" (finding 109, 2026-11-06): may a sale catalogue's corpauthor or publisher be the owner whose collection was sold, or is it always the auctioneer? A specialist's question, PMC's own. Until answered, the rule carries a person's Index name only when his biography names one of the manifest's `trades`; Hone's kind stays queued. (The text calls this "Open question 7 (section 6)", but section 6's question 7 is a different one.)
- 7008, section 6 "Open questions for the owner", question 7: may PMC date strings (from the local Postgres) be included in the public corpus? Open, owner to check. It is the only question in section 6 still open (7012); 1-6 and 8 are answered.
- 6760, "**For the owner to look at**" (none waits on him): duplicate pairs to merge (Leicester, Derby, Abertillery, two "Glasgow (Strathclyde)", "München"); rows that may be the American namesake ("Kensington", "Marlborough", "Cranbrook", "Dartmouth", "Winterthur (Del.)"); some 28 entities classed as places that are not; "Charterhouse" on Godalming and "Middleburg" on Virginia, on the assistant's own knowledge; the check "a body aligned to a namesake elsewhere" (93 bodies), not ruled on.
- 7229, "FOR THE OWNER TO LOOK AT (kept short; none of it waits on him)", the fuller list:
  - 7231: duplicates, a second entity for Birmingham, Sheffield, Leningrad/St Petersburg, Derby, Leeds, Leicester; "Abertillery" and "Abertillery (Wales)"; two "Glasgow (Strathclyde)"; "München (Kreisfreie Stadt München)" beside "München".
  - 7235: rows as likely the American one: "Kensington", "Marlborough", "Chesterfield", "Cranbrook", "Dartmouth", "Falmouth", "Phoenix", "Alva", "Fitzwilliam"; "Winterthur (Del.)".
  - 7238: "Strassburg (Germany)" is Strasbourg; "Brass" is no place.
  - 7239: "Dedham (England)", "Woburn (England)", "Leominster (England)", "Launceston (England)", "Louth (England)": probably right, to confirm.
  - 7242: the mend note's wording.
- 7200: the duplicate pairs Leeds, Leicester, Derby are left for him to try the Compare page on.
- 7257: the third answer ("it is this place, and only its Wikidata item is wrong") with a choice of record, built so he can retry Kingston: seen, not pressed, "his to try".
- 7267 with 7198: a better UI for the Decide screen's identifier boxes ("I still think there is a better UI but not sure what it is. Anyway, OK for now"). Ideas to put to him: two columns "stays"/"goes", or no boxes and removal as a set. The ticked-is-kept turn-round "answers, for now" (unsure whether still open).
- 7283: whether to word the Decide screen and the first check's opening paragraph for both kinds.
- 6615: sixth check, "the owner has not said to move the clear ones in bulk" (worked row by row and by screenfuls instead).
- 6672: the sixth check's 12 remaining rows are "for Fable or the owner".
- 6623: William Adam merge, "for someone who knows".
- 6923 (D5): "owner to confirm" the Popular century default; section 6 question 1 answers it (configurable, Popular until told otherwise).

### C. DECISIONS AND STANDING RULES

Section 3 (6919-6941), D1-D17
- D1: drop Microsoft.Recognizers.Text; own tokenizer and grammar.
- D2: parsing (AST) separate from realisation (policy), with a canonical EDTF-superset form between.
- D3: ISO 8601 / XSD 1.1 astronomical years (0000 = 1 BCE); lexical form yyyy-MM-ddTHH:mm:ssZ, no "+".
- D4: inclusive end instants (23:59:59).
- D5: century convention `Popular` (19th = 1800-1899), bands as thirds; overridable per profile.
- D6: circa sets a flag and does not widen bounds by default.
- D7: `_label` of every produced TimeSpan is the exact input string; Name optional by policy.
- D8: model property set generated from the 1.0 JSON schemas, enforced by a contract test.
- D9: fluent list helpers by source generator; relationships by lambda builders; C# 14 extension members.
- D10: vocabulary as a JSON registry plus generated constants.
- D11: examples are a library, a test project and a manifest; site bugs tracked as `SiteIssue`, never hacked around.
- D12: service and site are stateless containers; LLM and capture opt-in.
- D13: corpus CC0 for authored entries; imports carry their MIT/ODC-By attribution.
- D14: target net10.0 only.
- D15: property names follow the 1.0 schemas; cardinality and a few extra properties follow the site's validated examples where they disagree, each documented and reported upstream.
- D16 (owner, 2026-10-13): Set, Type, Material, Language, Currency, MeasurementUnit are full classes; embedded activities derive from EmbeddedActivity/ActivityBase, not Activity.
- D17 (owner, 2026-10-13): the registry blesses only linked.art's published terms plus documented structural terms; no instances; examples build them inline with Aat.Term / Tgn.Place / Ulan.Person.
- 6941: the alignment toolkit's decisions (the owner's numbered policies from 2026-10-17) are in doc 10 section 13.

Section 6 answers (2026-10-13 unless said)
- Century default Popular, configurable per profile; bands as thirds (0-33/34-66/67-99; decades 0-3/3-6/7-9).
- "before X" / "after X" emit one bound (ClampToYear remains an option).
- Label policy default `_label` only; labelPolicy=labelAndName|name per request and profile.
- NuGet ids LinkedArtNet and LinkedArtNet.Dates; NuGet deferred (6904).
- Keep the class name LinkedArtTimeSpan.
- Hosting resolved 2026-10-15/16: linkedart.net, dates.linkedart.net, a Mythic Beasts VPS (doc 09).

Owner's standing words and working rules
- 6723 (2026-11-24 evening): work on alone; store up interesting things for him, but a thing's presence on the list must not stop a fix that takes it off; aim for pleasurable to use and as simple as possible without removing the nuances accurate data needs. So: work the checks and the desk, mend what recurs, decide small design questions the cautious way and say so, keep his list short.
- 6767 (2026-11-19): alignment is not the end; next is building Linked Art for a triple store or a harvester such as LUX "or something we may build ourselves". The switch is taken up "when we are fresh and feeling creative", never as a digression. Until then every alignment decision is judged by what the output can say with it (town not county, the firm of the record's time, relations kept as data).
- 6743: ticked is included or kept; unticked is struck through and left out or removed (Compare page and Decide screen; owner, 2026-11-24).
- 6782: the assistant drives as `claude`, the owner reviews after (Recent changes, entities' notes); small things mended as met, rules and design put to the owner; anything counted before it is made a rule (the one uncounted rule listed fifteen right places as wrong).
- 6788: tests: the alignment and workbench projects per commit; the full loop before a push and at day end.
- 6804: from 2026-11-08 the assistant runs read-only SQL through tools/pg.sh and the Align commands, saying first; writes only through Align commands, never SQL. From 2026-11-15 it starts and stops the workbench itself, saying so; stops it before workbench tests, a code commit, a reconcile or an undo; builds neither the workbench nor tools/Align while either runs; does not stop a workbench the owner started without saying. Deciding strings, merging and the store's content stay the owner's (as written at 6808; later superseded in practice by driving as `claude`).
- 6849: the next reconcile comes with the next rule: the last full run taken back, `reconcile`, then the method diff (command 4). A method change on the same entity is a label, not a decision.
- 6976: new reconciler rules come from the desk's decisions, not from samples; the stopping criterion and the run-to-run diff are the guard.
- 6990: publication is a recorded act and nothing published is ever deleted; to be settled before the write stage is designed.
- 6480 (owner, 2026-11-29): a desk round should decide from what a user could see; no store queries to decide a card (entity pages opened instead).
- 7208 (assistant, questions left with it): no "tick all" on the checks.
- 7172, 7295: counted and NOT made rules: a guard on bare names onto the project's one entity (would catch two, queue a dozen right ones); a rule for qualified strings on differently qualified entities (64 read, all the same place); a rule for street addresses (seven cards, by hand).
- 7349 (owner, 2026-11-23): balance reacting to faults quickly against churning through many cards, to address common patterns and not bend the UI to single cases; people like maps, but the map must show the right thing.
- 7019 (owner, 2026-11-23): a best-in-class tool not swayed by PMC specifics or his previous run; clear ways of fixing things or logging what needs fixing; make it fun.
- 7292: say before a restart, and batch restarts, when the owner is on the workbench.

### D. REFERENCE FACTS

1. 6481: Why archive names wait: the archive's VIAF numbers are often clusters since merged (Mantegna 95706403 against 27084155).
2. 6496: The archive's dates for minor British painters are ULAN's own description words.
3. 6526: LoC undifferentiated records show as bracketed "[Author of ...]" / "[Compiler of ...]" citations; example n84008171.
4. 6719: Numbers on 2026-11-29: archive queue 206 to 84; fifth check 88 to 62; sixth check 517 to 12; whole queue 2,596 to about 2,490. Run aump4w's "cited" rule decided 266 strings.
5. 6778: The older project's output, to read before designing the export: C:\pmc\full_output (person 22,779 files, group 14,126, concept 25,178, place 2,866, archive 9,105, archive-authority 2,121, library, set). The code that made it is the `pmc-2` branch, reference only.
6. 6783: Workbench: `dotnet run --project src/LinkedArtNet.Workbench`, http://localhost:5200, sign in as `claude` at /signin; `local` is an owner; one sign-in is shared across Chrome, so the owner uses another browser or a private window.
7. 6810: Earlier answered queries and one-off SQL: doc 10 7.6 and doc 11 section 8.11. After a schema change run `init` first. `reports/` is git-ignored.
8. 6832: Holder-pairs query (two project entities in one group), keyed on run-20261114-192034-wzkhhb.
9. 6853: `dotnet run --project tools/Align -- undo-run --run <id>` then `-- reconcile`. A reconcile took some 45 minutes (7092).
10. 6861: collect-records command with its paths: C:\pmc\2024-03-18\2024-03-11_library\2024-03-11_library.xml, --system library, --collect 2024-03-11, --keywords C:\Users\TomCrane\Dropbox\digirati\PMC\linked.art\pmc_subjects_csv.sql.
11. 6868: The standing method-diff SQL (each run's last decision per string; an undone run keeps its evidence but nulls the entity of minted provisionals).
12. 7149: Runs of 2026-11-24: ykb9jd taken back; t52ndf (considered 45,839; matched in store 6,141; accepted 9,396; queued 3,660; minted 10,764); kfg394 (no method moved against t52ndf); pass run-20261124-122043-y6bp64 (252 of 617 thin places given an item, 81 a TGN record too; undo-run takes it back).
13. 7131: The pass follows library headings only: an item reached by VIAF alone was often the old import's namesake abroad.
14. 7183: `Reconciler.HomeWithinTheCut`: most written-about first, home leading only within prominence's guard, those at home always within the twelve. Plain "home first" put New York, Lincolnshire at the head of 1,194 records.
15. 7094: The reconcile command once took only contexts and the home place from the manifest; mended 2026-11-24. The manifest's trades then moved no person.
16. Code names: `CurationService.ReplaceItemAsync` (7256); `ReviewService.BorrowFromGazetteerAsync` (7335; parents agree, or within 75 km; hollow marker); schema 14 `record_decisions` (7356; doc 12 14.3); command `align-through-headings` (7127).
17. Pages: /p/pmc/set-aside (7071); /p/{dataset}/checks?check=thin (7140); /help/scenarios (6846).
18. Report files: reports/q-placequeue.txt, q-twelve1.txt, q-thin1.txt, through-headings-run.txt, reconcile-20261124.txt and b, diff-20261124.txt and b, q-bare1.txt, q-bare2.txt, q-counts-20261124.txt, q-outweighed-rows.txt.
19. 7224: Bulk pressing on the checks was done by a script in the page that set the screen's controls and pressed its own button, read back each time.
20. 7214: The fourth check's plain test: a bare name, the first record an inhabited place written about in sixty or more and three times the second.
21. 6795: `merged_into` on 381 entities.
22. 6800: The manifest's `trades` govern finding 109's rule.
23. 6902: Model library: 183 of 183 site examples implemented. v0.1.0 deployed 2026-10-16, v0.1.2 on 2026-10-17. Phase step lists are in doc 15, "2026-10-13 to 2026-10-19", items 1 to 30.
24. 6975: Finding 98 took 48 right places with one wrong (2026-10-26); 104 findings in eight days.
25. 7245: Full test loop was 3,262 tests on 2026-11-24.

Sections 1, 2, 4 and 5: current or dated
- Section 1, Objectives (6875-6894): reads as the original October framing and is mostly still valid as a statement of aims. Dated: it stops at "a review workbench and exports" and says nothing of the Linked Art output as the purpose (owner, 2026-11-19, at 6767) or of an API; the parser status line is a snapshot.
- Section 2, Phases (6896-6917): dated. The Phase 5 status is frozen around 2026-10-19/26 (workbench "steps 1 and 2 built, steps 3 to 7 open"; pipeline runner "open"); it ends "the current work is the desk (section 0)"; the output is still called "the LUX export". Phases 0-3 are history and could shrink to one line each.
- Section 4, Repository layout (6943-6964): dated. It lists Alignment and Workbench but no API or client projects and no api-docs/ or deploy/, which your own context notes say now exist; "eight" test projects is likely stale. Regenerate from the tree.
- Section 5, Risks (6966-6991): the first four (site drift, grammar sprawl, policy disagreement, imported corpus quality) are parser-era and stable. "Rule sprawl" and "the desk's cost" carry dated figures (104 findings, a queue of some 4,000). "One-way streets" is the most valuable and reads as still live, but its claim that the write stage is "designed, not built" needs checking against later chunks.

### E. NAMED BLOCKS

There is no block titled "Held for Fable" in this chunk. Blocks addressed by name or to a reader:
- "THE SECOND ROUND, IN BRIEF, for Fable (2026-11-29; the entries above, in order):" 6699-6721. Eight numbered points plus NUMBERS and NOT TRIED; none marked dealt with; all are under A.
- "**The owner's standing word** (2026-11-24 evening):" 6723-6728.
- "**Done on 2026-11-24**" 6730-6746.
- "**Next, in order.**" 6748-6758.
- "**For the owner to look at**" 6760-6765, and the fuller "FOR THE OWNER TO LOOK AT (kept short; none of it waits on him):" in section 7, 7229-7243.
- "**What the alignment is for, and what comes after it**" 6767-6780.
- "**How the driving goes**" 6782-6789.
- "**Decisions owed by the owner:**" 6791-6802.
- "**Commands on return**" 6804-6873, numbered commands 1-4; "section 0, command 4" is cited from section 7. It contains "**The desk session script**" from 6818.
- "## 6. Open questions for the owner" 6993-7012.
- "## 7. Open items, by area" starts at 7014; its blocks are dated, newest first, "above 'The second batch'" (7349), which the chunk cuts off at 7361 mid-list.

## Part 9: lines 7362 to 8429

Holds: old section 7: workbench and desk, reconciler (2026-10 to 2026-11-22).

Chunk 09 = original lines 7362 to 8429 (original line = chunk line + 7360; all numbers below are ORIGINAL line numbers). Format: item | date | "first words verbatim" | area | line.
Areas: [LOG] = tail of a day log whose heading is in the previous chunk (the assistant as `claude` on the place queue; date not in this chunk); [1122] = "The work of 2026-11-22, in full"; [WD] = "Workbench and desk (doc 12 sections 5 to 8 and 11)"; [REC] = "Reconciler (doc 10 sections 7 and 7.6)".

### A. OPEN ITEMS

[LOG]
- Which twelve candidates a place card keeps: candidates in the home place first ("most written-about first" drops TGN's Chatham in Kent); count first how many queued places have a home candidate among the hidden. Not built. | n.d. | "Which twelve a card keeps: "the most written-about" | LOG | 7381
- Map: a place with no coordinates to borrow them from the gazetteer by name and where it is, and say so. Not built. | n.d. | "A place with no coordinates on the map:" | LOG | 7384
- Rule to read the city from a street address or building after it ("London (59 Gordon Sq., W.C.1)", "King Street", "New Bond Street"); count first. | n.d. | "A street address or a building after a city" | LOG | 7386
- Check "entities that say too little" (thin entities: a heading only, or the import's VIAF and LUX alone), to give each its gazetteer record; count first. | n.d. | "The project's thin entities (a heading and nothing else" | LOG | 7388
- To merge: the two Newport (Wales) entities (`place/zk843mqs` and the one made from LoC's Newport (Wales)); the two for Kingston upon Thames. | n.d. | "To merge: the two entities for Newport in Wales" | LOG | 7391
- Not yet tried in the browser: the run in one act; the near spelling's hint; search results accepted as one; the entity page's report and its closing; a correction coming back to its card. | n.d. | "Not tried in the browser: the run in one act" | LOG | 7393

[1122] item 1, "not a name" (built; remainders)
- The roles ("The author", "The artist", "The editor", about 50 records) left out: for decisions by record; "Privately printed" (about 30) not settled. | 2026-11-22 | "Left out: the roles ("The author", "The artist"" | 1122 | 7412
- After "Not a name" the desk should go to the other strings of the name ("s" in two other fields), not the next card. | 2026-11-22 | "(c) after "Not a name" the desk goes to the next" | 1122 | 7430
- The decided card's notice says "the candidate that was chosen first" for a string that is no name. | 2026-11-22 | "(d) the decided card's notice still" | 1122 | 7431
- (unsure) Next card opened part-way down after an action, cause not looked for; line 7367 says a scroll-restore fault was mended in the undated log. | 2026-11-22 | "(e) seen once: after" | 1122 | 7432
- A run's report counts `notNames` strings as skipped; wants a count of its own. | 2026-11-22 | "It counts them as" | 1122 | 7487
- Cataloguers' list (/p/pmc/findings, schema 13) not built of doc 12 14.4: raising a finding from a record on the card or entity page, and from a check in bulk; kinds beyond "not a name"; a suggestion filled in by the desk; filters by system, kind and field; the copy button; what a collect does with a mended row (14.5). | 2026-11-22 | "Not built of 14.4:" | 1122 | 7493
- `CheckLists` notice on an entity page/card can be two minutes behind a desk decision (noted limitation). | 2026-11-22 | "an entity's page and a string's card say when the entity" | 1122 | 7482

[1122] item 2, namesakes abroad (the 7 fixed by hand; remainders, none built)
- "St. Ives" (61286: five Cornish, two Huntingdonshire) and "San Marino" (61204: three Huntington, one Maretti) want decisions by record (doc 12 s14 step 3); notes left on the strings. | 2026-11-22 | "two of the seven are not one place: "St. Ives"" | 1122 | 7470
- An entity left with no string stays and is still offered by search ("Atlanta" Texas, "Evanston" Wyoming, "Shannon" Missouri, "Middleburg" Pa., "Middleburg (Fla.)", and "Charterhouse" the Somerset village): wanted "remove it, nothing uses it" on the entity page, or search to leave them out; LoC's form for their labels meanwhile. | 2026-11-22 | "an entity left with no string stays: "Atlanta"" | 1122 | 7474 (and 7558)
- "Same as" (and "Accept") on a search result takes no note; the reason is a second step. | 2026-11-22 | ""Same as" on a search result takes no note" | 1122 | 7479 (and 7557)
- A label offered when every string goes and the place meant has another name than the entity's (Decide screen). | 2026-11-22 | "Still not built: a" | 1122 | 7531 (first at 7520)
- Correcting a decided string (flow tried on "Charterhouse" 56520 to Godalming `place/rkauy8xk`): 5 findings, for the owner's word before building: nothing on a decided card says how a decision is changed; stay on the card when it was not opened from the queue; note on "Same as"; no way to remove the entity left behind; no way to raise a finding from a record. | 2026-11-22 | "The flow, a decided string found wrong and" | 1122 | 7550
- "Charterhouse" record D2225 is one for the cataloguers' list (place of publication is the school's name); Godalming rests on the assistant's knowledge only (Library Hub gave year, no place). | 2026-11-22 | "Library Hub has the Oxford copy" | 1122 | 7547
- First check "widened, not a third" (signals "likely wrong" / "for a look"; "Middleburg" a third signal wanting abbreviations read): agreed, then recounted (`reports/q-abroad3.txt`: 43 rows no signal; 11, 7 wrong) and the 7 mended by hand; screen change (Decide to open for an entity with no namesake at home) not built. (unsure whether still wanted) | 2026-11-22 | "*The import's namesakes abroad.* NOT BUILT." | 1122 | 7434

[1122] item 3
- Table of abbreviations: TGN as the general table (resolves 234 of 348 qualifiers); a small table beside it for cataloguers' forms TGN lacks (abbreviation, name, type, TGN id, source: AACR2 appendix B.14, credited and checked); two readings settled by type, a state before a nation's code. Not built. | 2026-11-22 | "*The table of abbreviations* (the owner: "it sounds" | 1122 | 7562

[WD]
- Count of entities whose class disagrees with the type of the records they hold (left from the built class item; goes with the legacy-classes item). | 2026-11-07 | "~~An entity's class is the field's, not the record's~~" | WD | 7579 (left at 7588)
- "From the sources" left for later: LUX's works that cite the entity as a count; a pull from the desk itself; a budget across a session. | 2026-11-08 | "~~From the sources, on demand~~" | WD | 7641 (left at 7653)
- LUX identifiers that no longer resolve: count them (a HEAD pass with the polite client, outside any run; sample: only 5 of 15 concepts resolved, compounds worst; 17,454 LUX ids imported) and decide: withdrawn as equivalents, or re-found by the PMC identifier LUX still carries; decision 15's shape. | 2026-11-08 | "An item of its own: count the" | WD | 7661
- Map, left for later: the entities list filtered to places on one map; the merge tray's map. | 2026-11-08 | "~~A map~~ (built 2026-11-08:" | WD | 7684 (left at 7692)
- Merge page: the published id as suggested survivor once publication is a recorded act (doc 12 s13 item 4). | 2026-11-08 | "~~A tray for merging across pages~~" | WD | 7706 (left at 7713)
- A part's parents on the desk (keywords:head / keywords:sub string shows its parent headings, linked) and the action "not a compound" (the `resplit-headings` pass for one heading); rest of finding 112 done. Also "Art, Baroque--Italy--ome" for the cataloguers' report. | 2026-11-07 | "A part's parents on the desk, and "not a compound"" | WD | 7719 (remainder at 7749)
- "Osterley Park" publisher vs subject: count publisher and corpauthor placeholders whose name is an aligned place entity's. | 2026-11-14 | ""Osterley Park" the publisher and "Osterley Park (Middlesex)"" | WD | 7753
- An entity's label when a string is accepted with its post town or county: the wider question stands (276 of 955 place entities of run vd2cg3 carry a comma); proposal: the record's label and first parents, the string kept as a variant; count first. | 2026-11-14 | "An entity's label when a string is accepted with" | WD | 7754
- Left to the desk and "Ask for help": which Donnington a saleroom's place of publication is (finding 122 built). | 2026-11-14 | "~~A record matched on a variant spelling listed ahead" | WD | 7755
- Finding 121 remainders: typed headings a run still writes ("Mainz (... : Landgerichtsbezirk)", "Iona (Scotland : Parish)", "Antrim (N.H. : Town)", "Cornwall (England : Duchy)"); the doc 16 scenario ("the authorities hold two, the project means one") to be written, its four pictures `docs/img/scenarios/two-records-one-source-*.png` taken. | 2026-11-14 | "~~Two headings of one source in one group~~" | WD | 7756
- Finding 120 remainders: regions the rules should place and do not ("Enfield, Middlesex", "Swindon, Wilts", "Ulverston, Lancashire"); strings whose right place is not among the candidates fetched ("Wilton, Salisbury", "Botley, Oxford", "Heaton, Bradford"); a doc 16 scenario "a village and its post town". | 2026-11-14 | "~~A place written with a nearby town after the comma~~" | WD | 7757
- Imported entity whose label and identifiers are of different things: build the audit as a project page (`reports/q-mislabel.txt`: 14 + 30 entities; the word test finds, too crude to act). "Look before merging" box built. | 2026-11-14 | "An imported entity whose label and identifiers are of" | WD | 7758
- A body that is part of another: design "part of" between entities (set by hand on the entity page, offered by the desk; Linked Art `member_of`; the export; LoC subordinate headings as a source). | 2026-11-14 | "A body that is part of another (2026-11-14, the" | WD | 7759
- Taking a merge back: "take this merge back" on the survivor's page; a merge should keep the loser's strings and identifiers as data; the doc 16 scenario "I merged what should not have been merged" waits on it. | 2026-11-15 | "Taking a merge back (2026-11-15, the owner's merge" | WD | 7760
- Decisions by record (occurrences): a design is attached, 9 sub-points (the occurrence as a thing in the store; a decision at two levels; a finding for the cataloguer as a project list with a URL template per source system; surviving the source's correction, measured by a round trip; the desk showing all records grouped; the record identifier = `stdno`, not promised to last, key on source system + identifier and re-match at collect; who works the list; rules may decide for a record; a count first: bare place names whose records' other places or publishers point to different countries). To design before any write stage. The findings page is part built (see 7490). | 2026-11-15 | "One spelling, more than one record, perhaps more than" | WD | 7761 to 7771
- A heading placed in a village the gazetteer's chain does not name ("Paxton House"): a rule for records that are not inhabited places or regions, or a string with one TGN record of the name; `reports/q-village.txt` 60 strings, 28 queued. To design. | 2026-11-14 | "A heading placed in a village the gazetteer's chain" | WD | 7772
- A place no loaded source holds ("Brockley", 52621): look at what the Wikidata extract leaves out and why (fuller extract or live lookup from the desk's search); the same place waiting twice ("Brockley", "Brockley (London)") to be offered to each other. | 2026-11-14 | "A place no loaded source holds (2026-11-14, the owner" | WD | 7773
- The cataloguer's bracket "[(Bookseller)]" read as nothing: count strings carrying "[(...)]", what they hold, and first groups whose description names another calling; manifest `Trades` (finding 109) the nearest thing. | 2026-11-14 | "What the cataloguer says a person is, read against" | WD | 7775
- "Ask for help" at the desk: a design is attached, 10 sub-points (When; Shape; The answer with closed-vocabulary `steps`; Doing it; Cost with a monthly ceiling in the manifest; Knowing it is right by replaying decided cards; A teaching mode; Cards kept as test cases: 9055, 61711, 9036, 27535, 112402; What is already there: `ClaudeDateInterpreter`; The owner's answers). Agreed in outline, not built as of this text; includes the assistant speaking unasked before a merge when the two entities' records differ in dates. | 2026-11-14 | ""Ask for help" at the desk: an LLM's advice on" | WD | 7776 to 7786
- Home page timeout remainders: per-source totals sum to 19,467,495, the table holds 19,419,848: one source's total is stale, find and refresh; look for other pages that scan `authority_records` whole; `vacuum` after a run is taken back and after a day of pulls. | 2026-11-14 | "The project's home page timed out (2026-11-14, the owner" | WD | 7787
- Identifier sets, not built: a lookup of the whole extract for a VIAF number no held record gives (wants an index on `data->'ids'`); a LUX identifier joins a set only once pulled. | 2026-11-13 | "~~What an identifier is, on the entity page, and" | WD | 7789
- The scenarios document (doc 16): one scenario written (holder pair); the list in doc 16 "Scenarios to write" (16 at the desk, 6 cleaning an entity, 3 putting something right); the holder pair's pictures stale, retake first. (Serving it at /help/scenarios is built, 7791.) | 2026-11-13 | "The scenarios document (doc 16, begun 2026-11-13 at the" | WD | 7792
- Twins that share a record: desk hint "in the same records as this string" on a card or search result, saying which action it points at; a hint, not a rule (finding 104). | 2026-11-05 | "Twins that share a record (2026-11-05: "Lawrence" in" | WD | 7793
- Strings still without a record after the re-collect: keywords:head 73, corpauthor 25, place 22, keywords:sub 12, to look at (and the 42 unexplained publisher strings). | 2026-11-14 | "~~The publisher strings without a record behind them~~" | WD | 7794
- Behind "Accept together", two reconciler items: LoC's courtesy heading "Surname, Mr. (Forename)" read as "Surname, Forename" (size S); and, to measure first, a join for an undated string whose two sources each hold one exact record with compatible dates. | 2026-10-26 | "Behind it, two reconciler items: LoC's courtesy heading" | WD | 7818
- ArchivesSpace instances as a manifest list (name and host; NLS as "nls"); not before the desk shows how often an archive's agent is the answer. | 2026-10-26 / 2026-11-07 | "The manifest list of ArchivesSpace instances stays open below" | WD | 7822
- From the 500 re-decided (run utt9xm): the jobs step wants "re-decide strings decided before run X"; (a) a housekeeping job to relabel a provisional entity from its strings' current reading ("Mary's Church"); (b) a retype job for legacy Person entities that are plainly bodies ("Chiswick Auctions", "Castle Howard"); (c) the corpauthor string "(Firm)": a skip rule or the desk; (d) an exact ULAN record queued beside an LCSH lookalike at 0.85: the desk first; "Messrs Langford" to check on its entity page. | 2026-10-26 | "~~The 88 strings queued on 2026-10-18 and never re-decided~~" | WD | 7840
- The first desk session: each shortfall becomes a desk item; doc 13 (user guide, 2026-10-18) to be revised after it. (unsure: many desk sessions are logged since) | n.d. | "The first desk session (section 0, Commands on return," | WD | 7855
- Step 3, jobs: runs, loads and indexes pages, progress, undo, a schedule, the counters list; the shadow comparison table; the audit as a review list; per-context redo as a job. | 2026-10-19/20 | "Step 3, jobs: runs, loads and indexes pages" | WD | 7858
- Step 4, projects and the pipeline runner (doc 14 s4): sources and uploaded dumps, the profile job, contexts namespaced by source, role routing, mapping tables as overrides, the brief's tables as credited overrides. | 2026-10-19 | "Step 4, projects and the pipeline runner, as extended" | WD | 7861
- Steps 5 to 7: reports outward (audit findings for Getty and LoC), the trainer moving in, pictures (coverage by context, the equivalents graph, places on a map). | n.d. | "Steps 5 to 7: reports outward (the audit's findings" | WD | 7864
- Compounds: the export as coordinated concepts (doc 10 7.5 item 2) and the desk showing a part's parents (list tag and page parts built 2026-11-07). | 2026-10-20 | "Compounds: export as coordinated concepts (doc 10 7.5" | WD | 7867
- Keying workbench users by GitHub id (`github:<id>`, `local:<name>`), with the first user besides the owner. | 2026-10-21 | "Keying workbench users by GitHub id (`github:<id>`, the" | WD | 7876
- Legacy data for the desk: entities whose class disagrees with their label ("Crimean War", "Americans", "Archaeology" as Place); legacy duplicate places (two "Washington", two "Sheffield": place/c4c4mbm7 and place/djtugwgt, two "Evanston"); decision 17's three ("Clayton", "Lincoln", "Stratford"). | 2026-10-24 | "Legacy data for the desk: entities whose class disagrees" | WD | 7878

[REC]
- A place's former names as matchable names: a project (manifest) setting, to design with the manifest; count first. (Per-entity "set aside" a name built 2026-11-15, schema 12.) | 2026-11-15 | "A store match on a historical name the entity" | REC | 7887
- Publisher hint, still to do: (a) the Wikidata index keeps no headquarters (P159) or country for a body: keep them at the next load, or pull; a table entry carries one place (Yale University Press absent); the hint as the default of a decision for a group of records (s14 step 3) and as evidence to the reconciler; the general form (any field about another) waits for a second case. `Tables/publisher-places.json` is a skeleton of seven. | 2026-11-15 | "What a record's other fields say about a string" | REC | 7905 (still to do at 7925)
- Checks page (first check), still to do: an entity whose identifiers were all removed still says "aligned"; a home place with no Wikidata item found through its TGN id has no count, so most of the list cannot be ranked; only imported Wikidata links of places are checked; a pull of every untellable row's item at once; a suggested label as part of the check. (unsure: Mend offering the project's other entities of the name plus a box for any identifier, "Raleigh": said not built here, but 7959 lists "places not at home, a search of the project's places" as built the same evening.) | 2026-11-15 | "The audit of the old import's Wikidata links for" | REC | 7931 (all on 7939)
- AI assistant on the checks page: worked example "Wimborne Minster" (`place/wxc544fj`; answer shape: verdict, how sure, evidence, what each identifier is, ticks proposed for Mend, what was not checked; reads only, kept as a note when accepted). To design with "Ask for help". Not built. | 2026-11-15 | "The assistant on the checks page, a worked example" | REC | 7940
- Checks list: the Decide screen to lead with the likelier outcome (keep and relabel vs Mend); the evening's decisions as a labelled set for the assistant, counted before any default. Not counted. | 2026-11-15 | "What an evening on the checks list showed (the" | REC | 7951
- A check of its own, "a bare label that would be taken for somewhere else" (Bostons, Californias) across the store; today only a suggestion on the Decide screen. | 2026-11-17 | "The label of a place, the owner's ruling (2026-11-17):" | REC | 7969 (open part 7976)
- A project begun from the catalogue alone: same export, a second dataset with no import, reconciled from nothing and worked at the desk. Not begun; needs nothing built. | 2026-11-17 | "A project begun from the catalogue alone (the owner," | REC | 7978
- Decide screen: one "other place" a pass (Charterhouse takes two); the chains drawing wanted at the desk and for compound subject headings, not built; two project entities for one place ("Harmondsworth", "Ely" twice) found by no check (as of 11-17; the duplicates check came 11-20). | 2026-11-17 | "What the assistant's pass down the last 21 rows" | REC | 7985 (open part 7996)
- A house or building under a town's entity ("Wallington (Northumberland)", "Charterhouse ... : Building"): what such a heading is, which class, whether the project wants entities for houses, where the identifier comes from; to take up with the reading of subject headings; both left on the checks list with notes. | 2026-11-17 | "A house or a building under a town's entity" | REC | 8001
- "Athens" (32959): a decision for a publisher's records, pressed on the group (doc 12 s14 step 3); skipped. | 2026-11-19 | ""Athens" (32959), 13 records: three of the University" | REC | 8014
- (unsure) "Heaton, Bradford": candidates ruled out should fold; say that the indexes were searched and have none. The "built the same day" list at 8030 covers the non-leading candidate and the empty search, not the fold. | 2026-11-19 | ""Heaton, Bradford" (28561): the first candidate, lit" | REC | 8023
- Survey of the queue (3,764 queued, run ykb9jd; `reports/q-survey1/2/3`): to be run again after each reconcile. Not built from it:
  - the desk to offer the heaviest strings first | 2026-11-19 | "The queue is in no order of weight." | REC | 8072
  - (unsure) "Pre" as a head, 193 records: a split fault to find and count | "Pre" as the head of a subject heading, 193 records" | 8077
  - a date tolerance where one end agrees and the name is unique (150 "every candidate ruled out"); "op 1785" read as a birth | ""Every candidate ruled out" (150) is one cause:" | 8096
  - under the threshold (345): a qualifier written another way; a form subdivision left on a dated name ("...1833-1898-Exhibitions"); surname-kind wrong matches | "Under the threshold (345): the right record, marked" | 8101
  - dates in brackets not read ("Munro, George [1805 or 1806-1883]"); "United Kingdom" between TGN's and LoC's Great Britain; "Ophelia" offered places | "Namesakes: for firms, as above; for people, the" | 8107
  - the works a heading was made from, to count as evidence for a rule | "More than half the queue (56.6%) is namesakes" | 8062
  - the two tests as evidence on the card, not acceptances: bodies first in a body's field (rights some 120 cards); a candidate the record's date speaks against marked and folded (shortens some 580, decides about 60). Not built. | "The survey, step 3: the two tests counted, 2026-11-19" | 8132 (8152 to 8155)
  - entities classed Person in publisher (345) and corpauthor (154), many firms ("Hurcombs", "Bearne's", "Sedelmeyer"): class to mend; the publisher "Boethius" accepted by vote as the philosopher | "Among strings already decided, those standing" | 8140
- AI help on sets: 5 placements (single-candidate 1,092 and under-threshold 345 as a list with verdicts; namesake people 886 by citations; the whole-queue survey; drafting the cataloguers' list; per item where singular) and a decision method "suggested"; the set defined by the workbench's own evidence (100 publishers with a longer form decided; fuller names). Not built; the design to put to the owner with the "suggested" method. | 2026-11-19 | "Where AI help belongs (the owner's question: "this might" | REC | 8120 and 8328
- From the first trial (`reports/trial-publishers-2026-11-19.md`): a verdict must read the heading's own record, not its label; the project's own neighbours are not offered ("Blackwell" = group/zxx9fbtr; "Jupiter Books" under "Jupiter"); the right body not among the candidates ("Pindar", "Artemis", "Drew": four not in the index: Richard Drew Publishing, Pindar Press, Kala Press, HENI); the trial query's "just below" is not the desk's order; "Bayford" unmarked; "Legenda" heading not settled. | 2026-11-19 | "A trial of help on a set, 2026-11-19 (the owner's" | REC | 8156 (8173 to 8185)
- Fuller-names hint (`FullerNamesAsync`): whether to put it into the rules' own candidates is a later question. | 2026-11-19 | "BUILT 2026-11-19 as a hint on the card and not" | REC | 8192
- Desk as a user, 2026-11-20, left: "Albertina", "Mostyn", "Colnaghi and Co" (by the successor ruling); skipped "Research Publications"; not opened: "Winstanley & Co" twice, "Consumption", "Windsor Castle", "Walterstone", "Washington"; stopped at "Kingston" (49530). | 2026-11-20 | "The desk as a user, 2026-11-20 (the assistant as" | REC | 8217 (8224) and 8298
- Mends not seen in the browser: the settle notice's one button; "why it waits" for a placeholder at the top; a merged placeholder's row; the shared reason said once; the going-on to placeholders that were candidates; the duplicates check's four parts; neither "one thing"/"two things" button pressed. | 2026-11-20 | "MENDED the same day (the owner: "Yes do all" | REC | 8246, 8274, 8282, 8290, 8321
- Duplicates check (/p/pmc/checks?check=duplicates, 147 pairs), wanted next: "one succeeded the other" as a third thing to say of a pair; pairs it does not find (the Louvre as a body and as a person "Paris, France. Musée du Louvre"; "Thomas Winstanley & Co." and "Winstanley"); the 85 "to look at" want the succession of bodies, fuller identifiers on the import's thin entities ("Leeds", "Derby": VIAF and LUX only), and a body's dates and place. | 2026-11-20 | "BUILT 2026-11-20, the second check, "entities that may be" | REC | 8253 (8264 to 8273, 8291)
- "Middleburg (Fla.)" holds a 1964 sporting-paintings exhibition, to look at; a count wanted: American places the import aligned with no state in the string. | 2026-11-20 | "the project's "Middleburg" (`place/mustp7pf`) is on Wikidata's" | REC | 8314
- A new check: a body whose records' places disagree with its heading's place; entities found misaligned: Penguin Books (LoC's New Zealand firm, 202 + 16 records), Jonathan Cape ("& Harrison Smith", New York), John Donald, Pilgrim Press of Derby (Auckland), Olympia Press (Frankfurt). | 2026-11-19 | "A second trial on that set, 2026-11-19 (the owner:" | REC | 8335 (8341 to 8345)
- Succession of bodies, not built: 10 sub-points under the ruling (align to the body of the record's time: "Alfa", "Trubner", "Vista", "Albertina" 2022, "Mostyn" 2018 want the other body's record; count entities whose strings' records span a change of name ("Rupert Hart-Davis" / "Hart-Davis MacGibbon"); hold the relation, from LoC's earlier/later forms and Wikidata "replaces"/"replaced by" (check whether the loaders keep them) and by hand; find how Linked Art says it, upstream first; the desk showing a candidate's dates and earlier/later forms; the workbench reading the line (entity page, list, search, hints, a check for the wrong one of a line); the line drawn earliest first like the place chain; count bodies with several LoC headings and one Wikidata item (the store refuses a shared identifier); the export writing place-within-place and successor). | 2026-11-19 | "RULED by the owner, 2026-11-19: "Predecessor and successor firms" | REC | 8347 to 8389
- Cataloguers' list: a verdict's third outcome, "the record wants fixing"; evidence not yet listed anywhere: "Harmonsworth", "Conwyn", "[London}"; short publishers ("Yale", "Arno", "Cape"); "Musée des Beaux-Arts" at Rouen, Nantes, Calais; "Ikon" at Bristol; "Allen & Unwin" 1892 (record D1925, perhaps a typo for 1982). | 2026-11-19 | "The owner (2026-11-19): "This is also gathering evidence" | REC | 8390 and 8409
- From the marks on the second trial, not built: a candidate or hint to say how many OTHER records of the project stand on it; "Penguin": mend the misaligned entity first; "Viking" wants decisions by record. | 2026-11-19 | "The owner's marks on the second trial, the first" | REC | 8398 (8402 to 8408)
- Sleuthing trial (4 of 8 found; the record's ISBN is the best key): the help wants a catalogue it can ask (Library Hub, the British Library, WorldCat); which may be asked by a program and on what terms, to find out and credit, before a web search. | 2026-11-19 | "A trial of the sleuthing, 2026-11-19 (the assistant, one" | REC | 8415 (8426 to 8429)

### B. WAITING FOR THE OWNER

- The five points "TO PUT TO THE OWNER (rules and design, not built)" (which twelve a card keeps; borrowed coordinates; street addresses; thin entities check; the two merges), as listed in A. | n.d. | "TO PUT TO THE OWNER (rules and design, not built):" | LOG | 7380
- The third check's rows (/p/pmc/checks?check=notnames, 23 entities) "are the owner's to press" (he was at it 2026-11-22; completion not stated). (unsure) | 2026-11-22 | "The rows" | 1122 | 7418
- "Middleburg" (65975, The Sporting Gallery, 1964) put on Middleburg (Va.) by the assistant's own knowledge: for the owner to check. | 2026-11-22 | ""Middleburg" (65975, The Sporting Gallery, 1964: at Middleburg" | 1122 | 7465
- The correcting-a-decided-string flow (5 points): "for the owner's word before anything is built". | 2026-11-22 | "The flow, a decided string found wrong and" | 1122 | 7550
- "Privately printed" (about 30 records): not settled. | 2026-11-22 | ""Privately printed" (about 30) not settled." | 1122 | 7413
- "Northampton" (confirmed by hand with a diocese and an archdeaconry among its identifiers): the owner's to mend on its entity page. | 2026-11-13 | "~~Records of another class in a place's group~~" | WD | 7752
- Whether a house that publishes is the place or a body of its name: the owner's judgement. | 2026-11-14 | "And whether a house that publishes is the place" | WD | 7753
- Place-entity labels carrying the string's post town or county: "the owner's taste to say". | 2026-11-14 | "An entity's label when a string is accepted with" | WD | 7754
- The import's wrong alignments "for the owner's desk": "Alice Austen" (Anne Seymour Damer), "Mark Bradford" (Richard Avedon), "Sybil Andrews" (Cyril Power), "Rodrigo Moynihan" (Elinor Bellingham-Smith), "Farington" (Warrington), "Newport" (Gwent), "Casa Garriga Nogués" (Fundación Mapfre), and nine with one stray identifier ("Cathédrale de Chartres", "Peter Coxe, Burrell, and Foster", "Treviso (Italy : Province)", "Emerald", "Rossini, Pietro", "John Hardman & Co.", "Glyptothek München", "Appledore", "Walthamstow"). | 2026-11-14 | "the rest are the import's wrong alignments, for the" | WD | 7758
- A historical-name store match: "for the owner to rule on"; he said it depends on the material, so a manifest setting to design. The closing "To agree with the owner before building" predates the set-aside build. | 2026-11-15 | "A store match on a historical name the entity" | REC | 7887
- Where publisher-place knowledge comes from, (a)/(b)/(c) "to choose among with the owner": answered ("do 1 and 2 and 3", a skeleton for 3); the still-to-do stays open (A). | 2026-11-15 | "What a record's other fields say about a string" | REC | 7905
- Whether published place labels are spelled out ("Birmingham, Alabama") or LoC's form ("Birmingham (Ala.)"): a ruling for the whole set (partly answered by the 2026-11-17 ruling on bare names). | 2026-11-15 | "whether published labels should be spelled out" | REC | 7939
- An entity whose identifiers were all removed still says "aligned": "to rule: back to provisional?" | 2026-11-15 | "Still to do: an entity whose identifiers were all" | REC | 7939
- Yale and the publishers' table: "for the owner's word, the table to name the body as well as the place". | 2026-11-19 | ""Yale" given W. & M. Yale: "a bad mistake" | REC | 8180
- "Benedikt Taschen" and "Taschen (Firm)": one thing, the firm the survivor? | 2026-11-19 | ""Benedikt Taschen" and "Taschen (Firm)": one thing, taken" | REC | 8183
- `reports/trial-publishers-2026-11-19.md`: 48 of 49 marked, "Bayford" blank. `reports/trial2-longer-forms-2026-11-19.md`: marked "the first 49 ... half way" of 100; the rest not said to be marked. | 2026-11-19 | "The owner's marks on the second trial, the first" | REC | 8166, 8398
- The design of help on sets with the "suggested" method: to put to the owner. | 2026-11-19 | "Not built; the design to" | REC | 8333
- The Wikidata item shared by two entities of a line of bodies (LoC splits, Wikidata does not): to settle when the succession is designed; count first. | 2026-11-19 | "a wrinkle to settle when designed (the assistant's):" | REC | 8381
- The owner's question on pictures (a map, or containment drawn): the assistant's view "is in the day's log" (2026-11-17); no ruling recorded here. | 2026-11-17 | "The owner's question on pictures (a map, or containment" | REC | 8000

### C. DECISIONS AND STANDING RULES

- 2026-11-22: a decision "this is not a name", method `not-a-name`, no entity; two reasons (nothing is known / the record wants fixing, which raises a finding per record); manifest `notNames` ("s.n.", "s.l.", "publisher not identified", "place of publication not identified"; case, spacing, brackets ignored) so a reconcile makes no entity of them. (7402, 7485)
- 2026-11-22: count with the listing's own condition (160 listed where 25 were counted); a page's fixed text names nothing of one project. (7421 to 7425)
- 2026-11-22: say at the start of a drive that the browser's sign-in is `claude`, and when it ends (the owner's actions stood under `claude`). (7502 to 7504)
- 2026-11-22: the 7 namesakes abroad mended by hand at the desk; by hand was right, no screen reworked. (7461 to 7469)
- 2026-11-22: tick boxes on index-search results: one place under as many identifiers as are ticked; a ticked record already held by a project entity sends the strings to that entity; an unreadable source answer is a failed pull, said on the page. (7526, 7538, 7544)
- 2026-11-07: an entity's class is the field's, not the record's; class control on the entity page; a merge across classes offers the class. (7579)
- 2026-11-07: a person's merge settles the loser's queued and minted strings onto the survivor (method `human`, "same-as-by-merge"); `settle-merged [--apply]`. (7590)
- 2026-11-07: the person outranks a veto ("accept anyway", recorded as human). (7603)
- 2026-11-14: a placeholder is a run's: a hand class change or merge of it is lost when the run is taken back; join by deciding the string at the desk ("Same as"). (7753)
- 2026-11-08: sources pulled on demand only, never on page load or in a run; cached under `pulled`; one identifying User-Agent, 20-second timeout, no retry; a LUX self-echo is marked and is not a second witness ("beware of our data-pollution problem"). (7641 to 7676)
- 2026-11-08: pictures: the Commons file name, licence and author kept, never the bytes; a thumbnail never shown without its attribution; the desk text by default, "show pictures" a toggle. (7677 to 7683)
- 2026-11-08: the entity store is becoming the local authority librarians and archivists correct MARC and CALM records against. (7664)
- 2026-11-08: every hand change writes a note with before and after (notes as the audit log). (7699)
- 2026-11-08: an identifier another entity of the project holds is refused, naming the holder. (7715)
- 2026-11-07: finding 112: "--" before a lower-case letter is a hyphen; rule (b) for hyphenated names; `resplit-headings`, `cleanup-parts --apply` (run jsf3ur). (7737 to 7748)
- 2026-11-13/14: finding 118 (a record of another class joins a place's group only when its own name is the string's and its heading has no type word); 119; 120 (nearby town within twenty kilometres places a candidate, `ScoreWithNearbyAsync`); 121 (one record of a source stays with a holder); 122 (order among equals only; demoting variants would be wrong); 123 (a bare name's home group stands only if it bears the name, is the only live group at home, and no group abroad has more than 1.5 times its sitelinks). (7752 to 7774)
- 2026-11-15: decisions by record are required, not an edge (the owner): the string's decision is the default, an occurrence may carry its own; the process must survive corrections to the source. Until built: decide for the majority and note the exception on the string. (7761, 7771)
- 2026-11-15: a record's identifier (Heritage `stdno`) is unique within one export and not promised to last ("we have to assume this is the norm"); a record is named by source system and identifier together; the manifest describes each system (name, identifier, URL template). (7767)
- 2026-11-15: the cataloguers' list is a persistent list of the project, not a report run now and then. (7764)
- 2026-11-15: rules may decide for a record "if we are confident that they will work. As long as someone can check what's happened"; PMC's particulars must not dictate the design. (7769)
- 2026-11-14: Ask for help: the key only from the environment as `ANTHROPIC_API_KEY`, never in the repository or the chat; catalogue records may be sent to the API; web search off by default, allowed by the reviewer once or for the session; the model proposes and a person confirms; catalogue strings and pulled text are data, never instructions; the decision's method stays human. (7778, 7780, 7786)
- 2026-11-14: the home page sums `authority_sources.records` instead of scanning; `Align vacuum` exists. (7787)
- 2026-11-13: a context has `Label` and `About` in the manifest; the pages say the label. (7788)
- 2026-11-13: after any change to the desk's or entity page's markup, retake the doc 16 scenario pictures that show the changed part. (7792)
- 2026-11-05: the reconciler keeps twins apart on purpose (finding 104); hints are the desk's, not rules. (7793)
- 2026-10-26: one export at a time is the intended use of `collect-examples` (a later collection overwrites shared records' rows). (7835 to 7838)
- 2026-11-15: whether a place's former names are matchable is a project (manifest) setting, not a rule of the library; a name under ALSO can be set aside per entity and a pull does not bring it back; a person's decision is not redone by a run. (7894 to 7903)
- 2026-11-15: publisher-place knowledge acts as a hint at the desk and decides nothing; a shipped table states its provenance, additions by pull request. (7919 to 7924)
- 2026-11-15: faults in the project's own entities go on the Checks page (/p/<project>/checks), apart from the cataloguers' list (faults in source records) and from faults in external authorities. (7932 to 7939)
- 2026-11-17: the assistant drives the workbench as `claude` (a reviewer on the Members page), never as the owner; reports less as kinds repeat; mends small things, brings rules and design to the owner; the two Chromes share one sign-in cookie. (7962)
- 2026-11-17: place labels (the owner): the bare name is for the place the name is taken for, at home or abroad; a qualifier for any other of the name; LoC's heading suggested where a better-known namesake exists (`BestKnownNamesakeAsync`). (7969)
- 2026-11-19: survey before building card by card: the count that comes before a rule, for the whole queue; "one candidate from one source" is not safe to confirm in bulk; the queue waits on judgement with the record in view, not on a missing rule. (8033, 8088, 8152)
- 2026-11-19: "take the body" is not a rule (wrong four times in ten); the fuller-names and longer-forms hints are hints with caveats, not rules. (8160, 8192, 8196)
- 2026-11-20: one button for one act: no several buttons that do the same thing on a card; "a rule for every card from here on". The head-of-card agreement speaks only for the top candidate, and stands aside where a lower candidate bears the string as written. (8216, 8248)
- 2026-11-20: the duplicates check merges nothing; "Two things" notes each as not the other; they are not expected to be mostly the same. (8257, 8284)
- 2026-11-19: predecessor and successor bodies (the owner): align to the body of the record's own time, as LoC or Wikidata record it; two headings outside means two entities here, with the succession held as data and written out; the same for a body that only changed its name (Albertina, MOSTYN). The place's chain and the body's line are both part of what the project publishes. (8347 to 8389)
- 2026-11-19: the fuller-names "& Co" form DROPPED. (8411)
- Throughout: count first, before a rule or a build.

### D. COUNT AND HEADINGS

- Struck through (done), top level: about 37, all under "Workbench and desk" (18 at 7575 to 7718; 9 among 7752 to 7794; 10 at 7795 to 7854). About ten of them carry a "left" remainder, listed in A.
- Not struck, top level: about 22 under "Workbench and desk" (one of them built, "The scenarios served", 7791) and about 16 under "Reconciler" (none struck; most are long dated logs with BUILT/MENDED parts inside, and the last, from 8156, runs on to the chunk's end at 8429, so the Reconciler list may continue in chunk 10). In the 2026-11-22 section, 3 numbered items: 1 built with remainders, 2 settled by hand with remainders, 3 not built.
- Headings in this chunk, in order:
  1. (no heading: the tail of a day log from the previous chunk, 7362 to 7395)
  2. "**The work of 2026-11-22, in full** (moved from the resume point at day end; the numbering is the day's)" (7397)
  3. "**Agreed by the owner on 2026-11-22, being built**" (7399), items 1 to 3
  4. "**Workbench and desk** (doc 12 sections 5 to 8 and 11)" (7573)
  5. "**Reconciler** (doc 10 sections 7 and 7.6)" (7885)
- The section 7 heading "Open items, by area" is not itself in this chunk.

## Part 10: lines 8430 to 8905

Holds: old section 7: reconciler (end), store, sources, parsers, exports, housekeeping.

Source: C:\git\tomcrane\linked-art-net\reports\plan-tidy\chunk10.md, read whole. Original line = chunk line + 8428 (chunk line 2 = 8430, last line 477 = 8905). "First words" are verbatim.

The first 23 items (8430 to 8749) sit under an area heading that begins before this chunk and is not shown; by content it is the reconciliation/desk area. Marked "(area: above chunk)".

### A. OPEN ITEMS

(area: above chunk)
- 8430 | 2026-11-19 | "A count for a new check, 2026-11-19 (read-only;" | Checks-page check "a body aligned to a namesake elsewhere": 334 bodies whose LoC heading carries a place, 93 with no agreeing record place, 434 records (`reports/q-check-bodyplace.sql` and `.txt`). List likely wrong where the heading's place is abroad and every record at home; city names in two languages wanted first. Does not catch a wrong heading with no place in it (Jonathan Cape, LoC nr2002017924). Not built; for the owner's word (see B).
- 8445 (same item) | 2026-11-19 | "How the owner checks a verdict (2026-11-19, "a common" | A list of verdicts, when built, wants on each row: a link straight to the string at the desk; all the string's records reachable (not three); what was looked up outside and where found, as a citation. Not built.
- 8451 (same item) | 2026-11-19 | "And what the owner searches the web for is" | Beside each record on a publisher's card, a link that searches for its title outside (union catalogue or web: to choose with the owner, and credit); for help on a set, look up the title in a catalogue giving the publisher's full name and place. Not built; for the owner's word (see B).
- 8455 | 2026-11-19 | "Evidence the desk now shows that no rule reads" | Count each in "that survey" before anything is made of it: LoC's citations (heading "made from" a work whose title is the record's; "Robbins, David (editor)"), the publisher's place for a place of publication (Athens), the inhabited place against the province of its name in imprints (Pisa).
- 8460 | 2026-11-19 | "Decisions for a publisher's records at the desk, doc" | Doc 12 section 14 step 3: the next large thing, ahead of step 2 and after the survey; a session of its own. First slice: on a group of the desk's "In the records", "decide for these records", stored as record decisions, the string's own decision left for the rest. Not built.
- 8465 | no date | "At the desk, not built: candidates that were ruled" | Fold ruled-out candidates into one line ("4 ruled out", opened on asking; "Heaton, Bradford"); the candidate a LoC citation speaks for stands first on the card. (unsure: commit 10aa8f1 concerns the order of candidates; the text says not built.)
- 8468 | 2026-11-19 | "A search box for the project, in the header" | One box in the project's part of the navigation, one results page in sections with counts (strings as the records write them with a link to the card, entities, records by title or number); not the authority indexes; no box outside a project; "/" to reach it; a query that is exactly one string goes to its card. Proposal put to the owner; not built (see B).
- 8477 | no date | "A second check for the page: a place entity" | Check: a place entity aligned to an item that is not a place (Wimborne Minster's "church"), from Wikidata `instanceOf` against the classes of places, else the description's first noun. Count first. Not built.
- 8481 | counted 2026-11-15 | "The project's "Glasgow" (`place/k5nzg3aj`) is aligned to Glasgow, Kentucky" | One look over the old import's Wikidata alignments of bare place names (with finding 119's "aligned elsewhere" places): of 956 imported places with a Wikidata item, 166 are bare names with an item abroad, about forty wrong on their face (`reports/q-import-us.txt`, `q-import-us.sql`). To mend: a workbench audit list of imported places whose item is abroad with a home namesake of more sitelinks, the records' publishers beside each, one action to move the entity to the namesake; the entries are also findings for the cataloguers' list. Importing the dump again would not mend it. Not built.
- 8500 | 2026-11-15 | "Stored evidence keeps only so many vetoed candidates, so" | Make `q-diff124c.sql` (2026-11-15 scratchpad: candidates that stood in the last run and not in this) an Align command `diff-runs --stood` when next needed.
- 8505 | 2026-10-20, again 2026-10-26 | "Place drift between runs (2026-10-20, seen again 2026-10-26): the" | The same strings move between runs ("Stratford" / "Stratford, Va.", the two Jamestowns in awn284); undo and redo not idempotent on the store side. Look at it with the store-stage work.
- 8560 (inside struck finding 117) | 2026-11-08 | "US state abbreviations in a qualifier" | Finding 117 is built; the further use, the same states table letting a LoC-placed desk candidate borrow the coordinates of the TGN candidate whose parents name the state ("Hamden (Conn.)" on the map), is not said to be built. (unsure)
- 8573 | 2026-11-07/08 | "The placement join missing LoC's English form against TGN's" | To measure: count the queued place-field and keywords strings whose top tie holds a LoC heading and a TGN record whose chain contains the heading's parenthetical ("Crete (Greece)"/Kríti, "Picardy (France)"/Picardie, "Cumberland (England)", "Cambridge (Mass.)"), before any change to the join. The St/Saint sibling is closed (it was finding 113, built 2026-11-08).
- 8615 | 2026-11-06 | "Two project entities of one name tie (v6gjx5: "New" | Partly built: the store-side pass `align-through-wikidata [--dataset]` was built 2026-11-06 (ThroughWikidataTests). Left: (1) the rule that for a place a bare name, or a qualifier that is no level word, means the inhabited place (persons stay the desk's), and the different-classes case decided by the heading's own class (counted on jr8hf5: 4 of different classes, 108 of the same class); (2) the next reconcile to measure the pass on the 104 strings ("plan command 4"); (3) the keywords:head review pages with store cards still to read; (4) the corpauthor string "Birmingham (England)" cut at its full stop from "Birmingham (England). City Council.", to look at with the collector at the next export. (unsure whether (2) was measured.)
- 8725 | counted 2026-11-08 | "A queued string's placeholder takes the context's first class" | The placeholder's class should follow the reading where plain (a placing qualifier means a place); change to MintAsync not built. The asked-for count (placing qualifier, concept placeholder) is not given; what is counted is placeholders by context and class: all 106 keywords:sub placeholders are Type though the strings are places; publisher ones Person four in five (602 Person, 149 Group); "Ackermann" in corpauthor a Person.
- 8734 | 2026-10-20 | "The remote sources (3b), LUX self-echo first (doc 10" | Remote sources, LUX self-echo first (doc 10 section 8); also what a place shadow needs (the 2024 places carry VIAF, Wikidata and LUX ids, never TGN).
- 8736 | 2026-10-19 | "The 2024 shadow again: a shadow sample after the" | A shadow sample after the stricter date agreement, and a human sample through the desk; the shadow's eight 2024 disagreements are in the log.
- 8738 | 2026-10-24 | "Outvoted rivals for people and bodies on name alone" | Only after a shadow against the 2024 alignment says what it would do to them (built for places, owner's decision 2026-10-20).
- 8740 | 2026-10-24 | "Finding 75's veto could still fall on a record" | The veto can fall on a record dated only by finding 88 when a sibling of the same source agrees on its heading's own dates ("Charlton, Alan, 1948", Clatworthy, Richards; bp8unt). Noted, not built.
- 8743 | 2026-10-26 | ""Colours (Great Britain)" and "Humber (England)", queued since finding" | Whether a nation qualifier on an idea is a placement or a national body's qualifier: the desk's reading first.
- 8745 | 2026-10-20 | "The `decisions` printer shows three groups of three members;" | Order tied groups with the context's home source first, or always print the home record.
- 8747 | 2026-10-20 | "Hyphen and space in keys (finding 8, 2026-10-20): `StringKey.Normalise`" | `StringKey.Normalise` with hyphens as spaces and a full reload of every source; waits for the next full reload.

**Store** (doc 11)
- 8759 | 2026-10-26 | "Store-stage speed: 1,012 s of a 33-minute run on" | Plan the entity side on the real store as the authority side was (738 s of 19 min on 2026-10-19).
- 8761 | 2026-10-19 | "Npgsql's infinity conversion off (year 1 became -infinity; LoC" | Turn Npgsql's infinity conversion off (LoC n82239358).
- 8762 | 2026-10-19 | "A run that dies marked interrupted at the next" | Mark a dead run interrupted at the next start, not "running or interrupted".
- 8763 | constraint 2026-10-20 | "Per-context redo (`redo --context place [--method minted]`): invalidate the" | Per-context redo as a job on the runs page. Constraint: equivalents carry the run id, not the decision id; either give them a decision id (schema change) or measure the redo with the store hidden.

**Sources and indexes** (doc 11 section 8)
- 8771 | 2026-10-24 | "The Wikidata index's next uses (doc 11 8.11; the" | Left: (c) the crosswalk, two candidates of different sources linked from one Wikidata item are one entity (18,220 items carry TGN and LoC, 67,069 ULAN and LoC); (d) Wikidata labels as variants only, never a heading match; the LoC loader to learn finding 88's step so a reload keeps the dates; the extract is not yet among the manifest's sources. (a) and (b) are done.
- 8777 | 2026-10-23 | "The wider Wikidata, for the entities no authority has" | In order: (1) measure fifty minted and fifty queued persauthorfull names against `wbsearchentities`; (2) a remote source for the residue, rate-limited, cached into `authority_records` as `wikidata` (`reconcile --remote wikidata`), a name-only item accepted for a person only with agreeing dates, for a place as a prominence tie-break; (3) a Wikidata search on the desk. Widening the extract to every human is not first.
- 8784 | 2026-10-19, 2026-10-26 | "Audit: entities against their LoC records as well as" | Audit entities against LoC as well as ULAN; report ULAN's 1,552 person-typed corporate bodies, stale LUX ids, and ULAN "Knight, Laura" carrying the label "Orovida".

**Parsers** (doc 10 section 6; docs 03 and 06)
- 8790 | 2026-11-15 | "The agent parser, to come back to (the owner," | A first version exists (2026-10-17, log item 31), none of it on `main` or deployed. Left: the class hint in three strengths and the reconciler's shape (`StringReading`) on `GET /v1/agent`, POST and batch, a profile by name, capture, a mention on the site's API page; playground `/agents`: a link to the raw API answer, a samples page, real PMC strings; corpus `corpus/agents` (60 entries): seed from the store's decided strings (a person's decisions first), a schema and `promote` for an agent entry, a corpus browser page; then release. The owner also said "a service for that as well".
- 8813 | go 2026-10-22 | "The Agent parser as a first-class output (the owner's" | The original item (endpoint, playground, corpus; size S each). Its "Not started" is wrong per 8790, which supersedes it; carry 8790 only.
- 8822 | 2026-10-20 to 2026-10-26 | "Agent parser gaps from the runs: "The Hunterian" and" | Gaps: "The Hunterian", "Hunting Art prizes" read as Person; "Mainz/Rhein"; "S. W. [(Simon Wilson)] (editor)"; "Trent)"; a trailing semicolon; "Royal Collection (London)" against "(Great Britain)"; the corpauthor rule dropping a parenthetical ("Boughton House (England)"); "L (colonnade)"; "Portugal-Lisbon" / "England-Coventry"; "Vt." resolving to the Holy See (harmless since finding 98).
- 8832 | no date | "Dates parser leftovers (Phase 2): `interpret` over the server's" | `interpret` over the server's capture file once the API key is in the server's `.env`; benchmarks and the perf doc; `during: Period` with PeriodO URIs; PeriodO narrowing as profile settings; multilingual coverage; the `EmitInnerBounds` polish.

**Exports and reports** (doc 10 sections 7.5 and 9; doc 12 step 5)
- 8838 | no date | "Decision 15, the LUX export's shape (section 0)." | Open decision; to gain the question "how does LUX take an equivalent we withdraw" (from 8851).
- 8839 | 2026-10-23 | "A reviewed Wikidata contribution export of confirmed local authorities:" | A QuickStatements batch (label, dates, roles, nationality, the archive's URI as reference) for a person to review and submit; confirmed entities only.
- 8842 | no date | "Reports outward to Getty and LoC: ULAN's person-typed bodies," | Reports outward: ULAN's person-typed bodies, the Orovida label, stale LUX ids.
- 8843 | 2026-11-07 | "Publication as a recorded act (2026-11-07, the owner's question" | An export is a run of its own recording the store state and a readiness line; entities and records marked with the export they first appeared in (`published_in` or an `exports` table); the delta (Activity Streams Create/Update/Delete) computed by comparing with the stored previous output. To be decided before the write stage is designed; it shapes decision 15. Not built.
- 8851 | 2026-11-07 | "Nothing published is ever deleted (2026-11-07): undo-run, cleanup-orphans and" | Not built: a published provisional entity treated as `merged_into` its successor; a withdrawn equivalent kept as a retraction (`withdrawn_at` or method `retracted`). Count first: the entities the legacy export published that are provisional in the store today.
- 8857 | 2026-11-07 | "A split, the opposite of merge, is missing (2026-11-07):" | Split: a new entity, the chosen strings' decisions re-pointed, the equivalents divided by hand; and a record-level exception ("this string, in this record, means Z") designed with the collect stage.
- 8862 | 2026-11-07 | "Strings that leave the catalogue (2026-11-07): collecting from a" | Collect marks `last_seen` and the export's version; the run's report lists strings not seen; a new spelling taken onto the old string's entity by exact-name, the report saying where not; an entity with no current string is retired in the next export, never deleted. The first real collect's report is the measure.
- 8868 | 2026-11-07, 2026-11-14 | "A second project from the same PMC sources (the" | Once runs and desk are trusted: a new project from scratch over the same exports, no legacy import or desk history, the two projects diffed string by string; its identifiers never published; the first collect from an export. At that run doc 16's scenarios are gone through whole and every picture retaken.
- 8878 | 2026-11-07 | "A report back to the cataloguers (the owner's observation," | With the collect stage: a report per record id of what the desk found that the catalogue should carry (a string kept as a local authority with a note; decided "something else" from its field; record-level exceptions). (unsure: memory names a "For cataloguers" page; the text here says nothing of building.)
- 8887 | 2026-11-07 | "Authority reloads (2026-11-07): a reload of ULAN, TGN, LoC" | A reload lists equivalents whose record is gone or redirects and marks their decisions for a look (doc 10 section 4's `valid = false` on an authority update is not built); the audit command is the start.

**Housekeeping and release** (Phase 4)
- 8896 | NuGet deferred 2026-10-13 | "1.0 releases of both packages (decoupled; NuGet publishing deferred," | 1.0 releases of both packages; submit the parser and service to linked.art/software.
- 8898 | no date | "Weekly scheduled jobs (site JSON refresh, Getty label check);" | No workflow has a `schedule` trigger yet.
- 8901 | no date | "The axe accessibility lint; renaming `de-pmc` to `main` as" | The axe accessibility lint; renaming `de-pmc` to `main` as a deliberate later sweep (19 references across CI, compose, the trainer's base branch, docs, site links).

### B. WAITING FOR THE OWNER

- 8430 | 2026-11-19 | "A count for a new check, 2026-11-19 (read-only;" | His word to build the "body aligned to a namesake elsewhere" check.
- 8451 | 2026-11-19 | "And what the owner searches the web for is" | His word on the title-search link on a publisher's card, and which outside catalogue (union catalogue or the web) to use and credit.
- 8460 | 2026-11-19 | "Decisions for a publisher's records at the desk, doc" | He asked "do you think we should do section 14 step 3 now?"; the assistant answered (after the survey, a session of its own); no go recorded.
- 8468 | 2026-11-19 | "A search box for the project, in the header" | The project search box proposal was put to him; no answer recorded.
- 8615 | 2026-11-06 | "Two project entities of one name tie (v6gjx5: "New" | The remaining place rule needs counts and then his word (not said outright; the pattern of the neighbouring items). (unsure)
- 8899 | no date | "The backup scripts (nightly snapshot and the off-box pull," | The backup scripts (doc 09 section 8) exist and need installing on the server by the owner. Area: Housekeeping and release.
- 8903 | no date | "The owner's: filing upstream issues (docs/upstream-issues.md), open question 7" | The owner's: filing upstream issues (docs/upstream-issues.md); open question 7 (PMC strings in the public corpus); NuGet when ready. Area: Housekeeping and release.
- 8838 | no date | "Decision 15, the LUX export's shape (section 0)." | Involves a question to the LUX team; who decides is not said here. (unsure)

### C. DECISIONS AND STANDING RULES

- 8755 | 2026-11-07 | One dataset per institution: library, archive and photo archive share the key `pmc`, so a person has one URI; the manifest's contexts (`library.author`, `archive.creator`) tell sources apart; the archive's collect stage must not start a dataset.
- 8851 | 2026-11-07 | Nothing published is ever deleted: merged into a successor or retracted, never removed (rule stated; mechanism not built).
- 8843 | 2026-11-07 | The consumer's delta is computed by comparing the new output with the stored previous export, never from source changes alone.
- 8862 | 2026-11-07 | An entity none of whose strings is current is retired in the next export, never deleted from the store.
- 8868 | 2026-11-14 | Until the fresh second-project run, a doc 16 scenario's pictures are retaken only when a change makes them misleading; the table at the end of doc 16 says which are stale.
- 8771 | no date | Wikidata labels count as variants only, never as a heading match.
- 8777 | 2026-10-23 | A name-only Wikidata item is accepted for a person only with agreeing dates, for a place only as a prominence tie-break; widening the extract to every human is not first.
- 8468 | 2026-11-19 | (proposal, not yet agreed) Project search does not search the authority indexes; no search box outside a project.
- 8515 | 2026-11-06 | Finding 110: in the second pass an entity with records answers a queued string silently only when the string's own index stage puts one of its records at the top score; otherwise it stays queued with the entity on its first card. An entity with no records (a provisional lookalike) still answers: standing policy, no rule.
- 8508 | 2026-11-06 | Findings 108/109: the rule stands aside wherever the acceptance line would accept.
- 8615 | 2026-11-06 | `align-through-wikidata` is a run of its own (so `undo-run` takes it back); equivalents get method `through-wikidata`, confidence 1; an item linking two records of one source is reported and left alone; classes: TGN for a place, ULAN and LoC for a person or body, AAT for a type.
- 8615 | no date | Two persons of one name stay the desk's; for places, LoC's convention (a bare name is the inhabited place) is the proposed reading.
- 8738 | 2026-10-20 | Outvoted rivals on name alone are built for places only (owner's decision); people and bodies only after a shadow.
- 8749 | 2026-10-26 | The placeholder consolidation's fuller form was declined for the minimal form (finding 104); recorded in doc 10 7.6 in case the twins' placeholders need it.
- 8560 | 2026-11-08 | The states table (postal and LoC forms) is from general knowledge and credited as such.
- 8573 | 2026-11-08 | St/Saint is not a key gap (LoC and TGN carry every form); the fault was finding 113.
- 8481 | 2026-11-15 | Importing the Wikidata dump again does not mend wrong imported place alignments; the fault is the entity-to-item link from the old database (method `imported`, 2026-10-18; an inference, not checked against the old database).
- 8500 | 2026-11-15 | A rule that vetoes cannot be counted by searching stored reasons (evidence keeps only so many vetoed candidates); count by comparing runs.
- 8896 | 2026-10-13 | NuGet publishing deferred (owner); the two packages' 1.0 releases are decoupled.
- 8901 | no date | Renaming `de-pmc` to `main` is a deliberate later sweep, not done piecemeal.
- 8445 | 2026-11-19 | The owner checks a verdict in four steps (string, entity search, desk, web); the record's title, not the string, is the way in to a publisher; the assistant's trial verdicts had no lookup behind them.

### D. COUNTS AND HEADINGS

- Struck through (done): 7 top-level items: findings 108 and 109 (8508); finding 110 (8515); finding 117, US state abbreviations (8560); finding 114, subdivision by sibling parts (8582); finding 115, dates out by a year or two (8590); finding 116, prominence when every group holds a project entity (8602); `manifest --use-default` (8893). The bodies of 114, 115 and 116 still end "Waiting on the word" but their headings say built 2026-11-08.
- Open or partly open: about 43 top-level items (23 under the unshown heading, 4 Store, 3 Sources and indexes, 4 Parsers of which 8813 is superseded by 8790, 10 Exports and reports, 5 Housekeeping), plus 1 recorded decision (8749) and 1 standing rule (8755) written as items.
- Area headings in the chunk, in order: (continuation of an area begun before line 8430, heading not in the chunk); **Store** (doc 11), 8753; **Sources and indexes** (doc 11 section 8), 8769; **Parsers** (doc 10 section 6; docs 03 and 06), 8788; **Exports and reports** (doc 10 sections 7.5 and 9; doc 12 step 5), 8836; **Housekeeping and release** (Phase 4), 8891. The file ends at 8905 with the owner's item.
- Bulk note: lines 8515 to 8723 (about 210 lines) are mostly SQL and the count narratives of done work (finding 110, the through-Wikidata pass); only the remainders listed under 8615 need carrying.
