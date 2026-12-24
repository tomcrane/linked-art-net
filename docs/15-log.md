# Log: what was built and measured, by day

This is the record. The plan ([00-plan.md](00-plan.md)) says what is next and what is open; doc 10 section 7.6 holds
every reconciler finding with its evidence and a "Measured" paragraph for every run; this document keeps the day-by-day
account that section 0 of the plan used to accumulate, moved here on 2026-10-26 when the plan was reorganised, and
grows by a paragraph at the end of each working day from then on. Newest first. The paragraphs of 2026-10-22 to
2026-10-26 are the plan's "Built ..." and "Measured ..." paragraphs as they were written on the day, each naming the
run it was measured on; their "Expect ..." sentences are the expectations as written then, and doc 10's "Measured"
paragraphs say what came. The owner's numbered decisions are in doc 10 section 13; the ones recorded here are kept with
the queries that answered them.


## 2026-12-12: the owner's first session at the desk after steps 5 and 6

He worked sections 0 and 1 of [18-desk-session.md](18-desk-session.md) and wrote his comments in it; my replies are
under each. Mended from them: UNDO on a waiting card (a run often writes a second "queued" over its first, 8,165 of
pmc-2026's 9,060 waiting strings, and Undo took the later one back; the mend of 12-11 had covered only the 895 with
nothing behind; now a string that waits as a run left it has nothing to undo; "Verona", "King Penguin" and "Palmer,
Katrina" lost a run's later decision before the mend and still wait); the notice on the next card gained "back to
that card" and "Undo it"; "Next" opened part-way down because the layout marked every page as keeping its place; the
chooser sent `method` twice; a record decided by a house rule said "alone by a reviewer"; an unreadable link on the
Families "being asked" notice. Counted for "Penguin" (reports/q-penguin.sql): a person stands first with a body
below on 137 waiting publisher cards and 37 corporate-author cards; the body is right on about 22 of the first 30.
Tests: alignment 282, API 46, workbench 5.
On his word the same day: in a field that names bodies a body of 0.90 or more is shown before candidates that are
persons alone (`DeskCardLayout`; the order only). Then an Opus run as a user over some 170 cards to check the mends
(report: reports/opus-desk-run-20261212.md).
The run (223 cards) found the undo and "Next" mends held everywhere, and two things mended after it: a card decided as
none of its candidates listed them open under "the candidate that was chosen first" (15 of 60; now folded and said);
and "why it waits" now says when a body is shown first under higher scores, when the string says where it is and
no level candidate is there, when today's rules would decide it, and no longer cuts a reason at a "; " in brackets.
Left open in the plan: the order of place candidates (8 of 20 doubtful), to count first.
"Peterborough" (2705194): a hand decision carried from project `pmc` had put it on a bare local authority over the
run's vote for the entity with TGN and LoC identifiers; the owner undid it ("an example of inadvertently making the
data worse so we have to be careful"). From it: the undo button names what it takes back and is absent where a run
made the decision (`CardDecision.ByRun`; undo refuses any run's decision, not only a waiting one); the notice says
what stands again. Counted: 12 person decisions in pmc-2026 moved a string from an entity with identifiers to one
with none, most of them deliberate corrections (Photo London by year, a different St. Andrew's).
Built on his word: the replay never applies a carried decision with no identifier over an entity of the same label
and class that has identifiers (standing "same name, rules have identifiers"); "Keep as local authority" warns when a
candidate of the very name has identifiers; and, his idea after settling "Koriyama?" from a web search, "ask the
web" leads the title lookups: a question worded by what the string is read as, for the answer a search engine now
gives before its list of pages.
Timed: each card carries the back end's stages (`timings`), shown at its foot. Found by them and the back end's log:
every workbench page asked for the project with its figures (two counts over the project, 0.66 s on pmc-2026) to
learn its name and the person's role; now only the project's front page asks for them (`?figures=false`).
His section 2: 47 decisions, all onto an entity the project already had, but not countable by list; so each desk
decision now keeps the list it was made from and whether it went to someone a work's record names, and the notice
over a list shows the tally. Found at "Forster, Richard": the work lookup asks LoC for the title to its colon only.
An Opus read of 150 works cards, nothing pressed (reports/opus-works-read-20261212.md): the named person right on 135
of the 140 single-name cards; wrong ones nearly all an undated bare heading; 12 unrelated works. Five trial searches
of id.loc.gov (titles only) showed its work lines carry subtitles, so a kept work is now shown and listed only when
it is the record's own book (`LocWorks.IsOfRecord`, applied where works are read; nothing asked is thrown away).
At twelve "Jenkins, David" (2705467) the line "this is a candidate above" did not say which, and the record the work
was found by was behind "and 1 more": the candidate is now marked, the line leads to it, and such a record is shown first.
The right David Jenkins (1957-) was one of fifteen level candidates left off that card, though his source cites the
book: a citing candidate is now never cut from the twelve. New read-only command `Align evaluate --string <id>`.
"Martin, Christopher" (2763466): the work named a heading that stands for several people ("[Author of The Ruralists]"
beside "[Author of Louis XIV]"). Such strings (58) are now in a list of their own, with a warning on the card;
"ask the web" also asks how the authority files write the name.

## 2026-11-24 to 2026-12-11: kept in the archived plan

The day-by-day account of these weeks was written into section 0 of the plan, not here, until the plan was
8,904 lines. On 2026-12-11 the plan was cut down to where things stand and what is open, and the old one kept
whole as [archive/00-plan-to-2026-12-11.md](archive/00-plan-to-2026-12-11.md): its section 0 (lines 65 to 6873)
IS the log of this period, newest entries first within each stretch, each entry headed in capitals with its date.
In order of time: the held items answered and the archive collected (2026-11-27 to 29); the clean slate and
`pmc-2026` (11-29 to 12-01); house rules, the families and the AI helper (12-01 to 03); an export analysed, MARC
and the Met sets, FAST (12-03 to 04); the Linked Art output (12-05); the API split (12-05 to 11); the desk again
(12-11). From 2026-12-12 a day's account is written here again.

## The reconciliation cycles, 2026-10-19 to 2026-10-26

Six sources loaded (ULAN, AAT, TGN, LoC names, LCSH; the Wikidata extract from 2026-10-23) and the reconciler tuned
run by run: a run, its summary and samples read, findings built from them, the run undone and rerun, the method diff
against the run before read. Findings 1 to 104 in doc 10 section 7.6. The runs, by day: 2026-10-19 the first
corpus-wide run (36,823 strings, 19 minutes; queued 5,715) and the shadow a2wv6z; 2026-10-20 x7q3sw, ccv3h8, the shadow
rpb925, sxyxbc, aqn6dz, q7jhh7, tzm64p; 2026-10-21 qr7fbx; 2026-10-22 hspbdg, gh3u6n; 2026-10-23 ygjx75, p9g534, eetp4h,
z5vp74, fk53p7; 2026-10-24 t629cj, rkjzag, bp8unt, wy2aqs; 2026-10-26 k22erz, u4ykeu, awn284. The queue's path: 8,518
(2026-10-20) -> 6,647 -> 5,763 -> 5,586 -> 5,296 -> 5,009 -> 4,828 -> 4,572 -> 4,463 -> 4,294 -> 4,193 -> 4,109 -> 3,964
-> 3,955 -> 3,603 -> 3,563 -> 3,488 -> 3,477 -> 3,567 -> 3,989 -> 4,048 -> 4,032; the counts from 2026-10-23 to 2026-10-24
understated by up to some 230 placeholder self-acceptances (finding 95), every count from k22erz on honest. The cycles
ended with awn284 on the stopping criterion proposed that afternoon: a diff explained by the findings built for it, no
misfire, nothing new in the samples. The count is no longer the measure; the diff is.

## 2026-11-24

The owner's five of the day before, all done; two reconciles (t52ndf, then kfg394, the last full run); schema 14.

- Each counted first, and the counts changed three of the five. The twelve a card keeps: some 25 queued cards
  with a gazetteer record at home cut, the cause the order and not the cut. Thin places: 617, of which 395
  reachable by a link, so a pass before a check; a sample then showed the VIAF links were often the import's
  namesakes, so the pass followed library headings only and gave 252 their record (run y6bp64). Street
  addresses: seven cards, no rule, decided by hand.
- Built: the order for a card's twelve (`HomeWithinTheCut`); the pass `align-through-headings`; the fourth
  check, "Places that say too little"; borrowed coordinates from the gazetteer; the card's search order; the
  records decided one by one on the entity and merge pages; a button pressed once. Found and mended: the
  reconcile command had taken only the contexts and the home place from the manifest; a merge had left the
  records decided one by one behind.
- The first reconcile showed the first build of the order wrong (home first always: "New York", 1,194 records,
  led by New York in Lincolnshire) and four wrong acceptances onto places the pass had just given a record
  ("Washington" onto Tyne and Wear's, 55 records). The order was reworked and run again: no method moved. The
  four were put right by hand. A guard on bare names was counted and not proposed (two caught, a dozen right
  ones queued).
- At the desk as `claude`: the two merges (Newport's entity held Gwent's heading), some twenty-five strings,
  the queue 3,716 to 3,700, the place queue 124 to 110.
- Afternoon and evening, the owner at the checks and the assistant beside him: the first check widened to a bare
  name on a place labelled as another (counted: 58 strings, some 33 wrong on about 480 records), then split in
  two at his word (a place error, or "a category error rather than a place error"), with a third answer on the
  Decide screen. His "Milano (Tex.)" found the fault of "Wallington" two days before: boxes that came ticked and
  said "remove" were pressed to remove and so unticked. Boxes now mean what he said they should: ticked is
  included or kept. The Compare page learnt to say what an identifier is, to leave one out, and to find another
  entity; the entity's page to decide the strings of its name still waiting.
- Alone at his word in the evening: the fourth check 221 to 134 and the first 50 to 31; the place queue to 92;
  the whole queue 3,676. The full test loop green at day end.
- Learnt: an "order only" change is to be read on a card before it is called done, as well as in a diff; a pass
  that gives entities identifiers changes what the rules do with them at the next run, so its reconcile's diff
  is the pass's measure too.

## 2026-11-23

The assistant at the desk as a user, at the owner's word ("do lots of browser-driving, observing the common
scenarios"; "a best-in-class tool ... make it fun"; "a clear path out"). No reconcile; schema 14; the full test loop green at day end.

- The scenarios of a card that cannot be decided: the record is wrong; one string, two things; the cataloguer's
  doubt; more than a place; in no index; the leavings of the old run. Built for them, each leaving a record: the
  four ways out, the page of what is set aside, "decide it differently" on a decided card.
- Then, at "Build all the 'Seen on the way and not built'": decisions by record (`record_decisions`), a run in one
  act, the near spelling, the place at home first, search results as one, the "?" notice, entity reports.
- Used: seventeen strings whole and two by record; the place queue 139 to 124, the whole queue 3,716. What use
  showed was mended the same hour (scroll, the group tick, ticks across a search, the search by a telling word,
  the map opening on the home candidates). A second Newport (Wales) was made by the assistant for want of the
  search; to merge.
- The map, as the owner asked: useful on "Murcia", beside the point on "Londo", wrong by omission on "Newport"
  and "Chatham", the right place being the one candidate without coordinates and the gazetteer's record for it
  cut from the twelve.
- Five things put to the owner (which twelve a card keeps; borrowed coordinates; a rule for street addresses; a
  check for thin entities; two merges): "I want you to do all of these starting with 1 and 4", next session.

## 2026-11-22

The two held proposals put, agreed and worked; the owner at the workbench all afternoon. No reconcile; schema 13;
the full test loop green at day end.

- Counted first, and the count changed both proposals. "Not a name": about forty strings on 1,400 records, most of
  them entities already ("S.l." a place with 157 records), so a check was wanted as well as a decision. The
  namesakes abroad: by the listing's own condition 11 rows and 7 wrong, the name alone no signal, so no check was
  built and the seven were mended by hand at the desk, which was the right call.
- Built: the decision `not-a-name` with its two reasons, on the card and as a third check; the manifest's
  not-names; the cataloguers' list (schema 13, a first slice); a check's word on the entity page and the card;
  the Decide screen's wider search and its tick boxes for one place under several identifiers.
- The owner worked the third check to nothing, then "Wallington" and "Charterhouse" on the first. What his use
  found: a merge before a row's button would have left the entity behind; the Decide screen could not find a house
  in LCSH or Wikidata; its results were one choice where two identifiers were both right; a ticked record another
  entity held made the building twice; a pull of LUX threw on an empty answer. Each mended the same hour.
- Learnt: the third check as first shown listed 160 where 25 had been counted, the count having been of the name
  fields and the listing of every entity: count the listing's own condition. A page's fixed text named the PMC's
  data ("UK", "RA"): fixed text names nothing of one project. The owner's actions went under the assistant's
  sign-in, the browser having one: say whose it is.

## 2026-11-20

A day of the owner's screenshots and the assistant at the desk. No reconcile; schema unchanged; the full test loop
green at day end.

- The owner at "Schwabe": the hint's "Same as" and the candidate's "Accept" did one thing, on one entity. Counted
  (of 274 queued strings with a longer form decided, the longer form's entity holds the top candidate's record on
  20 cards, a lower one's on 25; nine of nine right at the top among the strings marked, eight of nine below), then
  built: the head of the card says the two agree, as agreement and not proof; a record the project holds is
  accepted as "Same as <entity>". Then, at his word, "fold those three lines into one, and avoid having multiple
  buttons that do the same thing": one line on the candidate, one button for the act. It became a rule for cards.
- The desk as a user, morning: thirteen strings on the agreement cards ("Phaidon" 224 records, "Christ Church"
  among 145 of the name, "Nationalmuseum"). The New Gallery's entity found with a label from another body and
  mended; a catalogue of 1762 decided onto the Society of its own time against the card's head, by the ruling on
  successors. Five faults mended after it.
- The second check, "entities that may be one thing": counted (74 pairs by their records, 80 by label), built as
  a list that merges nothing. The owner: the row "looks a bit clunky", the merge page too, "the 'why' could be
  provided here"; then the two checks as links in a line "doesn't seem right", and the pairs are not mostly one
  kind. Rebuilt in turn: the row with one way in; the merge page as "Compare and merge", two panels and two
  answers; the Checks page a list of checks with what waits in each; the pairs in four parts.
- The desk goes on, after a decision, to the near spellings that were candidates on that card.
- The desk as a user, afternoon: six more ("Winchester", 25 records, and "Winchester?"; "Huntingdon, Cambs.";
  "Middleburg, Virginia"). Seven faults seen, five mended the same hour; two held as proposals at the owner's
  word, he having to stop: a decision "this is not a name" ("S"), and the import's namesakes abroad
  ("Middleburg" on the Pennsylvanian town).
- Learnt: a change of mine to a button's wording dropped the placement the page already showed, and two
  entities of one label read alike for a morning; a look at the card after each change to it, on a card with two
  entities of one name, would have caught it. Tests that assert a page's wording fail on a rewording: run the
  workbench tests before saying a page is done.

## 2026-11-19

The day the work turned from card by card to the whole queue. No reconcile; schema unchanged; the full test loop
green at day end.

- Morning, at the desk as `claude`: "Heaton, Bradford" kept local, "Desnoyers, Rosika" and "Pisa" accepted,
  "Robbins, David (editor)" accepted after the headings' citations were fetched, "Athens" skipped. Mended as met:
  the desk kept the field filter after an action; its search finds a name with telling words; the publisher hint
  no longer cites the card's own record. The desk renamed "String review" (the owner agreed the wording); a card
  says why it waits for a person; a reason shared by every candidate is said once; "Fetch what each heading was
  made from"; a contradicted candidate no longer leads.
- The owner: "perhaps it's only by seeing a lot of review strings, which you can do a lot faster than I can, that
  you can begin to see large-scale patterns". A survey of the 3,764 queued strings in three steps, by read-only
  SQL: by kind (level namesakes none the project's 37%, one candidate one source 29%, namesakes with a project
  entity 19%, under the threshold 9%, all ruled out 4%); the 2024 import behind about 5%; two tests of rules
  (bodies first in a publisher's field; the record's date against a life) that thin cards and decide few.
  Conclusion: the queue waits on judgement with the record in view, so help belongs on sets.
- Trial 1 of help on a set: 49 publisher strings with one body below a person, verdicts by the assistant in a
  file, marked by the owner. Firm verdicts 35 of 35, "probably" 3 of 6, each miss a heading judged by its label.
- From the owner's remarks while marking, built the same day: the entity page's "waiting at the desk" opens the
  desk; a search box for the project; pages keep the reader's place across a search; the desk's search results say
  where a place is and what stands on it; the title of each record looked up at Library Hub and on the web.
- After the marks: ten of fourteen right bodies are in the index under fuller names and were not offered; 173 of
  749 queued publisher strings have a longer form already decided. Built as hints on the card, with the owner's
  caveat that the user must still be sure: "Longer forms of this name", "Fuller names in the indexes", and how
  much of the project already stands on a candidate.
- Trial 2: the 100 publisher strings with a longer form decided onto one entity. Same 62, probably 13, not 19.
  The owner marked 49 and agreed with all. Found on the way: project entities aligned to namesakes (Penguin Books
  on the New Zealand firm, Jonathan Cape on the New York house). A count after it: 93 bodies whose heading's place
  agrees with none of their records' places, 434 records.
- A trial of sleuthing by web search, eight hard strings: four answered with a citation (two by the record's own
  ISBN), four not. A library catalogue asked by ISBN would do better than the web.
- A relay from another session (the owner had typed in the wrong window) was acted on and then retracted; the
  owner asked for the same thing here a moment later, so it stood. Noted: a relayed request for a code change
  wants the owner's word here first.

## 2026-11-17

The owner's proposal: the assistant drives the workbench in the browser as a user, to find what the owner has grown
used to; "press and I'll review after". Signed in as `claude`, a reviewer the owner added (the assistant does not
sign in as the owner; the two share one browser sign-in, which the owner works round with another window). Found at
once, and mended: a refusal that looked like being signed out, a sign-in that did not say what the name is for, a
Members link the owner had taken for absent.

Then the last 21 rows of the checks, each opened, read against its records and decided: 9 kept, 9 mended, 1 merged,
2 left with a note. What the driving found that the owner's had not, each mended the same day: no way to keep an
entity and give it its place's identifier; the place "at home" shown being any namesake, and a different one at the
next load; a notice the assistant had built that morning ("probably right") being wrong at its third use
("Bridgend": a hamlet in Aberdeenshire said to agree with the Bridgend on Islay, of an entity whose records are
Welsh), and wrong four times of nine by the end, because an item agreeing with one place of a name says which
place the item is and not which the records mean; rows leaving the list undecided once their items were pulled;
two choices that read alike (a town and the council area of its name); no search of the indexes where a place was
wanted that the project did not have. The owner's ruling on labels the same day: a place at home needs no
qualifier unless the name would be taken for somewhere else ("Boston").

The owner asked whether a picture would help with places (a map, or containment drawn), with compound subjects in
mind. The assistant's view after the 21 rows: what it read, every time, was the chain of places a name is in, and
what it wanted was to see where two chains part. Written narrowest first, as now ("Bridgend, Aberdeenshire,
Scotland, United Kingdom" over "Bridgend, Wales, United Kingdom"), the parting is in the middle of the line;
written broadest first and set one above the other, with the first place that differs marked, it is seen at a
glance, and the same drawing serves a compound heading ("Architecture, England, Peterborough") and two places of
one name one inside the other (Stirling the town in Stirling the council area). A map tells the same thing only
when the two are far apart (Wales and Aberdeenshire, Jamaica and Sussex) and tells nothing of the cases that were
hardest (Compton in Hampshire and in Surrey; a crater on Mars; a house and a town); it never shows the answer,
which is in the records. So: the aligned chains first; a distance in words where both have coordinates ("the item
is 620 km from the place this entity holds"); the desk's map, folded, only where they are far apart. Put to the
owner, not built.

Later the same day, each at the owner's word: the Decide screen made string by string (each string stays or goes
to the other place, one button, the person returned to the entity while anything is left); the chains broadest
first with the part that differs bold, the distance in words, the map folded and shown only for places far apart;
the tests while iterating cut to the two projects that reference the code changed, the full loop kept for a push
and for day end. The owner on "Wallington": the records are of the house in Northumberland, and it wants work
elsewhere. The desk begun as a user at its first place card, "Heaton, Bradford", and stopped there for the day.

## 2026-11-15

The desk in the morning, with the owner: "Plymouth" (61711), one string in three records, and the owner's ruling
that a decision for one record is required and that the toolkit has two ends, alignment for the transformation and
finding what a source could say better, with a standing list for cataloguers; the two Leicester Galleries merged
and parted, and the holder pair's caution set side by side; "Madison, Wisconsin" and finding 124. The owner's leave
to look at the workbench in the browser, and later the same day to start and stop it, "so that things can be
followed up when I am away from the machine". Seen in the browser and mended: a decided card offering to accept its
own decision, a raw "matchedstore", "Sutton" waiting under Plymouth, a holder pair's box split in two, the tray bar
shown empty, the map's layers over the tray.

Finding 124 (a chain broader than the qualifier gives way to one that names it) was built, run (x9ptwy), read, found
wrong at "Glasgow (Strathclyde)", where LoC's heading set aside TGN's record of the same city, mended (the candidate
that names the qualifier must itself be a whole chain), and run again (ykb9jd: accepted 9,481, queued 3,716, minted
10,775): five strings, each right (doc 10 7.6). The reading showed two things that are not the rule's: a store match
on a former name an entity had gathered ("Sutton" on Plymouth), which the owner made a setting of the project; and
the old import's Wikidata links for bare place names, counted (166 abroad of 956, about forty wrong on their face).
It also showed that a veto rule cannot be counted from the stored reasons, only by comparing what stood.

While the runs went, with the owner: what a PMC record's identifier is (the Heritage standard number, an ISBN where
the book has one, else a lettered number by kind of material; unique in an export, not permanent), and the design
of doc 12 section 14: source systems and records, occurrences, a decision at two levels and for a part, the
cataloguers' list (problems in an external authority are a different list), what a collect does, and four ways of
seeing the work. A short version of the whole project was written at the head of the plan at the owner's request;
the agent parser's endpoint, playground and corpus were found built and undeployed and read against their
specification.

Built in the afternoon, the owner away: section 14 step 1. Schema version 11 (`records`, `occurrences`),
`collect-records`, the manifest's source systems and `groupBy`, and the desk's "In the records" over all of a
string's records, grouped and folded. PMC collected: 63,392 records, 330,450 occurrences; "Plymouth" is in 21
records and "Cambridge" in 525. A rule against hairline gaps between map tiles. The count for rules deciding for a
record, as far as the store can make it (doc 12 14.8 step 6).

The evening, the owner back at the desk. "Cambridge" (65756): TGN's city in Cambridgeshire was among 36 groups
not shown, because the ordering by prominence had reached only the tie prominence ranked; every level group is
ordered now. The owner's thought there, that the publisher (Cambridge University Press, 276 of 525 records) should
tell, became a hint on each publisher's group of records from three sources, the third a shipped skeleton table to
grow by pull request. "Sutton" on Plymouth became a name that can be set aside on an entity (schema version 12).
Then the audit of the old import's place links, as a page of its own, Checks, and an evening of the owner using it
and the assistant mending it as it was used: the query made quick; Mend with a confirm screen; the strings read
("Birmingham, Ala." is right); a description that is not there no longer counted as disagreement ("Biggleswade");
the records on the screen; places not at home ("Raleigh") and under another name ("Bâle", Basel); moving some of an
entity's strings ("Peterborough": Ontario for two strings, England for two); relabel and confirm ("Berkeley
(Calif.)"); one "Decide..." a row, every outcome on the screen with the records; LoC's heading as a label on the
entity page; the Wikidata item pulled when the screen opens. The assistant answered two rows by hand as an
assistant would ("Wimborne Minster", a church for a town; "Northwood", the William Shipley Group's pamphlets, sent
to Hillingdon by the owner), and the owner's remark that the early rows were mended and the late ones relabelled
showed the list's order to be a rank of wrongness. 100 rows to 23.

## 2026-11-14

The project's home page timed out on a cold start (a count of the authority records by scanning them): mended by
summing the loaders' per-source totals, and an Align `vacuum` command added and run (2.26 million dead rows in the
authority records). Doc 16's holder pair retaken against "University of Oxford", a group and a place holding one LoC
record. The owner's brief for "Ask for help" at the desk, an LLM's advice and its hand, noted in the plan with design
notes and the owner's three answers, to be built after more scenarios; the trainer's date interpreter of 2026-10-17
is its pattern. At the desk: "Bottrop, Essen" led to finding 120 (a qualifier that is a nearby town), and
"Poughkeepsie, New York" to finding 121 (two records of one source placed through one holder: LoC's city and town)
and to doc 16's second scenario, "The authorities hold two, the project means one". Both counted first; the first
run with them (j6ya7k) placed three strings on American namesakes, mended by measuring only against towns in the home
country when TGN has the name there; run kg6v85 (14:15 to 14:52) measured both: 44 strings changed method, 41 placed
by a nearby town and all right, the queue 3,735. Then the owner at "Donnington", a card that said its first candidate
was held by a new entity "Donington, Spalding": the nearby town had placed TGN's record and left the project's own
Donington ruled out, four such duplicates. Mended in two steps (the records of the same place are carried with the
nearby candidate; then, after run b4qbn6 broke "St Ives, Huntingdon", only those whose placement names its county),
with finding 122 beside it, a record that bears the name listed before one that only lists the spelling, an order
among equals after the count showed a demotion would be wrong ("Rome" is TGN's Roma). Run vd2cg3 (16:10 to 16:46)
measured them: four strings against kg6v85, Donington and Stratfield Saye on the project's own entities, the queue
3,734. In the evening, the owner away at dinner and the laptop left running: finding 123, the one at home among
level namesakes ("Reading"), counted, built, read after its first run (twelve right, "Warwick", "Yarmouth" and
"Hamilton" wrong), tightened, and measured by run wzkhhb (19:20 to 19:55): five strings, all right, the queue 3,722;
the last full run. The audit of the import's mislabels counted, 44 entities, about half of them wrong alignments
("Alice Austen" holding Anne Seymour Damer). The holder pair's box warns when its entities hold different records of
one source. Seven reconciles in the day, and the lesson of them: a rule's first run is read decision by decision,
since the method diff looked clean each time a rule had gone wrong. Section 0 rewritten for the evening. Last, "Osterley Park": the owner changed the class of what
the assistant had wrongly called an import entity and was a run's placeholder for a publisher string; a placeholder's
page now says it is one, that hand changes to it do not last, and links to its string at the desk; and the desk, which
showed that string with "found nothing" and nothing to press, now runs the search under the string's name when a
card has no candidates. That card showed no record either: the export writes a supplied publisher in square brackets
("[Osterley Park]", record D2805), the strings have none; the collector now offers both, and the records collected
again give every one of the 11,141 publisher strings its record (529 had none). The owner on the day: these
experiences make the case for an AI-assisted teaching mode, noted under "Ask for help". The owner's note: the scenarios are gone through whole, pictures and
text, at the fresh run of the PMC project.

## 2026-11-13

The owner back at the desk after five days, with a list of particulars asked for and given (the holder pairs, the
places with the map, the things built on the 8th). Explaining the holder pair led to the owner's idea of a scenarios
document for end users, scenario, example, solution, with pictures: doc 16 begun, the holder pair its first entry,
"Coventry (England)" its example, three pictures taken from the running workbench. Writing it found a fault: the
confirm step would have added two dioceses' identifiers to the city. Counted (35 strings of v7aq7v with a group of
mixed classes joined by "placed through", 28 accepted by vote, the identifiers written onto some twenty place
entities), built as finding 118 (a record of another class joins its holder only when its own name is the string's
and its heading has no type word), and measured by run q9zpqk (15:33 to 16:11): no string changed method, the wrong
identifiers gone, the buildings LoC holds as bodies kept; queued 3,756. The owner merged the two Coventrys through
the tray meanwhile. "Northampton", confirmed by hand with a diocese and an archdeaconry, is the owner's to mend.
Then the two Dagenhams, the owner asking why they hold different VIAF and Wikidata identifiers: the import had aligned
one to the town and the other to the former parliamentary constituency, and the desk showed both as numbers. Built at
once: each held identifier on the desk is a link and says what its record is (`RecordSummary.Says`). And the holder
pair's notice, which did not say which rows it meant and carried its button in the flow of its text: a box, the
sentence its head, the project's entities its rows, the merge at its foot. Then the entity page, the owner meaning to
remove the constituency's identifiers by hand and unable to tell what a VIAF number is from viaf.org: the identifiers
in their sets (`IdentifierSets`), each set boxed under what it is and removed as one, a VIAF number described by
the Wikidata record that gives it. The owner's word for the day: the aim is to clean and align the data accurately,
and the tools are to make that smooth and satisfying. Last, the owner half-minded to relabel the bare Dagenham after
its wrong identifiers, and on hearing why not, "we need to somehow make this super-clear in the UI": the entity page
now begins with what the entity stands for, its strings, their fields and records, and says the label and identifiers
are to describe that. Then the three things left open, at the owner's "do all these": a field's name in plain words
(the manifest's `Label` and `About`, "place of publication" for `place`, used wherever a field is named to a
reviewer); finding 119, counted first (10 of the 63 bare entities joined as "the project's one" hold a Wikidata item
of a namesake elsewhere, "Madison" of New Jersey joined to Madison, Wisconsin) and built, a bare entity aligned
elsewhere not joined; and the scenarios served at /help/scenarios with their pictures, linked from the guide and from
the holder pair's box. Finding 119 measured by run rhf5rg (19:05 to 19:50): ten strings, all the rule's, nine places
queued that had been accepted onto a namesake's entity; the last full run. The list of scenarios to write agreed and
put in doc 16 with a table of when each scenario's pictures were last checked. Section 0 rewritten for the evening.

## 2026-11-08

The owner changed the standing rule at the start of the day: the assistant may query Postgres directly and run the
Align tool's commands, saying what it does first, since relaying queries and results by hand between the console and
DataGrip was costing the day's flow ("with lots of digressions and side-quests I find it hard to maintain context").
`tools/pg.sh`, read-only SQL from the environment's connection string; the rule recorded in the plan's section 0 and in
memory; writes still only through the Align commands, the workbench still the owner's to start and stop. The first direct reads: the five counts
waiting since the 7th in one go (sibling-part placement 73 of 106 queued subs; near-miss dates 65; prominence with a
project entity in both groups 41; the placeholders' classes by context; and the St/Saint gap, which does not exist:
the keys find every form, and "St Ives (Cornwall)" is finding 113, two bare-labelled legacy entities carried into one
group by an LCSH park record, the one vetoed member killing the group; three strings; shaped, waiting on the word).
A side-quest the owner posted early: the project's entity store as the local authority librarians correct records
against, so an entity page should pull in what Wikidata, Wikipedia, ULAN and LoC say (on demand, cached), and the
earlier Digirati authority server for UAL (`ual-dac`) reviewed against the workbench so nothing is lost: doc 12
section 13 (what it had: recent changes and history, a merge tray across pages, a live "id in use" check, the
survivor chosen for the bookmarks; what not to take: attach by exact label, hard-deleted merges, history without
values); four items under Workbench and desk, and a map for places (the owner) as a fifth. Then back to the opening
tasks, the word given on all: findings 113 (an entity placed through its LoC heading), 114 (a subdivision placed by
its sibling parts), 115 (near-miss dates), 116 (prominence when every tied group holds a project entity) built in
that order, each test failing as the run did before its rule; the reconcile that measures them, the assistant's
first, run jnagjy (13:48 to 14:28; doc 10 7.6 "Measured 2026-11-08 (run jnagjy)"): finding 115 right throughout (49
queued to vote, 16 to exact-name, 46 singles to votes with a second source), finding 113's three as expected, 116
unneeded this run, and 114 over-reaching (a narrower sibling, and subjects beside a place, took a qualifier: "Alabama",
"Audiences", "Architecture" under "Dublin" minted), refined the same hour to siblings TGN knows as ancestors of a place
of the name, and run again (m6dfm6, 14:34 to 15:16): the first form's losses given back, and a second kind seen, a
country too coarse to separate TGN's namesakes within it ("Hull", "Nottingham", "Hereford", "Newcastle", "Genoa"), so
finding 114 became a tie-breaker, run only when the plain reading leaves the string queued or minted and kept only
when it settles it; the third reconcile (zke4u7, 15:21 to 16:05) measured the four rules in their final form: some 270
strings better against wsw254 (the dated artists, the placed subdivisions, 65 singles to votes), seventeen worse and
the desk's (the abbreviation gap "CT" against "Conn.", the periodical and firm "Country Life" as two placed entities),
the queue 3,778 from 3,925; the last full run. The US state abbreviations a new item from the diff. Then the review's
plan in the agreed order: "an identifier in use says so" (the add refused with the holder named and the merge offered
on the page), then notes as the audit log (every hand change a note with before and after; History and notes on the
entity page, Recent changes on the project home), then "From the sources, on demand": the shapes of Wikidata,
Wikipedia, Commons, ULAN (through SPARQL), LoC and LUX read live for John Robert Cozens and the King's Gallery, the
fetchers built against canned copies, the cache under `pulled` on the record, the entity page's panel with "Pull in",
pictures with their attribution, the LUX self-echo as a notice, the desk's "show pictures"; then the map, TGN's
coordinates or a pull's, on the entity page and above the desk's cards with the best group's markers emphasised; then
the tray, collected across pages in the browser and merged at one page with the survivor, label and class chosen. The
five items of the review's plan built in the agreed order, committed on the stop. Then the owner's "tiny little
improvement": the sign-in page returns to the page that bounced; and two layout faults from the Cozens page, the
picture's caption under the next heading's rule (headings clear floats now) and the two add-identifier forms at odds
(one grid: label, field, button). The source cards tidied (a head row with the source's label and "refresh" at the
right, the URI small beneath; LUX's names and statements in English or untagged only; Commons' author boilerplate
cut to "X (assumed)"); and the owner's question on "LUX did not answer" answered by the fetch carrying its status
(404: LUX re-minted that identifier), a plan item to count the dead ones; the dead ones sampled (concepts a third,
compounds a quarter, persons all alive). The map at "Windsor Castle" showed only the Pennsylvanian namesake, TGN
giving the English castle no coordinates: a record without them now stands at its TGN parent as a hollow marker,
and a place with none anywhere is named under the map. Last, finding 117, the postal codes in a qualifier ("Hamden,
CT" against LoC's "Hamden (Conn.)"), the count taken first (240 place strings end in a short qualifier, the states
leading), built as a pass before folding in the qualifier reading and, on the desk, as the chosen candidate's borrowed
marker at TGN's namesake in the same state; measured the same evening by run v7aq7v (18:05 to 18:50, the owner
leaving the laptop on): 33 strings, every one the rule's ("Hamden, CT", "Cambridge, MA", "Durham, NC" settled; nine
relabelled), nothing worse, the queue 3,757; the last full run. Sixteen commits on the day; section 0
rewritten for the evening. The day's shape: the owner reviewed in the workbench and pasted what was wrong (two maps,
three layouts, one message), each built within the hour; the plan from the review done in one sitting.

## 2026-11-07

The owner undid krbnw6 and started the reconcile that measures the pass through Wikidata (run d6h8va, 11:48), on
battery; a "slow label lookup 4.9s" line on "Martin, Peter" against LoC persons was read as the diagnostic working (a
common name's rows materialised before the limit; the slow end of normal). While it ran, "St Ives (Cornwall)" read in
evidence (plan command 5, both runs' decisions and the four St Ives entities): finding 110's sixth, not an unexplained
one. jr8hf5's exact-name had accepted the legacy St Ives entity (LoC n80103996, VIAF, LUX, Wikidata, no TGN) by
joining it to a placed store entity, the placeholder minted in the same run from the heading "St. Ives (Cornwall,
England)", on no record; krbnw6's second pass found the same and declined it, the entity's records not among the
string's candidates, and wrote nothing, which is the desk item already standing. Behind it a key gap: the heading
mints a placeholder beside the entity that holds its LoC record, so the record is not reached by "st. ives" (the
"Saint" spelling expected, to be read), a sibling of the English-against-vernacular join gap; the spellings and a
count are command 5, the item under section 7, Reconciler. Doc 10 7.6's krbnw6 paragraph closed on its third row.
While the reconcile still ran, the owner asked for a short overview of the alignment toolkit for someone who has done
authority reconciliation or crosswalked collection data before: written as `src/LinkedArtNet.Alignment/README.md` (the
approach in five sentences, what is here, the store, reading a string, candidates and groups, the ladder as a diagram,
runs and undo, the desk, status and what is designed but not built), linked from the repository README's project table
and the docs index as the page to read before doc 10. Then the owner's question about real-world workflows: whether
the process has one-way streets that only show once a project settles into export, reconcile, write and import, LUX's
early import the case in point, with catalogue corrections, strings that change and a long-standing entity found to be
X not Y. The assessment, written into the plan as a risk (section 5) and five items under Exports and reports with one
under Store: the schedule is not yet a path in this code (collect from an export and the write stage are designed,
not built), publication must be a recorded act with the delta computed from the previous export's stored output,
nothing published is ever deleted (undo-run and cleanup-orphans delete provisional entities today), a withdrawn
equivalent must reach the consumer as a retraction, a split is missing and a record-level exception is beyond the
string key, strings that leave the catalogue need reporting and retiring, authority reloads need a stale-equivalent
report, and one dataset key per institution. The reconcile finished at about 12:40 (run d6h8va: accepted 9,500,
queued 3,930, minted 10,886; store stage 1,673 s on battery) and its diff against krbnw6 read (doc 10 7.6 "Measured
2026-11-07 (run d6h8va)"): 36 of the 104 predicted strings onto their entities, and 65 strings where the pass gave a
legacy entity the record a run-made entity of the same person or place already held, twins the store had never
joined: 28 to the desk as holders to merge, 23 switched entity silently, 9 minted (a fault to read: the vetoed holder
spreading its veto through the group is the suspicion). The evidence queries are command 2 of section 0; the last
full run is d6h8va. The evidence (the owner's two queries): the legacy twins carry natural-order labels ("James
Gillray"), the LUX form; a store entity without dates borrows the first dated record's lifespan among its ULAN and
LoC equivalents, so "James Gillray" took LoC's 1756-08-13 against the string's 1757, was vetoed, and its veto spread
through the group it holds ULAN's record in, which agreed: minted. Hazlitt and Sheffield switched rightly, the pass
having exposed a legacy item naming the father and the later painter. Finding 111 shaped (an entity dated through its
records agrees when any of its dated records does), the count as command 2, waiting on the word; "Boston" bare a
count-first item of its own (prominence when every live group holds a project entity). The count came back fifteen
(minted 8, queued 5, single 2) with the word, and finding 111 was built: Finding111Tests first, Gillray's shape minted
as the run had it and Sheffield's control accepted onto LoC's engraver, then the rule (the entity dated by whichever
of its ULAN and LoC records agrees with the string, the first when none does), both green, every test project run
before the commit. Run wsw254 at 13:42 measured it (doc 10 7.6 "Measured 2026-11-07 (run wsw254)"): the eight minted
and the five queued of the count back onto their entities, nothing else; the last full run is wsw254. The owner to the
desk and the UI next. At the desk, "Ackermann and Son": a confirmed Person holding ULAN's corporate body, made that
day by a persauthorfull cluster, and the owner unwilling to merge a Person with a Group. Built on the word: the
cluster takes the record's class when the field allows it, a class control on the entity page (noted; on a placeholder
it says to merge into the entity of the right class instead, the owner's question at the "Ackermann" placeholder), and
a merge across classes offers the class on the entity page and in the desk's confirm step; CurationServiceTests; the
workbench stopped for the build. The owner's question whether a hand-added identifier reaches the desk at once: yes
for the next reconcile, "Look again" and the searches, not for the stored card of a string already queued; a desk
item (the card's holders, live). Then two more from the entities list and the firm's page: "Ackermann & Son, Arthur
(London)--History", a compound heading's own concept that said nothing of what it was, now tagged in the list and its
parts listed on its page with what each resolved to; and "Ackermann" still queued after its placeholder was merged
into the firm, since a merge re-pointed the decision and left its method: a person's merge now settles the loser's
queued and minted strings as human, on the entity page and at the desk's confirm step, and `settle-merged --apply`
settles the ones merged before (the owner's count paste was the finding 111 count again; the tool's listing is the
count). CurationServiceTests for both; the merge row's class choice tidied with CSS. The owner's thought for later,
written to the plan: a second project from the same PMC sources, from scratch, once the process is trusted. `settle-merged` listed three, the Ackermanns only: the gap had bitten nothing before today. At "Harewood House (Yorkshire)" the confirm step was below the fold after the
redirect: the redirect now lands on it and a line at the top says it is waiting. At "Hall, Harry, 1815-1882" the painter's records
greyed at 0.00 for two years on the birth with no button: a desk item (a vetoed card keeps a quiet accept) and a
reconciler item, count first (dates that miss by a year or two on one side). At "Birmingham" in keywords:sub (79377): Alabama's
and England's legacy entities each in a group at 1.00, Alabama's first, prominence standing aside for both (the second
example on that item), both buttons reading "Same as Birmingham" (a desk item: name the entity with its placement), and
the heading's sibling part "England" unread (a reconciler item, count first: a subdivision placed by its sibling parts).
The owner asked for a build to clear the decks, and the desk session script went into section 0 (what to look for,
what is the assistant's). Built in one batch with the workbench stopped: the second pass keeps its reasons on a string
it leaves queued (the last evaluation written as its queued decision, `secondPass` in the evidence); a greyed row's
"accept anyway"; a project entity named with its placement on the card, the group's button, the merge notice and the
confirm step; a card's live holders ("now held by", with Same as); the entity page's queued strings linked to the
desk and counted in the title; the ICA key; the URL on "Keep as local authority". DeskEvidenceTests, PossessiveTests,
ReviewServiceTests; doc 13; seven desk items struck. The owner's idea next: Skip sends a string to the back of the desk
rather than leaving it at the front for the next session; built (schema version 9, `skipped_at`; the desk's order the
unskipped by id then the skipped by when; Unskip on a skipped string, at the owner's ask; ReviewServiceTests). Then "New" in keywords:head, the head of "New-York Historical Society" split at its
hyphen: a desk item (a part's parents on the desk, and "not a compound"), count first on the one-word heads, and a
question for the 2024 cleaning. The count answered it: the export writes one hyphen for both uses, the 2024 cleaning
doubled every one, and the legacy import brought them in, so hyphenated words and names are split ("Wood--carving",
"Still--life", "Pre--Raphaelites", "New--York Historical Society", the double-barrelled surnames). Finding 112 shaped
(doc 10 7.6): lower-case after "--" is a hyphen, and a one-word head that joins with the next part into a heading or
name the indexes hold is a name; a repair pass for the stored headings. The owner's count queries ran long (the first
scanned the authority table for every head; a rewrite with one literal source per branch, then a corrected one that
reads the raw labels for the hyphen, since the key forms erase it) and the dry run was built instead: the lower-case
rule turned out to be finding 4's already, so the broken heads are stale parts from the first runs; the splitter
gained the wider prefixes and the linking words; rule (b) sits in the pass; `resplit-headings` lists what would change.
HeadingResplitTests. The owner ran it (PowerShell wrote the file as UTF-16, read with a decode): 15,559 headings, 523
listed, 14 by the indexes' rule and every one right; the rest largely two artefacts of the comparison, the leftover
rows of re-splits after finding 4 (120, the repair's to delete) and the text of shared part strings, no-break spaces
and trailing stops (some 350), both taken out of the listing; the real set under the splitter's rule is a few dozen.
The second run: 167 would change, 33 by the splitter (linking words and prefixes, all right), 14 by the indexes, 119
leftover rows, one stale; nothing wrong in it. The word given, both built: `--apply` as a run of its own (the old
rows removed, the new parts collected and reconciled, the composite decision written again, a one-part heading
reconciled whole, orphaned part strings reported), and rule (b) in the reconciler's reading, so a new hyphenated head
is read whole from its first run; HeadingResplitTests. The owner ran the apply (run jsf3ur): 167 split again, 20 read
whole, 22 parts reconciled, 95 fragments left with their old decisions, so `cleanup-parts` was built to list and
delete them (the one deletion of strings: fragments, never the catalogue's own); the dry run after it lists nothing.
The first `cleanup-parts --apply` timed out: a string's delete cascades to its decisions, and each decision deleted was
checked against every decision's `supersedes` and found through a partial index, both table scans; schema version 10
indexes both, `init` applied it, and the second apply deleted 168 fragments (October's finding 4 re-splits had left
some too) and 119 placeholders. The run's decisions read: the society, the museum and Garton-on-the-Wolds onto the
project's own entities by exact-name, Sens-sur-Yonne voted, the Franco-British Exhibition's two spellings queued as a
pair, "Art, Baroque--Italy--ome" a catalogue error for the cataloguers' report. The owner stopped at about 18:30: section 0 rewritten as the resume point (the desk
and its script first, then the counts waiting on queries, then section 7), seventy-six commits unpushed, the last full
run wsw254 with jsf3ur and the cleanups on top.

## 2026-11-06

The desk, continued, at "Chris Beetles Ltd": a reconciler's group holding two of the project's own firm entities, each
aligned to a different authority, with two placeholders beside it, and the owner, ticking every card, met the warning
to merge on the entity page first and found the desk unclear on what the group is and what the ticks do. The design
proposed and recorded in plan section 7 (Workbench and desk): the class and the ground on every store card, the entity
page's facts in a line, and the merge offered at the head of such a group as its own action with a confirm step. Built
on the owner's word the same morning (ReviewService: EntityFacts on the item, PlanTogetherAsync, AcceptTogetherAsync
merging on the reviewer's word; the desk's cards, group head and confirm panel; the guide), with a service test and a
page test; every test project green. Used at once, and the owner found the desk moving on while the name still had
work in the queue (the person placeholder's string, the other fields' strings): the desk finishing a name before it
leaves it was built on the word the same morning ("Also waiting under this name" on the item and the entity page, the
next item drawn from them first; the store's queued-by-key lookup; the two desk tests extended). And the entity
page signals the waiting strings beside its title, a mark that jumps to the list (the owner's tiny improvement). At the
next Chris Beetles string the owner asked what each path would do, five cards that were by then one entity under three
URIs with the run's old reasons: every path lands on the survivor, and the desk's failure to say so is the next desk
item (plan section 7: evidence overtaken by a merge). And at the same group, ten actions on the rows of a box that is
one thing, and "card" read as the row: one action per group, the tick on the group, the rows quiet. Both built on the
word the same day (doc 12 section 5, doc 13): the group's tick and action in its header, "Always, in this field" on a
group as accept-together with the override, the rows of a group of several quiet; the merged entity's row says so, the
desk says the store has changed, a second row for one entity says so; the two desk tests extended. Used at once: two
rows for one entity had been counted as two entities and sent the owner to a confirm step with nothing to merge; the
page now asks the plan whether anything merges before it asks the reviewer, and the changed-store line names each
merge once. Then "Mr Evans" at the desk, nine at 1.00 in id order with the auction house sixth: the whole string as
written measured over the tied queue (178 of 2,423) and forty read in evidence, giving findings 108 (the heading as
written carries a tie in the heading fields, twenty of twenty right) and 109 (an honorific string carries a tie when
one record bears it whole as a name, twelve of twelve, "Mr Hone" for the owner), both on the plan waiting on the word,
and a join gap beside them (LoC's English form against TGN's vernacular label). Both built on the word the same day
(doc 10 7.6 "Built 2026-11-06, findings 108 and 109"; Finding108Tests), 109 in the cautious form, the Hone question
owed to a specialist (plan section 0, decision 16); the next run measures them. The trades had gone into the reconciler
as a regex and the owner asked where a PMC rule was kept: they are the manifest's `trades` now (PmcDefault lists them,
an empty list carries no person, the manifest command reports the drift), guide and docs told. Run a98vpa at 12:56
(the manifest brought up to the rules, cpxv7k taken back, 46,296 decisions and 37,830 provisional entities), and its
diff read with the entity column added to the standing query (doc 10 7.6 "Measured 2026-11-06 (run a98vpa)"): 71
queued strings to single as measured, and 77 votes relabelled single, 35 on the very same entity, because the rule's
tie was any live group at the top score, a queued namesake's placeholder among them, which the ladder's `second` skips
and the acceptance line votes past. The rule stands aside wherever the line would accept, built the same afternoon
with the Blake case in Finding108Tests failing single before and voting after; the next run shows the 77 back. Three
strings read one by one: "Mr Winstanley" to ULAN's body by 109 where cpxv7k had matched it onto a Winstanley that run
made first; "Colchester (England)" queued between the project's place and a body of the name the first pass made,
the different-classes case added to the plan's two-project-entities item with its count; and "Apollo" bare, tied at
1.00 in the first pass, taken in the second by the "Apollo (Deity)" entity made minutes earlier, a record the first
pass scored 0.85, a second-pass question on the plan with its count. Both counts run by the owner on a98vpa (87 for
the second pass's shape, mostly the good radiating, a sharper query written for Apollo's own; 35 place names between
the project's place and a body of the name, two to read on the desk). Then run jr8hf5 at 14:05, a98vpa taken back,
measuring the fix to the string: the 77 back to vote, the same 35 and 42, the diff one row and no other count moved
(doc 10 7.6 "Measured 2026-11-06 (run jr8hf5)"); the last full run is jr8hf5. The sharper Apollo count on jr8hf5
(73 at the top, 11 onto entities with no records, 7 below the top) and the seven read by name, four right and three
wrong with no score between them: the rule proposed and the owner's word given, finding 110 built (doc 10 7.6 "Built
2026-11-06, finding 110": an entity with records answers a queued string silently only when the string's index stage
puts one of its records at the top, read by the records' own scores; Finding110Tests, Apollo's shape silent before and
queued after; every test project green). The owner's three pages for the two-project-entities item read: two
placeholder pages classed Type (a plan item of its own) and a corpauthor "Birmingham (England)" that is a jurisdiction
used as a body, the keywords:head pages still to read. The owner mentioned, by the way, that the manifest the tool
saved had not shown in the workbench until the page saved it: the workbench had built a project's manifest, reconciler
and desk once per process and kept them until its own saves, so the desk had decided with the manifest without the
trades between the tool run and the page save. The services are rebuilt when the project row has moved on, one row
read per request (ProjectServices; the desk test saves a manifest behind the workbench's back and finds it in force
at the next request; the guide told). And `manifest --use-default` says what it replaces before saving. The two
Birmingham desk pages read in the browser (the keywords:head heading and the bare keywords:sub string): no body of
the name, but three of the project's legacy places labelled "Birmingham", aligned to VIAF, Wikidata and LUX and to no
TGN or LoC record, unplaced, which nothing joins to the index groups, so finding 35 cannot reach and the strings are
the desk's; the count of 35 had taken other strings' Type placeholders for bodies. The rule to shape, on the plan with
three counts: an aligned entity joins the group whose TGN or LoC record reaches its Wikidata item. And the way from a
placeholder's entity page to its own desk page, missing, a desk item. The counts (the owner): different classes 4,
the same class 108, 104 with a legacy aligned entity at 1.00; the reach 2,191 such entities, 2,023 reaching a local
record through the Wikidata records the store holds. So a pass over the store rather than a rule at evaluation time,
shaped on the plan, the owner's word given ("yes to the pass, if you think it worthwhile") while the rerun measuring
finding 110 ran, and built as the run ran: `align-through-wikidata`, a run of its own, one record per source, method
`through-wikidata`, reversible by undo-run (doc 10 7.6 "Built 2026-11-06, the pass through Wikidata";
ThroughWikidataTests, where the heading goes from queued to the England entity by the store stage itself once the
entity is placed through its TGN record; every test project green). Run krbnw6 at 15:36 measured finding 110 (doc 10
7.6 "Measured 2026-11-06 (run krbnw6)"): five strings to queued by the rule, fourteen to vote where the ladder took the
same entity by its own rules with evidence, one ("St Ives (Cornwall)") to read; the last full run is krbnw6. The
second pass's reasons on a string left queued are not persisted, a desk item. The pass run by the owner at 16:23 (run
zpcmrz): 2,013 of 2,191 given a record, LoC 1,848, ULAN 807, TGN 150, none ambiguous; the reconcile after it measures
it. The owner stopped for the day before that reconcile: section 0 rewritten as the resume point (the measuring run
first, then St Ives, then the desk), forty-seven commits unpushed, the last full run krbnw6.

## 2026-11-05

The two drifted decisions of awn284 read in evidence (the owner ran the plan's query on return) and found to be one
gap in two forms, not the run's order: a firm project entity whose placement the string's qualifier contradicts,
short of finding 66's veto, answered silently in the store stage ("Red House (Yorkshire)" onto Britten's at Aldeburgh,
made the same run) and carried a vote in the index stage ("L (colonnade)" onto the project's Idaho "L", itself made by
the bare string "l" as an exact single). Measured over awn284 and evhvuw before anything was built: 16 silent matches,
12 wrong; 15 votes, 13 right, so the plainer vote condition was declined. Finding 106 built in three parts (doc 10
7.6): the resolved-qualifier form in both stages (the index stage would otherwise vote a declined entity through its
own records), the level-word form ("Hannover (Province)" had taken a North Dakota Hannover), and a name of one letter
matching nothing. Finding106Tests. The run that measures it is the plan's command 2. While it ran, from the owner's
notes at "Mr Stanley": on the desk's cards, under "Currently" and in the search results a project entity's name
links to its page, the URI beneath it to the URI (a separate "entity page" tag was tried and was loud), and the entity page shows
"In the records" for the strings that resolve to it, so three placeholders of one name can be told apart by what
they stood in. And the workbench restyled onto the site's own look (the owner's brief: like the site, for people who
work in the arts, not something cooked up by AI): the site's tokens and conventions, the workbench's pieces drawn with
the site's parts; doc 12 section 3. Run v6gjx5 (awn284 undone, 56 minutes) measured finding 106 (doc 10 7.6 "Measured
2026-11-05 (run v6gjx5)"): the ten wrong silent matches gone, five of them to a single on LoC's placed heading, the
one-letter names queued, nothing right lost to it; ten queued strings matched by exact name turned out to be the
publisher twins of the owner's corpauthor decisions of 2026-10-26, the desk radiating. Left on the plan: the two Red
Houses voted onto Aldeburgh's in the second pass through the entity's own two ids (finding 107's candidate, its measure
over the minting votes still to run), the city-and-state tie for three New Yorks and a Christopher Gibbs between two
persons, finding 105's possessive lookalike blocking three right decisions as a rival, and "Fleming" unexplained.
The two measuring queries answered the same evening: finding 107's set is complete at the two Red Houses (a contradicted
record is vetoed and never in a live group; only a firm entity brings the contradiction, and never to a minting vote),
so the clause is ready to build; "Fleming"'s ids are on no entity, the store has no entity of the name, and the two
runs' evidence side by side showed the same twelve groups, awn284's rivals annotated "outvoted" and v6gjx5's not: the
difference is finding 105, built between the runs, whose "Flemings" lookalike at 0.90 sits in a thirteenth group the
evidence's cap of twelve cut; the store named it, the project's own Robert Fleming Holdings Ltd. with "Flemings" among
its labels. Finding 105's lookalike as a rival has four cases, then, and the cap is a gap of its own. The three built
the same evening on the owner's word (doc 10 7.6 "Built 2026-11-05 (evening)"): finding 107 in `CarriedBy`, the
lookalike no rival for the single, the exact-single or the outvoted policy, and the evidence keeping every group that
holds a project entity; each test shown to fail before its change. Run cpxv7k (v6gjx5 undone, the diff against it)
measured them the same evening: the build's five to the string and nothing else moving, beside "Lawrence" to exact-name,
the desk's own twin decision radiating (doc 10 7.6 "Measured 2026-11-05 (run cpxv7k)").

## 2026-10-26

**The record of 2026-10-26** (one day): three runs measured (k22erz, u4ykeu, awn284; queued 3,989 -> 4,048 -> 4,032,
the first of them the first honest count since the second pass); findings 97 to 103 built (approximate years widened; a
namesake abroad; a rank alone is a title; the second pass goes round again; a placeholder dates, holds and answers
nothing, findings 101 and 102 with 95; a placed string is not an idea), finding 98 corrected the same afternoon after
it vetoed 48 right places; the Wikidata reload's figures recorded; and the cycles declared converged (doc 10 7.6
"Measured 2026-10-26 evening", the stopping criterion). In the evening: the owner chose the desk before the crosswalk and the minimal placeholder consolidation (finding 104, built); the plan was reorganised and this log begun; the first desk session found the 88 strings queued on 2026-10-18 and never re-decided, and asked for the record behind the string (plan section 7, workbench and desk). Later that evening: the records behind the string built (string_examples, the collector, the desk's cards; commit 0d9b850), and the 2026-10-18 run undone and its 500 strings re-decided under today's rules (run utt9xm: matched in store 283, accepted 41, queued 61, minted 107; the desk's list 4,093). The records collected from the March 2024 library export with the 2024 process's cleaned keywords: 121,774 examples for 81,553 strings, every context at or near full; the March export shown to be the file the 2024 database came from (every persauthorfull string in it); one stray byte in 71 MB read past. Then the desk's help (the fold, the Help link, /help from doc 13) and the search pre-filled; two desk items from "Mr Dowell" (the possessive firm name as a candidate, built the same evening as finding 105; an identifier on keep-local, with ArchivesSpace agents as a source behind it, and an ArchivesSpace agent's URL recognised as an identifier on any host). The evening on the desk, each from the owner's screen: finding 105 built and the 498 re-decided under it (run evhvuw); the help (the fold, the Help link, /help from doc 13); the search pre-filled; "Look again" and "Accept the ticked together"; the banner's link to the entity just decided and an index search on the entity page; the "Something else" layout mended (nested forms); Lifespan.Display (ULAN's "1200~-~2080" no longer shown as a life); an ArchivesSpace agent's URL as a recognised identifier. Items recorded for later: the identifier field on keep-local, no possessive key for an acronym, LoC's courtesy heading read as the name, a join for an undated string with two lone compatible records (to measure first), stale labels on early provisional entities, legacy Person-typed bodies, the "(Firm)" string. Fourteen commits in the day.

**Built 2026-10-26 evening, waiting for whatever run comes next** (doc 10 7.6 "Built 2026-10-26 evening, finding
104"): the string's own placeholder is never a candidate (the store stage drops the entity its own Queued decision
names), closing the family of holes findings 95, 101 and 102 closed one rule at a time; the six exclusions stay for
twins' placeholders. Nothing decided rightly can move; expect no diff from it.

**Corrected and built 2026-10-26 afternoon from run u4ykeu, measured in run awn284** (doc 10 7.6 "Measured
2026-10-26 afternoon", "Built 2026-10-26 afternoon, findings 102 and 103", "Measured 2026-10-26 evening"): finding 98 had read any resolution of a
qualifier as naming the place and vetoed a TGN chain without the resolved ancestors' words; it took 48 right places
with the one wrong one (the resolved chain leads with TGN's vernacular preferred label, "Italia" for Italy, and the
chains are English; the Scottish historic counties resolve to former-county records under modern chains; "Georgia"
resolves to the nation and Decatur is in the state). Now only a qualifier the home place resolved names a place at
home, and only a chain outside the home country is a namesake abroad. Finding 102: a placeholder awaiting review
holds nothing in the "placed through" join ("Rug Chapel (Corwen, Wales)" took a single onto its own placeholder in
the second pass). Finding 103: a string placed in a known place is not an idea, so an AAT record or a store concept
aligned to AAT is vetoed as a person is ("Hallstatt (Austria)" was matched in store to the Bronze Age period).
Measured: the 48 back where k22erz had them, Marble Hill still queued, Rug Chapel single -> queued, "Hallstatt
(Austria)" exact-name -> vote, and finding 103 reaching the London buildings AAT's types had carried (Freemason's
Hall, Garden House) and "Highlands (Scotland)"; queued 4,032.

**Built 2026-10-26 from the four pieces of evidence and the fifth, measured in run u4ykeu** (doc 10 7.6 "Built
2026-10-26, findings 98 to 101"): finding 98, a qualifier resolved to a known place vetoes a whole TGN chain that holds the
qualifier's word without the place's ancestors ("Marble Hill (Middlesex)" was placed in Middlesex County,
Massachusetts, on the word alone); finding 99, a name whose given part is a rank alone ("Yarmouth, Earl of") is a
title, not exact enough for the exact-single rule; finding 100, the second pass goes round again while it settles
something, since the two "Gibson, Jean, 1935-" strings came out differently by the order of the pass; finding 101,
the string's own placeholder dates no record for it ("Gibson, Jean, 1930-" was voted onto its placeholder in the
second pass, two undated records joined to it as "which store dates"), closing finding 95's hole in the three date
rules. Expect: Marble Hill single -> minted and the houses in American namesake counties with it; Yarmouth
exact-single -> queued; "Gibson, Jean, 1930-" vote -> queued and the keywords:head "Gibson, Jean, 1935-" single ->
queued with some tens of placeholder votes; some tens settled by the further rounds; the second pass about 161 s
longer for each round it goes.

**Built 2026-10-26 from k22erz's single sample, waiting for the next run** (doc 10 7.6 "Built 2026-10-26, finding 97"):
an approximate or uncertain year in a lifespan is widened by four years each way on its own side ("c.1716-1799" the
birth, "1859-c.1927" the death), as the lone year has been since finding 82; "Cavaceppi, Bartolomeo, c.1716-1799" had
LoC's 1717-1799 vetoed and was a single where a vote was due. Expect that string single -> vote and a handful more.

## 2026-10-24

**The record of 2026-10-24** (one day): four runs measured (t629cj, rkjzag, bp8unt, wy2aqs; queued 3,603 -> 3,563 ->
3,488 -> 3,477 -> 3,567, the last carrying 265 placeholder self-acceptances finding 95 undoes); findings 86 to 96 built
from them, finding 88 written (354,991 LoC person records dated from their Wikidata item) and the table vacuumed after
it (the LoC lookup fifty times slower until then; every staged mass write ends with the vacuum from now on); the
Sheffield entities confirmed as legacy duplicates; decision 17 closed as no; the honorifics table's trailing and
leading positions settled from the owner's count (finding 94); the Wikidata reload for the subclass walk started at
the night's end.

**Decision 17, closed 2026-10-24** (the paragraph as it stood in the plan):

~~17.~~ Closed 2026-10-24 as no, on the count (below): five strings in 271 lone store matches, three wrong ("Clayton"
    to Victoria, "Lincoln" to Nebraska, "Stratford" to Virginia) and two right but caught ("Isles of Scilly" to
    "Scilly, Isles of", "Stornoway" to "Stornoway, Isle of Lewis"). The three are the desk's; listed under the
    desk's strings in section 7. Kept for the record:
17. *A bare place name against the project's lone entity placed outside the home place* (doc 10 7.6 "Built 2026-10-24
    morning, finding 84", last paragraph): "Clayton" in keywords:head took "Clayton, Victoria, Australia" and "Lincoln"
    in keywords:sub took "Lincoln, Neb" because each was the project's one entity of the name. First proposed: the lone
    entity answers silently only when placed in the home place (United Kingdom) or not placed at all. Too blunt, the
    owner asked for examples (2026-10-24): "Dublin (Ireland)", "Saint Petersburg (Russia)" and "Lucknow (India)" were
    right and would go to the desk too, and Irish places are outside the home place but central to the project.
    Narrowed: the lone entity placed elsewhere is doubted only when TGN knows a place of the name inside the home
    place (England has a Lincoln and Claytons; no Dublin or Lucknow). The owner counts first, in DataGrip: the
    buckets query and the list of the "elsewhere, UK namesake" bucket are in doc 10 7.6 "Built 2026-10-24 morning,
    finding 84" (its decision 17 paragraph). If that list is mostly wrong matches, yes builds the narrowed rule (size
    S; the TGN namesake lookup is a per-source label query); if mostly right ones, no, and the desk has them. Counted
    2026-10-24 on fk53p7: home 39, unplaced 215, elsewhere without a UK namesake 12 (Dublin, Leinster, Sicily, Saint
    Petersburg, Lucknow, Andalusia, Hallstatt: all right), elsewhere with a UK namesake 5, three of them wrong. Closed
    as no. Side observation from the buckets: the legacy import gave "Crimean War, 1853-1856", "World War, 1914-1918",
    "World War, 1939-1945", "Americans" and "Archaeology" the class Place; a desk pass over legacy entities whose class
    disagrees with their label is an open item (section 7).

**Built 2026-10-24 night from the Agar and Kelly evidence, the owner's policy, measured on k22erz** (kept for the record; doc 10 7.6
"Built 2026-10-24 night, finding 96"): a linked cluster that disagrees with itself about the dates stands when one of
its records agrees with the string's dates (the whole heading as written agrees by its own; an undated linked record
vouches for nothing); the conflicting record is set aside, the agreeing one carries the string as a single, both join. Expect about ninety of finding 93's queued strings back among
the singles ("Agar, Eileen, 1899-1991" on LoC's heading, "Kelly, Felix, 1917-1994" on ULAN's), so queued near 3,740
rather than 3,830.

**Built 2026-10-24 night from wy2aqs's second pass, measured on k22erz** (kept for the record; doc 10 7.6 "Built 2026-10-24 night,
finding 95"): the placeholder of a string awaiting review carries nothing. Minted with the string's own lifespan and
qualifier, it came back in the second pass as a store candidate whose dates agreed and took the string as a single: 265
strings in wy2aqs, finding 93's seventeen among them (the second Zaha Hadid stood at the run's end by this route), and
about thirty in every run since the second pass was built. Expect queued near 3,830 (the 265 and the thirty back on the
desk), single near 2,239, the second pass settling about 300.

**Built 2026-10-24 night from bp8unt's evidence, measured on k22erz** (kept for the record; doc 10 7.6 "Built 2026-10-24 night,
finding 94"): only a post-nominal (Bt, Esq, Kt, KBE, RA ...) comes off the end of the given names;
"Keeling, William Knight, 1807-1886" had read as "Keeling, William" with the honorific Knight and been accepted to LoC's
sea captain of the name. The leading position, counted over the PMC strings the same night: seven titles (Lord, Dom,
Major, Prince) and two forenames ("Arnaud, Dean Leopold", "Mandle, Earl Roger"), so the table's `forenamesToo` list
(Dean, Earl) keeps those at the head of the given names; the direct-order rows were all bodies and places, already kept
whole. Also from the evidence, noted and not built: "Charlton, Alan, 1948" is queued because
LoC's undated "Charlton, Alan" now carries finding 88's dates and agrees; finding 75's veto could still fall on a record
dated only by finding 88 when a sibling of the same source agrees on its heading's own dates (three strings in bp8unt's
diff: Charlton, Clatworthy, Richards).

**Built 2026-10-24 night from bp8unt's method diff, measured on wy2aqs** (kept for the record; doc 10 7.6 "Built 2026-10-24 night,
finding 93"): a namesake vetoed on a dates conflict is the desk's, not a mint, when it is the project's own entity of
the name or its source's one exact record of the name, lifespans proper on both sides (working dates keep finding 75's
policy). Finding 88's new dates had minted seventeen accepted strings, "Hadid, Zaha, 1950-2006" a second Zaha Hadid
among them. Expect the seventeen back as queued (minted -> queued in the diff) and a few older mints with them.

**Measured 2026-10-24 night, run bp8unt** (doc 10 7.6 "Measured ... bp8unt"): findings 88 to 92 together; queued 3,488
-> 3,477, minted -94 (finding 90 reached 96 houses, not 24), finding 91's "Bedford (England)" and "Chester (England)"
votes again, finding 92's reasons self-explaining, finding 88 ten votes for and seventeen mints against (finding 93).
The evening's correction of finding 90's walk stands but its diagnosis was wrong: the slowdown was LoC's index after
finding 88's write (the GIN pending entries a vacuum folds in, as the store's loaders do after every load), not the
walk, which cost under ten seconds.

**Built 2026-10-24 late afternoon from rkjzag's stored evidence, measured on bp8unt** (kept for the record) (doc 10 7.6 "Built
2026-10-24 late afternoon"): finding 91 (the whole heading as written breaks a tie among two-source place groups on a
qualified string: "Lincoln (England)" is TGN's Lincoln with LoC's heading, not Lincolnshire through its variant); finding
92 (the evidence says when prominence stands aside for a project entity outside the tie, and lists every group at the top
score and every group with a project entity, twelve at most, where it listed five: "Sheffield" had shown five American
groups and no English one). Expect "Lincoln (England)" and the other qualified English towns that went vote -> queued
in rkjzag back as votes where the LoC heading is the string, and "Sheffield" queued with the entity named.

**Built 2026-10-24 afternoon from rkjzag's samples and method diff, measured on bp8unt** (kept for the record) (doc 10 7.6 "Measured
... rkjzag"): finding 89 (prominence checks the project's entity before finding 35 lets it break a tie: "Orkney" had
gone to the legacy "Orkney (Sask.)" over Scotland's; now the desk's); finding 90 (finding 66's veto needs a known place
on the candidate's side outside the qualifier's chain: "Arundel Castle (Arundel, England)" is not elsewhere than
Sussex, Kildare is elsewhere than Dublin; 24 Sussex, Glamorgan and Devon houses had been minted). Expect the 24 back
to queued or single, and "Orkney" queued.

**Built 2026-10-24 midday from t629cj's method diff and the TGN rows, measured on rkjzag** (kept for the record) (doc 10 7.6 "Built
2026-10-24 midday"): finding 87 (several TGN records of a qualifier's name at county level or above: the highest level
wins, records sharing the chain above them resolve to it, and the home-place filter decides only when it leaves
something; "Newbridge (Dublin)" is placed in Ireland and vetoes Kildare's, "Venice (Italy)" is not a person); finding
83's regex case-insensitive for date words ("Bell, Trevor, B. 1930"); finding 84's store filter withdrawn ("Harewood
House (Leeds)" keeps the project's "(England)") and its widening kept apart from the placement ("Statens Museum for
Kunst (Copenhagen, Denmark)" keeps the project's "(Denmark)"); a nation from a label's own qualifier is not a
placement ("National Maritime Museum (Great Britain)" against "(London)" votes again), and "Great Britain" and "United
Kingdom" are one token. Expect the five to come back, and the 17 Royal Academy Winter Exhibition headings and the New
York strings to be read in the diff.

**Built 2026-10-24 from t629cj's settled lines, measured on rkjzag** (kept for the record) (doc 10 7.6 "Measured ... t629cj"):
finding 86, a tie for the project's-entity tie-break (35) and for prominence (85) is among groups at the top score
only, not at any acceptance score: "Münster" (the German city, exact at 1.00 with LoC's heading) had gone to the
project's "Munster (Ireland)" at 0.97 through its folded umlaut. Expect "Münster" queued.

**Built 2026-10-24 while the run went, measured on rkjzag** (kept for the record) (doc 10 7.6 "Built 2026-10-24, finding 85"):
prominence for the famous-name ties among places, the Wikidata index's first use: among two-source groups tied with no
project entity among them, the group whose Wikidata item has 20 or more sitelinks and double the next is taken as a
vote. Expect keywords:sub's "Sheffield", "Parma", "Durham", "Kildare", "Virginia" and "Williamsburg" to settle or be
declined on their numbers, "Cambridge" declined (England's against Massachusetts'), and the keywords:sub queue (153) to
fall; `decisions --context keywords:sub --method vote` with "prominent" in the reasons shows the settled ones.

**Built 2026-10-24 morning from the two store checks, measured on t629cj** (kept for the record) (doc 10 7.6 "Built 2026-10-24
morning, finding 84"): in any context where the string carries a qualifier, a store entity is placed through its TGN
equivalent when its label says nothing ("Lincoln, Neb" is in Nebraska), a label's county is widened to its ancestors
("(Northamptonshire)" is in England), and an entity placed elsewhere is not taken. Expect "Lincoln (England)" and
"Newbridge (Dublin)" to leave the store stage and meet the indexes (LoC "Lincoln (England)" exact-single, most likely).

## 2026-10-23

**Decisions taken by the owner on 2026-10-23:** decision 16 (the lone heading placed in the home place) to the desk;
the two below are closed and kept for their queries.

14. *"Peers"*: finding 63 was built for it and it is still queued, so a fourth group the printer does not show
    stands beside AAT's concept and TGN's two hamlets. The owner runs: `select jsonb_pretty(d.evidence) from
    decisions d join source_strings s on s.id = d.source_string_id where d.run_id = 'run-20261022-141247-hspbdg'
    and s.context = 'keywords' and s.raw = 'Peers';` and pastes the groups; the rule is then widened or the string
    is the desk's. Run 2026-10-22: the fourth group is LoC's "Peers (Musical group)" at 0.85, which the rule
    counted as a rival of another source. Fixed that evening: only exact records count on either side; the
    lookalike is finding 48's business. Closed.
16. *A lone heading placed in the home place* (doc 10 7.6 "Measured ... ygjx75": "Ogmore Castle" against LCSH's
    "Ogmore Castle (Wales)" at 0.85, its only candidate; "Anglesey Abbey" against LCSH's "Anglesey Abbey (Lode,
    England)"): the proposed rule makes a qualified heading exact on the bare name when its qualifier places it
    inside the project's home place and it is its source's one record of the name; "Hall (Germany)" stays a
    lookalike and two home-placed records ("Richmond (England)", "Richmond (London, England)") stay the desk's. Count
    first, the owner runs (the lone shape, which the rule would accept as exact-single):
    `with q as (select d.id, ss.raw, ss.context, d.evidence from decisions d join source_strings ss on ss.id =
    d.source_string_id where d.run_id = 'run-20261023-103032-ygjx75' and d.method = 'queued' and
    ss.context in ('keywords', 'keywords:head', 'keywords:sub')), members as (select q.id, q.raw, q.context,
    m->>'source' as source, m->>'label' as label, (m->>'score')::numeric as score, (m->>'veto') is not null as veto
    from q cross join lateral jsonb_array_elements(q.evidence->'groups') g cross join lateral
    jsonb_array_elements(g->'members') m), lone as (select id from members where not veto group by id having
    count(*) = 1) select m.source, m.context, count(*) as strings, (array_agg(m.raw || ' ~ ' || m.label order by
    m.raw))[1:5] as examples from members m join lone l on l.id = m.id where not m.veto and m.source in ('lcsh',
    'loc') and m.score >= 0.85 and m.score < 0.97 and m.label ~
    '\((.*, )?(England|Wales|Scotland|Northern Ireland|Great Britain|United Kingdom)( : [^)]*)?\)$'
    group by m.source, m.context order by strings desc;` (no `d.valid`: an undone run's decisions are invalid but keep
    their evidence; the first attempt, with it, returned 0 rows on 2026-10-23.) Run 2026-10-23: 43 strings, but 35 of
    them qualified strings whose county qualifier the ancestors lookup failed to resolve (TGN's variant "Devonshire",
    a town before the county, "&"): finding 77, built, doc 10 7.6 "Decision 16's count". The bare shape is about
    eight strings ("Brotherhood of Ruralists", "Pwllmeyric", "South Staffordshire", "West Country", "Ogmore Castle");
    the owner's decision, 2026-10-23: the desk. Closed; the bare shape is the desk's, finding 77 covers the rest.

**Built 2026-10-23 evening from fk53p7's settled lines, measured on t629cj** (kept for the record) (doc 10 7.6 "Measured ...
fk53p7"): finding 83, in the agent parser: a trailing date segment that opens with name words ("Milton, John
1608-1674", the comma before the dates dropped) is the forenames and the dates, not a date segment that swallows the
forenames; nine headings had been accepted on the surname alone onto the project's surname-only legacy entities
("Milton", "Gander"). Expect the nine to come back queued or to find their dated records.

**Measured on fk53p7, 2026-10-23 evening** (kept for the record): findings 81 and 82 took 59 queued strings, the second
pass (finding 51) 293 of 3,896 reconsidered: "Cornwall" and its kind in keywords:sub to the place entities, the dated
keywords names onto the project's own undated entity of the name, ULAN-LoC votes the project's entity joined. Two
matches to check in the store (the queries below): "Lincoln (England)" to "Lincoln, Neb" and "Newbridge (Dublin)" to
"Newbridge, Co. Kildare", both passed the store stage's qualifier check, so the entity's placement or its label is
wrong.

**Built 2026-10-23 from eetp4h's samples, measured on z5vp74** (kept for the record): finding 79 (a
source's lone exact record dated without conflict joins the record another source dates as the string does: ULAN's
"Bolton, James" 1699~-1799 beside LoC's agreeing "active 1775-1795"); finding 80 (a dated heading that is a concept,
period or event whole in any index is not a person: "World War, 1939-1945"). Expect a few more votes among the dated
names and the dated topical headings of keywords:head to settle on LCSH. Finding 80's first build looked the heading
up without a source and scanned the table for every dated keywords string (the afternoon's run slowed to a crawl);
fixed the same afternoon to the per-source union query, so a run begun before that commit is slow but right.

**Built 2026-10-23 from p9g534's samples, measured on eetp4h** (kept for the record): finding 78 (a
name that is the heading written shorter is the heading, not a variant-only match: "Horlor, George W" of "Horlor,
George William"; the matcher expands a fuller form into its initials: "Carwitham, J. (John)" is "Carwitham, John";
and finding 40's two-bodies join works in keywords when both records are bodies by their own class: "Galleria Spada
(Rome, Italy)"). Expect some of the 35 exact-singles finding 74 took back to return, and a few keywords votes.

**Built 2026-10-23 from decision 16's count, measured on eetp4h** (kept for the record): finding 77
(the qualifier's TGN ancestors through variants, every segment and "&" as "and": "Arlington Court (Devonshire)",
"A-la-Ronde (Exmouth, Devonshire)", "Broughton House (Dumfries & Galloway)"; about 35 queued keywords strings). If
the rerun in progress started before this commit it does not have it; the following one does.

**Built 2026-10-23 from ygjx75's samples, measured on p9g534** (kept for the record): finding 74
(a record exact only through a variant label is not its source's record of the name for the lone-record rules:
"Morgan, John Lester"); finding 75 (a string with working dates against a source's one record whose lifespan holds
them is that record: "Dodd, Phyllis, op 1959"); finding 76 ("Hall, ?" is "Hall"). Finding 74 must be in before
finding 26's rerun, or the rerun joins "Morgan, John Lester" to the dated ULAN record.

**Built 2026-10-23 morning, finding 26 (working dates), measured on p9g534** (kept for the record; the LoC index's
working dates were written by SQL on 2026-10-23, and a `load-loc` reload writes the same): "fl. 1775-1795",
"active 1773-1789", "op 1739" and a lone "1730?" are working spans (born no later than the start, died no earlier
than the end; `Lifespan.IsWorking`), read from the string by the reading and from LoC headings by the loader;
namesakes whose working dates cannot belong to one working life conflict ("Morgan, John, 1823-1886" against "active
1635"; "fl. 1775-1795" against "active 1840-1876"), the same working dates agree, and a working span never dates a
record for the single-record rules. Expect the dated-name residue in persauthorfull and keywords to move: vetoes
clearing namesakes, a few more exact-singles and votes.

## 2026-10-22

**Decisions taken by the owner on 2026-10-22:** the Agent parser as an objective (objectives 2 and 6, section 7 item
34); prominence waits for the Wikidata extract; findings 35, 40, 48 (concepts and places), 60 and 63 yes, all built;
finding 32 to the desk; the bare TGN-only namesakes and "Cornwall" in keywords:sub closed as run order (finding 51);
"Thomas, Thomas" explained by ULAN's class (finding 64 built). Yesterday's are in doc 10 section 13 and section 7.6.

**Built 2026-10-22 evening from gh3u6n's samples, measured on ygjx75** (kept for the record): finding 69 (a string placed in a known place is not a person: "Newcastle (Bridgend, Wales)");
finding 70 (a ULAN label's or a store entity's own place parenthetical places it whenever the string has a qualifier:
"Hampton Court (Richmond upon Thames, London, England)"); finding 71 (the manifest's `homePlace`, "United Kingdom"
for PMC, resolves a county name TGN knows in several countries: "Essex"); finding 72 (two sources' one record each of
a dated name, neither at odds with the dates, join: "Carwitham, John"); finding 73 (a firm of two names is not a
person of two names: "Adams & Dart"). Expect keywords down by the county-qualified houses and the dated names, and a
few more minted.

**Built 2026-10-22 evening from hspbdg's samples, measured on gh3u6n** (kept for the record):
finding 68 (the exact-single rule reads the best group that is not the project's own placeholder: "E & H Lumley");
finding 42 (a one-word firm name is exact against a record plainly a firm: "Remondini (Firm)", "Macmillan, Inc.");
finding 65 (a window of possibility holding the string's dates is undated for finding 24: "MacDonald, Biddy");
finding 66 (a qualifier TGN knows as a county or above vetoes records placed elsewhere: "Hampton Court
(Herefordshire)" minted); finding 67 ("West Yorkshire" holds "Yorkshire"). Expect publisher and corpauthor down by
the one-word firms and the placeholders, keywords by the dated names and the county-qualified halls, minted up a
little where finding 66 clears namesakes.

**Where the cycles stand** (written 2026-10-22 evening; superseded by the stopping criterion of 2026-10-26). The stopping point the assistant expected (around 4,000 to 4,500 queued, a sample of
ten yielding no new rule) is close: hspbdg's samples gave five fixes, but three of them were corrections to the
day's own rules, and the queues are now dated names waiting on finding 26 (working dates), famous-name place ties
waiting on Wikidata, bare surnames and small firms for the desk, and headings LCSH does not hold whole, which are
the project's own concepts. After the next run, one more reading; then the levers change: finding 26, the Wikidata
extract, the second pass (finding 51), the 2024 shadow, the LUX export, the Wellcome instance.

## 2026-10-19 to 2026-10-21: the open items as they were listed

The plan's "Open items from the day" (item 33, 2026-10-19), as it stood on 2026-10-26: the struck items are done,
the measured ones carry their numbers, and the ones still open are restated by area in the plan's section 7.

**Open items from the day, in rough order:**
- Store: the entity side of a run took 12 of the 19 minutes (store stage 738 s; 968 s on 2026-10-20 with 9,437 part
  strings more): plan it on the real store as the
  authority side was. Turn off Npgsql's infinity conversion (year 1 became -infinity; LoC n82239358). The
  reconcile report should split accepted into vote and exact-single. A run that dies should be marked
  interrupted at the next start, not sit as "running or interrupted".
- ~~Loads: LCSH, then TGN.~~ Both loaded 2026-10-19 (lcsh 513,362; tgn 2,991,010); five sources, 14.5M records.
- ~~Home vocabularies per context~~ (built 2026-10-20 with the compound shape: `home: lcsh` on the keyword contexts,
  `Reconciler.JoinToHome`; measure on the next run). The evening shadow (run-20261019-195509-a2wv6z, 2000 strings, 9 disagreements)
  had one that is design rather than data: "Juvenile literature", which the 2024 process linked to LCSH
  sh85071184, was accepted on AAT "children's literature" alone, because lcsh was not yet in the manifest. With
  lcsh in play the two become rival groups and the string is queued, and so will most keywords: AAT and LCSH both
  hold a term for most library subjects and never link to each other. A library catalogue's keywords are LCSH
  strings, so the context should name its home vocabulary (keywords: lcsh first, aat as an equivalent to carry
  when its exact term agrees), and the reconciler should treat a home-vocabulary exact match as decisive while
  recording the other vocabulary's exact term as an equivalent rather than a rival. Needs a manifest field on
  ContextRule and a grouping rule; measure on the keywords context after the rerun.
- The other eight disagreements in that shadow: four were the 2024 process's own errors (Claude Flight linked
  to Edith Lawrence, Dublin City Council to its Culture Company, Sir Charles Lock Eastlake to his nephew,
  Stoke-on-Trent's museum to Carlisle's) and four were 2024 lumpings of a body into its parent or successor
  (the NGS trustees into the NGS, RCHME into English Heritage, the Fine Arts Museums of San Francisco into the
  de Young, the Arts Council Gallery into the Hayward). The new answers are the bodies the strings name,
  checked against the ULAN records. Whether PMC wants the lumping is an editorial choice for the desk; an
  override expresses it. No disagreements at all on persauthorfull in the 2000.
- Audit: check entities against their LoC records as well as ULAN; report ULAN's person-typed corporate bodies
  (1,552) and stale LUX ids; the reports-outward step (doc 12 step 5) sends the ULAN findings to Getty.
- Measure again: a shadow sample after today's stricter date agreement, and the human sample through the desk's
  "review single-source acceptances".
- Per-context redo (for the jobs step, noted 2026-10-20): a change to one context's rule today costs a full
  undo and a twenty-minute corpus rerun. Wanted: `redo --context place [--method minted]`, which invalidates the
  valid decisions matching the filter, removes the provisional entities only those decisions held, and
  reconciles those strings again; the same operation is a job on the runs page. Constraint found 2026-10-20:
  equivalents carry the run id, not the decision id, so a redo by context cannot take back the ids the other
  contexts' decisions added in the same run, and the entities it leaves aligned would answer at the store stage
  and pollute the measurement. Either equivalents get a decision id (schema change) or the redo is measured
  with the store hidden, as the shadow is.
- ~~The Align tool reads the sources from the project's saved manifest but the context rules from the code's PMC
  default~~ (done 2026-10-20: both from the saved manifest, a "manifest:" line on every run saying whether it
  still equals the library rules, `manifest --use-default`, and the project page's "In effect now" sentence).
- The desk's strings from decision 17's count (2026-10-24): "Clayton" (keywords:head) matched to "Clayton,
  Victoria, Australia", "Lincoln" (keywords:sub) to "Lincoln, Neb", "Stratford" (keywords:sub) to "Stratford,
  Va.", each the project's one entity of the name; overrides or new entities at the desk. And a desk pass over
  legacy entities whose class disagrees with their label ("Crimean War, 1853-1856", the two World Wars,
  "Americans", "Archaeology" imported as Place). Legacy duplicates among places (2026-10-24): two aligned
  "Washington" entities, and two aligned "Sheffield" entities (place/c4c4mbm7 with VIAF 133706141, place/djtugwgt
  with Wikidata Q42448, the English city, and VIAF 124322655; neither with TGN or LoC), which hold "Sheffield" in
  keywords:sub at the desk; merge-duplicates, or the desk, and the crosswalk use of the index (item 3 (c)) would
  join the second to the English TGN and LoC group.
- ~~"Keeling, William Knight, 1807-1886" read as "Keeling, William", "Knight" taken off as an honorific~~ (finding 94,
  2026-10-24 night; the leading position counted the same night: "Arnaud, Dean Leopold" and "Mandle, Earl Roger"
  kept whole by the table's `forenamesToo`).
- Parser gaps from the 2026-10-20 minted samples (also doc 10 section 7.6 item 6): "The Hunterian" and "Hunting
  Art prizes" read as Person; ~~"McSloy, Tom, op 1946" (a working date written "op")~~ (finding 26, 2026-10-23);
  "Mainz/Rhein" (a slash variant for name-forms). From p9g534 (2026-10-23): "S. W. [(Simon Wilson)] (editor)"
  read as "S. W." with the bracketed fuller form dropped; a bracketed parenthetical of capitalised words after a
  name of initials is the name's fuller form (doc 10 7.6 "Measured ... p9g534"). From fk53p7 (2026-10-23):
  "Trent)" in keywords:sub, a fragment with an unbalanced bracket from a split heading (set it aside, or rejoin
  it to the heading it came from); "Royal Academy of Music (London, England : 1719-1728);" with a trailing
  semicolon; "Royal Collection (London)" against LoC's "(Great Britain)", a body's qualifier being its seat
  (the qualifier walk could place a city in its country). ~~"Milton, John 1608-1674"~~ (finding 83, built
  2026-10-23 evening). The corpauthor rule drops a parenthetical ("Boughton House (England)") without reading it
  as a qualifier, so the store stage compares no placement there (2026-10-24; finding 84 applies where the
  qualifier is read). "L (colonnade)" in the place field (t629cj), a fragment minted as "L, colonnade". ~~From qr7fbx (2026-10-21, finding 26): "Bolton, James, fl. 1775-1795" and "Goldsmith,
  Oliver, 1730?" read undated by the MARC profile; LoC's "Bolton, James, active 1840-1876" undated by the loader~~
  (built 2026-10-23: working spans, doc 10 7.6 "Built 2026-10-23"; "op 1946" with them).
- Workbench step 3 (jobs): runs, loads and indexes pages (authority_sources is the indexes table), a schedule,
  the counters list; step 4 as extended by doc 14 section 4 (sources and uploaded dumps, the profile job,
  contexts namespaced by source, role routing, mapping tables as overrides, the brief's tables imported as
  credited overrides).
- Strings made of parts (doc 10 section 7.6, designed 2026-10-20 from the minted samples: compound headings,
  place lists, qualified places): qualified reading first, then derived strings (list shape for places), then
  the compound shape for keywords with the home-vocabulary rule. Then the remote sources (3b), LUX self-echo
  first. Measured baseline 2026-10-20 (run-20261020-090207-x7q3sw, all five sources): accepted 1,468 (vote 412,
  exact-single 1,056), queued 6,674, minted 26,594; LCSH alone moved ~650 strings out of minted. Measured
  again 2026-10-20 with the qualified and list shapes built (run-20261020-100906-ccv3h8): accepted 1,632 (vote
  531, exact-single 1,101), queued 7,005, minted 25,866, 404 lists as 160 new parts; place minted 931 -> 203.
  Numbers and the two findings in doc 10 section 7.6 "Measured". Both built and measured the same day
  (run-20261020-112520-sxyxbc: place single 44 + vote 98, minted 198, legacy LoC places gaining TGN ids); the
  state and province abbreviations ("Secaucus (N.J.)") then read as names, to measure on the next run. The
  compound shape with the home vocabulary built the same evening (doc 10 section 7.6 "Built ... (evening)") and
  measured (run-20261020-124120-aqn6dz): keywords minted 17,849 -> 3,033, composites 15,749 over 9,437 part
  strings (keywords:head 7,741, mostly dated personal names; keywords:sub 1,536); accepted 4,827, queued 8,657,
  minted 12,287; store stage 968 s. Seven findings in doc 10 section 7.6 "Measured ... aqn6dz", of which the
  "Dance" person bug and the report wording were fixed that evening. The rest, in order of value:
- ~~LCSH subdivision records (doc 10 7.6 aqn6dz finding 2)~~: built 2026-10-20 night (doc 10 7.6 "Built ...
  (night)"): the loader keeps `collections`, `ContextRule.Collections`, `Reconciler.PreferCollections`, PmcDefault
  keyword contexts. To measure, the owner: reload lcsh (`load-loc <subjects file> --vocab subjects --version <as
  before>`, the same file as 2026-10-19), `manifest --use-default`, `undo-run --run run-20261020-124120-aqn6dz`,
  `reconcile`; expect keywords:sub queued (632) to fall and "Catalogs", "Diaries", "20th century" to be accepted on
  LCSH, "Catalogs" carrying AAT. The first attempt (run-20261020-140820-q7jhh7) decided every part string twice,
  because part rows outlive an undo and the main loop reached them after their parents had decided them; fixed
  (RunAsync passes over a string already decided, and says how many). Measured on run-20261020-150054-tzm64p (doc
  10 7.6 "Measured ... tzm64p"): keywords:sub queued 632 -> 581, vote 46 -> 88; the rule works where it applies,
  and what remains queued is AAT's qualified terms (finding 5, next) and TGN place namesakes (below).
- ~~AAT qualified terms (finding 5)~~: built 2026-10-20 night (doc 10 7.6 "Built ... finding 5"): `BareTerm` in
  the AAT loader, `JoinToHome` decisive. To measure, the owner: `load-getty <the aat files> --vocab aat` (the same
  files as before), `undo-run --run run-20261020-150054-tzm64p`, `reconcile`, `decisions --run <id> --context
  keywords:sub --limit 10`; expect "Catalogs", "20th century", "21st century", "Biography" accepted (vote with AAT
  carried, or exact-single), "Private collections" accepted on LCSH with AAT's two set aside. No manifest refresh.
- Place agreement by placement (finding 9, doc 10 7.6 after finding 5's Built paragraph; the largest class in the
  owner's exports: 248 of 843 queued place-like strings have one live exact TGN record and are queued because
  LoC's qualified heading "Abbeyleix (Ireland)" scores 0.85 beside it): compute `Candidate.Placement` for every
  candidate and generalise placed-through to any string, so a candidate whose placement sits inside exactly one
  other-source candidate's placement joins it and TGN and LoC vote together. Confirm first, the owner runs:
  `with q as (select d.id, ss.raw, d.evidence from decisions d join source_strings ss on ss.id =
  d.source_string_id where d.run_id = 'run-20261020-150054-tzm64p' and d.valid and d.method = 'queued' and
  ss.context in ('place', 'keywords:sub')), members as (select q.id, q.raw, m->>'source' as source, m->>'label' as
  label, (m->>'score')::numeric as score, (m->>'veto') is not null as veto from q cross join lateral
  jsonb_array_elements(q.evidence->'groups') g cross join lateral jsonb_array_elements(g->'members') m), single as
  (select id from members where source = 'tgn' and score >= 0.97 and not veto group by id having count(*) = 1)
  select m.source, round(m.score, 2) as score, count(distinct m.id) as strings, (array_agg(m.raw || ' ~ ' ||
  m.label order by m.raw))[1:3] as examples from members m join single s on s.id = m.id where not m.veto and
  m.source <> 'tgn' group by m.source, round(m.score, 2) order by strings desc;` Confirmed 2026-10-20 (doc 10
  7.6 "Confirmed"): loc 0.85 on 148, store 1.00 on 59, store 0.85 on 41, loc 0.90 on 39, loc 1.00 on 25, lcsh 0.85
  on 12, another class 25; finding 9 reaches about 226 of 248. Build on the owner's word, with finding 10.
- Finding 10, the project's one bare entity of the name (59 strings: "Adelaide, South Australia" beside the
  project's "Adelaide"): in a qualified reading with a placed candidate, a store entity exact on the name with no
  placement of its own, the only store entity of that name, joins the placed group. Build with finding 9.
- "Outvoted rivals" (owner's decision; doc 10 7.6 "Confirmed"): at a tie at acceptance score, a group carried by
  two independent sources beats a rival carried by one; two two-source groups stay queued. Reaches "Finance" and
  "Aberdeen" shapes. Measure after finding 9.
- Place-type preference for the nation shape ("Canada", "England", "China": TGN's nation beside hamlets, and LoC's
  heading unqualified): join an unqualified LoC heading to TGN's record of the highest level among namesakes of
  differing type. Design after finding 9 is in; the exports hold the type combinations.
- ~~AAT's spans of time as Period (finding 11)~~: built 2026-10-21 (the design's facet was wrong, checked against
  vocab.getty.edu: the centuries sit under "dates (spans of time)" in the Associated Concepts facet, and the loader
  types those by parent string). Needs the owner's aat reload before the rerun.
- TGN place namesakes among subdivisions and places ("Canada", "England", "Cornwall", "London", "Kent", "Norfolk",
  "Austria": 8 of 15 sampled queued subdivisions): the place-type preference item. TGN's `placeType` is in each
  record's data (an AAT URI). Measure first, the owner runs:
  `select ss.raw, string_agg(coalesce(t.label, r.data->>'placeType'), ' | ' order by t.label) as tgn_types from
  decisions d join source_strings ss on ss.id = d.source_string_id cross join lateral
  jsonb_array_elements(d.evidence->'groups') g cross join lateral jsonb_array_elements(g->'members') m join
  authority_records r on r.uri = m->>'uri' and r.source = 'tgn' left join authority_records t on t.uri =
  r.data->>'placeType' where d.run_id = 'run-20261020-150054-tzm64p' and d.valid and d.method = 'queued' and
  ss.context in ('place', 'keywords:sub') and (m->>'score')::numeric >= 0.97 and (m->>'veto') is null group by
  ss.id, ss.raw order by ss.raw;` (one row per queued string with its live exact TGN namesakes' types; the
  design follows from which type combinations recur).
- Hyphen and space in keys (finding 8): "Stage setting and scenery" does not retrieve LCSH's "Stage-setting and
  scenery" because keys keep hyphens. Equating them needs the index rebuilt: `StringKey.Normalise` with hyphens as
  spaces and a full reload of all five sources, so it waits for the next full reload.
- Place drift between aqn6dz and tzm64p with no rule change on places (exact-name 146 -> 128, vote 116 -> 125,
  minted 198 -> 204): undo and redo are not exactly idempotent on the store side; look at it with the store-stage
  work.
- The `decisions` printer shows three groups of three members; order tied groups with the context's home source
  first, or print the home record always, so "Dance" and "Catalogs" show their LCSH record.
- Dated string, undated namesake (finding 3; owner's decision owed): when the string's dates agree with a
  record's, veto the same source's records that have no dates ("Doyle, Richard, 1824-1883" vs LoC's undated
  "Doyle, Richard"). Measured 2026-10-20 (ceiling, run aqn6dz): keywords:head 754, persauthorfull 29, publisher 50
  queued strings with a date-agreeing record. The assistant recommends making it policy (doc 10 7.6, after
  finding 7: LoC's own uniqueness rule says the undated namesake is another person); not built until the owner
  says so.
- ~~Mis-keyed compound separator (finding 4)~~: built 2026-10-21 in `StringReading.Read` (a lower-case part
  rejoined with one hyphen; 101 of 1,536 subdivisions began in lower case); the rerun measures it in keywords.
- AAT qualified terms (finding 5): index the AAT term without its parenthetical qualifier, qualifier kept as
  placement, so "dance (performing arts genre)" is exact on "dance" and the home rule carries it. Loader change
  and aat reload.
- Still to come for compounds: export as coordinated concepts (7.5 item 2), the entity page listing a heading's
  parts and the desk showing a part's parents (7.5 item 4). ~~Whether `unrec_` identifiers are kept~~: kept, the
  owner's decision 2026-10-21, built that day.
- ~~"Placed through" (doc 10 section 7.6 finding 1)~~ and ~~the `single` method (finding 2)~~: both built
  2026-10-20 after the owner's yes; the rerun measures them (expect place votes up, place minted down, the
  legacy LoC-identified places gaining TGN ids rather than duplicates).
- Shadow of run ccv3h8 (run-20261020-111213-rpb925, 2000 strings): Agree 1,022, Disagree 4 (three already
  classified: the de Young lumping, the Eastlake nephew, the Carlisle museum; the fourth, "Queen Victoria
  Museum" read as "Victoria Museum", was the agent parser stripping a title from a body's name, fixed the same
  day), OldOnly 100, Unverifiable 17. No place string agreed or disagreed: the 2024 places carry VIAF, Wikidata
  and LUX ids, never TGN, so they are Unverifiable where the new run accepted TGN; a place shadow needs the LUX
  self-echo (3b) or a Wikidata-to-TGN bridge to say anything. Among the queued places: "United States", "Spain",
  "Ontario" meet a TGN namesake at 1.00 (a hamlet or a county with the nation's name); TGN's place type is in
  the records' data and a bare string could prefer the nation or region over an inhabited place of the same name,
  to measure before building. "Dunedin" and "Passau" (city vs Landkreis) are genuine desk work.
- Parser gap, the hyphenated "Country-City" form: "Portugal-Lisbon", "Italy-Vercelli", "Spain-Madrid",
  "England-Coventry" were minted (4 of 92 place strings in the rpb925 shadow, all OldOnly). A qualified context
  could try the whole string first and, when no index has it and it splits on one hyphen into two capitalised
  parts, read it again with the first part as the qualifier ("Lisbon" placed by "Portugal"). Hyphenated names
  proper ("Clermont-Ferrand", "Saint-Denis") survive because the first lookup finds them; three-part names
  ("Stoke-on-Trent") are never split.

**Status review, 2026-10-17** (as written then; the leftovers are in the plan's section 7):

Status review (2026-10-17): Phases 0-3 are complete and live; Phase 2's leftovers are closed except benchmarks.
Remaining, in rough order of value:

- Phase 2: `interpret` over the server's capture file once the API key is in the server's `.env`;
  benchmarks; `during: Period` with PeriodO URIs on TimeSpans; PeriodO narrowing (place, authority) as profile settings.
- Phase 4: the items listed above; the backup scripts exist and need installing on the server (09-hosting.md section 8).
- Housekeeping: the axe accessibility lint; renaming `de-pmc` to `main` is a deliberate later sweep (19 references
  across CI, compose, the trainer's base branch, docs and site links).
- The owner's: filing upstream issues (docs/upstream-issues.md), open question 7 (PMC strings), NuGet when ready.

## 2026-10-13 to 2026-10-19: before the reconciliation cycles

The plan's "First concrete steps" as they were struck off, items 1 to 33 (item 34, the Agent parser as a first-class output, is open and in the plan's section 7).

1. ~~Commit `docs/` to `de-pmc`.~~ Done 2026-10-13.
2. ~~Phase 0 restructure.~~ Done 2026-10-13 (`src/`, `tests/`, `tools/`, `linked-art-net.slnx`, build props, CI).
3. ~~`LinkedArtDate` struct + tests.~~ Done 2026-10-13 (73 tests incl. FsCheck properties).
4. ~~Corpus schema + `seed/py-datetime.json` + `seed/pmc-outputs.json`.~~ Done 2026-10-13 (37 + 91 entries).
5. ~~`tools/SchemaInspector` + contract test.~~ Done 2026-10-13. Gap at baseline: 28 missing properties,
   913 extra properties, 3 unmapped classes (see `docs/model-gap-report.md`).

6. ~~Phase 1 step 3: class hierarchy.~~ Done 2026-10-13. 40 schema classes plus InformationObject, zero missing properties, six
   documented site-compatibility extras (D15), 118 site examples still validate.

7. ~~Phase 1 step 4: central serialisation.~~ Done 2026-10-13. `LinkedArtJson` (strict and tolerant
   options, empty-collection omission, relaxed escaping), `LinkedArtObjectConverterFactory` (reads by
   `type`), `LinkedArtTypes` registry. All 118 cached site examples read strictly and round-trip.
   Property order stays attribute-based (a central table added nothing the attributes don't).

8. ~~Phase 1 step 5: vocabulary registry.~~ Done 2026-10-13. `vocabulary/{aat,tgn,ulan}.json` (127 + 4 + 6
   terms) -> `tools/VocabGen` -> `Aat.g.cs`, `Tgn.g.cs`, `Ulan.g.cs`; typed terms (`Aat.Oil` is a Material,
   `Aat.English` a Language); aliases for the site's inconsistent labels; no inline AAT ids remain in
   the examples; tests keep JSON and generated code in sync.

9. ~~Phase 1 step 6: fluent API v2.~~ Done 2026-10-13. `tools/FluentGen` generates `With{Property}` helpers
   for every model property (params append, lambda-configured child, scalar set), keeping the chain's
   static type; shared properties get generated `IHas…` interfaces. Hand-written `WithName`, `WithIdentifier`,
   `WithTimeSpan(year)`, `AsReference`; TimeSpan factories no longer set labels; label-nulling patches
   removed from the examples.

10. ~~Phase 1 step 7: examples as a library.~~ Done 2026-10-13. `LinkedArtNet.Examples` library with
    `[LinkedArtExample]` methods, `LinkedArtNet.Examples.Tests` (site match, schema parity, round-trip,
    coverage), `tools/ExampleManifest` (crawl, fetch, coverage, diff, validate), `examples/manifest.json`
    (183 site examples), `examples/coverage.md`, `SiteIssue` for five id collisions, `docs/upstream-issues.md`
    (38 site examples invalid against the 1.0 schemas, 20 distinct discrepancies). Model gained the site's
    extras needed to read all 183 examples (`Transfer`, `Right.applies_to/dimension/part`,
    `Currency.notation`, `Group.members_exemplified_by`, `MonetaryAmount : Dimension`, `Period.part_of`).
    123/183 implemented, 122 validated.

11. ~~Phase 1 step 8: fill the gaps.~~ Done 2026-10-13. 183/183 site examples implemented, 182 validated, 3
    blocked by site id collisions (`SiteIssue`). New topics: RequiredTerms, Auctions, Concepts, Events and one
    class per provenance sub-page. Four registry labels now follow what the site emits (Sorting Name, Promise,
    rectangular, Lot Number). `CoverageTests.Every_site_example_is_implemented` keeps it at 100%.

12. ~~Phase 2 step 1: `LinkedArtNet.Dates` core.~~ Done 2026-10-13. `DateExpression` AST (points, decade, century,
    millennium, unspecified digits, named period, deep time, undated; qualified, banded, relative, lifecycle,
    interval, set, corrected), canonical reader/writer (`docs/canonical-expression.md`; property-tested
    round trip), `EdtfWriter`, `ParseProfile` (+ `profiles/default.json`), `TimeSpanRealiser` (every node rule,
    conventions, bands, padding, open ends, seasons, deep time, intents, label policy), `TimeSpanParseResult`,
    `TimeSpanParser` facade with the canonical strategy. 229 tests.

13. ~~Phase 2 step 2: corpus scaffolding.~~ Done 2026-10-13. `LinkedArtNet.Dates.Corpus` (loader with defaults, schema
    validation, evaluator checking only the fields an expectation sets, metrics incl. calibration error, report),
    `tools/Corpus` (validate / run / stats, `corpus/report.md` + `report.json` for regressions), `CorpusTests`
    (every file schema-valid and well-formed, ids unique, every `verified` entry passes). Four authored sets
    (BCE and deep time, centuries and bands, open ends and relations, lifecycles and floruit: 110 entries) plus
    `canonical-forms.json` (18 verified). Free-text files are held at `proposed` until step 3; 256 entries in all.

14. ~~Phase 2 step 3: normaliser, tokenizer, grammar, salvage.~~ Done 2026-10-13. `Normaliser` (NFKC, dashes, quotes,
    wrapping brackets as Bracketed/Parenthesised, trailing punctuation, [sic]), `Lexicon` (embedded `Lexicon/en.json`,
    multi-word phrases, dotted abbreviations), `Tokenizer`, `GrammarStrategy` (recursive descent: eras, hedges, bands,
    centuries in five notations, decades, unspecified digits, months/days/seasons, ranges with abbreviated or
    incomplete bounds, open ends, relations, sets, lifecycle and floruit, deep time, parentheticals as noise,
    corrections or secondary dates, repeats), `SalvageStrategy`, ISO fast path, `LeadingDashIsOpenStart` policy.
    Corpus: 256/256 pass; the seed py_datetime file and the four authored sets are now `verified` (151 verified,
    105 proposed: the PMC strings await the owner's review).

15. ~~Phase 2 step 4: named periods.~~ Done 2026-10-13. `INamedPeriodSource`, `JsonNamedPeriodSource` with four
    embedded tables (Japanese periods and eras with regnal years, Chinese dynasties and Ming/Qing reign periods with
    regnal years, British periods and reigns, conventional archaeological periods and the world wars), name
    normalisation (diacritics, scripts), `period:key` resolution in the canonical reader, periods as a grammar core
    (bands, hedges, ranges, "Meiji 27 (1894)"), `NamedPeriodStrategy`, `CompositePeriodSource` for custom tables;
    styles deliberately absent. Corpus `authored/named-periods.json` (30, verified); 286/286 pass.

16. ~~Phase 2 step 5: import corpora.~~ Done 2026-10-14. `tools/Corpus import` for jeresig/node-yearrange (1650, MIT),
    alexduryee/timetwister (91, MIT) and a Getty ULAN biography sample (180, ODC-By, fetched with curl: the endpoint
    answers .NET's HttpClient with 400); the EDTF specification examples curated by hand (61, public domain);
    cultural_dates's companion test repository is empty and share-alike sources are excluded (MIT repo).
    `corpus/imported/THIRD-PARTY-NOTICES.md` carries the licence texts. Review of the first batches drove the
    grammar: leading prose skipped at a cost ("Italian artist, 15th century"), explicit dates refine a period
    name, parenthetical and trailing hedges, year-first archival forms ("1776 December", "1776 4 July"), day and
    month ranges that share a year or month ("4-10 July 1776", "May 4 - July 10 1776"), "after" as an end bound,
    cardinal and German ordinal centuries ("18c", "19. century"), MARC "187-", season abbreviations. Proposed
    pass rate 49.5% -> 60%; the rest are mostly the sources' own conventions (yearrange: late = last quarter;
    timetwister: US month-first, winter at the start of the year; ULAN: padded estimates), prose and typos.

17. ~~Phase 2 step 6: fluent bridge, profiles, advisor, languages.~~ Done 2026-10-14. `TimeSpanBridge`: `WithTimeSpan("c. 1642")`,
    `WithLifespan("1606-1669")` (floruit becomes a professional activity), `WithExistence(...)`, unparseable text kept
    as a label-only TimeSpan, `LastResult` for the details. `ProfileCatalog` loads `profiles/*.json` with `inherits`;
    profiles `library`, `archive-us` (month-first, winter at the start of the year, decade thirds), `catalogue-quarters`
    (yearrange's early/late quarters), `medieval-manuscripts` (Latin, strict centuries, hedges widened), `multilingual`;
    new `winter` policy. `ProfileAdvisor` scans a dataset's strings and recommends settings (`tools/Corpus advise`).
    Lexicons for fr, de, it, es, nl, la (written from general knowledge; provenance stated in each file), merged with
    earlier languages owning conflicting words; grammar reads roman numerals before century words, postfix Latin
    bands ("saec. XIV ex."), German ordinal dots, filler words inside dates ("12 de marzo de 1850").
    Corpus `authored/multilingual.json` (44, verified). The imported timetwister and yearrange files evaluate under
    `archive-us` and `catalogue-quarters`: proposed pass rate 60.0% -> 62.3%. `tools/Corpus tokens` for debugging.

18. ~~Phase 3 step 1: `LinkedArtNet.Dates.Service`.~~ Done 2026-10-14. Minimal API on Kestrel: GET/POST `/v1/timespan`
    (intent, profile, shape, labelPolicy, emitInnerBounds; per-item overrides and `ref` echo in POST), `/v1/profiles`,
    `/v1/profiles/{name}`, `/v1/canonical`, `/healthz`, `/version`, OpenAPI at `/openapi/v1.json` and Scalar at
    `/docs`. Deterministic responses with `ETag` and `Cache-Control`, in-memory memo, per-IP fixed-window rate
    limit, CORS for any origin, 500-char / 500-input / 256 KB limits, opt-in JSONL capture of weak results,
    `llm=true` accepted and noted until an interpreter exists. `schemas/timespan-result.schema.json` is checked by
    the integration tests (21, WebApplicationFactory). Multi-stage Dockerfile on the chiseled ASP.NET image with a
    built-in `--healthcheck`; `.github/workflows/docker.yml` pushes to GHCR on `v*` tags.

19. ~~Phase 3 step 2: `LinkedArtNet.ExamplesSite`.~~ Done 2026-10-14. Razor Pages, server-rendered: coverage home,
    `/examples/{section}` and `/examples/{section}/{id}` (C# source, generated JSON, site JSON, semantic comparison,
    status and site-issue reason, properties and terms used), `/search`, `/properties` and `/properties/{name}`
    (reverse index by JSON property or Getty term), `/dates` playground (in-process or against the service via
    `TimeSpanService:BaseUrl`; timeline, flags, notes, alternatives, copy-as-C#), `/dates/corpus` browser with
    filters and paging, `/about` with licences and attributions. `tools/ExampleSourceExtractor` (Roslyn) writes
    `examples/source.json`; `CoverageTests.Example_source_is_current` keeps it fresh. 25 WebApplicationFactory tests
    including one that renders all 183 example pages. Dockerfile; the GHCR workflow now builds both images.
    Not done: the trainer (`/dates/train`, step 3) and the axe accessibility lint.

20. ~~Phase 3 step 3: the trainer.~~ Done 2026-10-14. `/dates/train` in the examples site: GitHub OAuth (generic OAuth
    handler, no extra package) with an allow-list `Trainer:Reviewers`, or `Trainer:AllowLocalReviewer` for
    development; queue from pasted or uploaded lists and from the service's capture JSONL (`Trainer:CapturePath`);
    review page shows the parser's answer and takes accept / correct (canonical expression with live re-realisation,
    status, intent, profile, tags, notes) / skip; submissions become `proposed` entries with the realised bounds
    pinned; export as a downloadable corpus file or a pull request under `corpus/proposed/` through the GitHub REST
    API (`Trainer:Submission:Repo`, `:Token`, `:BaseBranch`). Store is two JSON files in `Trainer:DataDirectory`
    (gitignored; mount a volume in a container). 5 tests incl. a round trip against a fake GitHub.

21. ~~Corpus contribution workflow.~~ Done 2026-10-14. `docs/08-corpus-contributions.md` is the operating guide from
    capture or paste, through trainer review and export, to verification and the CI gate. `tools/Corpus promote <file>
    [id ...] [--to verified|disputed|proposed] [--dry-run]` flips statuses in place (status tokens only, refuses a
    failing entry, rewrites the report). `tools/Corpus review` writes the Markdown that
    `.github/workflows/corpus-review.yml` posts on every pull request touching `corpus/` (job summary always, an
    updated comment for in-repo branches). 17 tests.

22. ~~Corpus failure triage.~~ Done 2026-10-14. The report groups failures by cause. Parser fixes from the imported
    corpora: single-digit abbreviated ends (`1843-5`), ISO fragments (`1985-04-12T23:20:30`, `1985-04-12/`, `/1985`),
    shared-suffix century ranges (`18-19th century`), joined band ranges (`mid-late`), edition numbers (`62/200`,
    `Edition of 100`), spaced decade suffixes (`1500 s c.`), year-first archival forms (`1776 4-10 July`, `1776 Spring`,
    `July 4?, 1776`, `July 21st, 1776`), a second lifecycle marker after a comma, EDTF level 2 sets in the canonical
    reader, and the edition rule: an edition, printing or reproduction clause dates the object, the first date is the
    original (owner's decision). Profiles: `archive-us` seasons by equinox and solstice (`seasonDates`) and
    timetwister's overlapping decade halves; `catalogue-quarters` mid = the middle fifth. Imports: yearrange expects
    Approximate only where the text has circa wording; ULAN expectations come from the string, with the padded
    estimate in `sourceExpectation`; EDTF examples we do not support expect the partial reading. Proposed pass rate
    60.3% -> 79.8% (EDTF 61/61, ULAN 168/180, timetwister 78/91, yearrange 1275/1650).

23. ~~Hosting.~~ Done 2026-10-16. linkedart.net registered at Mythic Beasts (2026-10-15); VPS bought and set up by the
    owner from the runbook in [09-hosting.md](09-hosting.md); v0.1.0 deployed from the GHCR images; trainer verified
    end to end (PR #2). Release rhythm: tag on `de-pmc`, fast-forward `main`, `docker compose pull && up -d`.
24. ~~Site polish (2026-10-16).~~ Plain C# form and idiom notes for every example with an `/idioms` catalogue
    (`Idioms.cs`, detected by the source extractor); the dates API page `/dates/api`; playground snippets for
    constructing each TimeSpan in C# and from .NET `DateTime`; raw JSON links; About page sample compiled from an
    embedded source file.
25. ~~Phase 2 step 6, exposed.~~ Done 2026-10-17. The profile advisor writes a suggested profile (as changes from
    `default`), keeps example strings per feature, and is reachable as `POST /v1/advise` and the site's `/dates/advise`
    (with corpus samples). Other-language evidence excludes words English also knows; abbreviated range ends are not
    two-digit years.
26. ~~Phase 2: PeriodO period source.~~ Done 2026-10-17. `PeriodOSource` over `periods/periodo.json` (CC0, 9,446
    definitions from 501 authorities, version 301, refreshed by `tools/Corpus periodo`); matched as the whole string
    only, with PeriodO URIs and citations in the result's notes; the service, site, evaluator and tool share it.
27. ~~Phase 2 step 7.~~ Done 2026-10-17. `IDateInterpreter` + `ParseAsync`, `LookupInterpreter`,
    `LinkedArtNet.Dates.Llm` (Claude, JSON-schema answer, cached grammar prompt), `tools/Corpus interpret`, and Claude
    proposals in the trainer. Decision: the LLM is a corpus-growing assistant; the public service stays deterministic.

28. ~~First measured interpreter run.~~ Done 2026-10-17 by the owner over the 22 disputed yearrange entries (about a tenth
    of a dollar): every answer a valid canonical expression; 4 matched the parser, 1 declined ("・07・25"), 17 differed,
    mostly by writing a set for records that date several parts separately (sheets, numbered items, works), decoding
    mojibake apostrophes, reading "18690000" as a date-column year, and keeping a written Western year over a conflicting
    era year. Two of those became parser rules the same day (normaliser: mojibake repair, YYYYMMDD values; corpus
    `authored/encoding-and-noise.json`; three yearrange entries moved from disputed to verified). The set reading for
    enumerated parts is the open finding.

29. ~~Set reading for enumerated parts.~~ Done 2026-10-17 (item 28's open finding). Clauses split at ";", a sentence
    "." or an enumerator "(2)" that each carry a date become a set: hull as the span, parts as alternatives, flag
    `MultiPart`; labels without dates are skipped; edition and "original" sentences keep their own rule. Authored
    corpus `multi-part.json`; the disputed yearrange lists that now read as sets were accepted and verified.

30. ~~Samples page and standalone-service notes.~~ Done 2026-10-17 (owner's suggestions). `/dates/samples` lists every
    verified authored corpus entry by theme plus one example of each shape of reading from the imported collections,
    each linking to the playground, so the page cannot drift from the parser. `/dates/api#docker` and the README tell a
    non-.NET project how to run the dates service from the public image, with the settings that matter (own profiles,
    rate limit, capture) and a Python example.

31. ~~Phase 5 step 1: the agent-string parser.~~ First version 2026-10-17 (doc 10 section 6): `LinkedArtNet.Agents` with
    profiles and tables, Person/Group builder, agent corpus with nested dates expectations (60 entries, 57 verified),
    `/v1/agent`, the `/agents` playground, `tools/Corpus agents`, and the trainer's agent item kind: agent strings
    reviewed as parts, saved as agent entries whose date part also enters the dates corpus (doc 08 section 8).
32. ~~Phase 5 step 2: the alignment store.~~ 2026-10-17 (doc 11): `LinkedArtNet.Alignment` on PostgreSQL with
    entities, equivalents, source strings, decisions, overrides, authority records and runs; `IdentifierScheme`
    per dataset keeping the PMC paths and alphabet; importers for the pmc-lux override files and the earlier PMC
    tables; `tools/Align`; 25 tests against a Testcontainers PostgreSQL 15. Step 3, authority sources and the
    reconciler: local half built 2026-10-18 (Getty N-Triples loader, name matching, scoring and grouping, the
    decision ladder, `tools/Align load-getty|reconcile`; doc 11 section 8); remote half (3b) next. The owner's
    earlier reconciliation (72,904 strings, 35,426 decisions) was imported into the store the same day. The human
    side is designed in docs/12-workbench.md (2026-10-18): a separate app with a review desk, variants and entities
    views, jobs and runs, projects, reports outward; the trainer moves into it. Step 5 of doc 10 becomes its first
    three steps. Its first cut, sign-in, projects, members and the review desk, was built the same day; entities,
    variants and the overrides export followed, and docs/13-workbench-guide.md is the user guide's first draft.

33. ~~Phase 5 step 3, first real indexes and the first corpus-wide run.~~ 2026-10-19 (doc 11 sections 8.8-8.9). LoC
    names (10.5M records) and AAT (57k) loaded beside ULAN; five store lessons measured and fixed (per-source partial
    label indexes, materialised lookups, label statistics, unloaded sources answered without a query, post-load
    vacuum and index rebuild); ULAN's estimated years read as outer bounds unless the biography states them, and its
    person-typed corporate bodies read as groups. Policy (owner): a unique exact single-source match on an undated
    string is accepted as `exact-single`. Whole corpus reconciled (36,823 strings, 19 min): overridden 57, store
    2,050, accepted 1,532, queued 5,715, minted 27,469. Shadow of 2,000 old decisions: 2 disagreements, both the old
    run's. Workbench: generic projects with a manifest editor, scoped overrides, counts, linked lozenges, user guide
    (doc 13); the 2024 PMC documents sifted for what a project needs (doc 14); compound subjects designed (doc 10
    section 7.5).

## 2026-12-13

The owner did section 3 of the desk session (about 60 decisions) and left comments. Counted by list: works-level 25
of 31 onto the one the work names, works-first 12 of 12, works-below 10 of 11. Mended from his comments: the entity
page ignored decisions made record by record (the two Sarah Browns each showed the other's records); the address field
of "keep as local authority" is checked by the browser; the notice after asking LoC about more records; a card the
desk goes to by name says it may not be of the open list. A researched read of 80 works strings started.
Two runs the same day: a researched read of 81 works strings (the heading the work names right 68 times; 43 of 44
when dated) and the first usability run (Fable as a new cataloguer, 48 decisions as `claude`). Test rounds set out in
docs/19-test-rounds.md. From the usability run, built: the desk's bar (string, jumps, Skip, Next, in view while the
card scrolls), the rarer answers folded, every record of a string on request.
Then, agreed with the owner: ruled-out candidates folded to a line each; the candidate a work names first when its
heading is dated or qualified; the first boxed only with evidence beyond the name; the score in words; the foot tidied.
A profile of all a string's records at the head of the records card (count, years, commonest values, records dated
far from the rest), read on fifty strings first; the test "shares nothing with any other" was noise and left out.
Date near misses counted (21 waiting strings within two years) and kept in view on the card; the gazetteer's kind of
place shown on a candidate and in the per-record choices (the owner at "Southampton").
The place join changed with the owner's word: a heading that answers by a variant alone is not joined to a place of
the string's name (Hampshire is not Southampton). Compared on 140 cards before and after.

## 2026-12-14

The second usability run read in full; eight plain faults from it mended, and a looked-again card now names which
candidate the rules would take (the owner at Southampton). The place join of 12-13 went live with the restart.
Place order counted (24 of 181 waiting place cards led by a place abroad over a British one) and changed: the home
place leads where the rules say prominence does not separate the candidates.
The join of one source's only record of a name to another's dated one traced from the "Flynn, Tom" entity, counted
(139 strings one way, 3,446 the other), changed for the first, and a seventh check added that lists the 33 identifiers
the rule would no longer join. Align evaluate gained --no-store. Backups to Dropbox raised by the owner.
A refused lone record is set aside (the 27 accepted on the dated record alone). "München" traced to a gazetteer label
in brackets and mended for labels that repeat their own name. tools/backup.sh written and the first dump made.
The card can take one wrong identifier off a project entity (a fold under the entity).
A candidate whose life ended long before the record says so in its reason. Over a group, the work tag names which
record the work's record names; an entity a check lists says "Look before taking this one" on its row and its group
is not marked out (the owner at the two Tom Flynns: the instinct is to just accept). The mirror of the join rule
counted and made: working dates that begin before the candidate was twelve are a conflict. Two more counts, nothing
changed: a long-dead candidate first on 393 waiting author cards; half the works found by title are other books.
The front page designed with the owner from three sketches and built as he chose: a bar of every name in four shades,
the journey as a rail, the ways in as cards, people's work by day; the manifest, runs and store figures moved to a
settings page. Among level candidates one alive at the records' dates now leads and one long dead stands last.
Record by record at scale counted (two cards in fifty need it, both by date); built instead: the desk in order of
records and a split of a card's records at a year. The front page's journey says when matching is worth running again.

2026-12-15. A dry run of the rules over the waiting and unfound names: 116 of 20,708 would be settled; `reconcile` takes
only undecided names, so a matched project has no second pass (gap). Third usability run (51 cards, 41 decided as
claude). Mended from it: record-by-record decisions counted on the front page and shown on the card.
- 2026-12-15 (later): Families. A kept family's page says what carrying it out will do and one button does it (every thing listed, with its letter). The list is in order of what a decision would settle, with a line where the desk does as well (ten cards a family, an estimate); the front page says 194 of pmc-2026's 844 unlooked-at families are above it (19 records or more each). Known: a name in two families is counted in both (Tate Photographic Archive, 3,316 records, leads three families). A list of bounded development work for Opus sessions is in the plan's section 2, at the owner's asking; Fable's weekly limit was nearly spent.
- 2026-12-15 (night, Opus 5.5): items 1 and 2 of the plan's development list. A waiting desk card says which family its name is in, whether it was sorted, and links there (checked on Colnaghi and M J Fisher cards). The Families page lists the kept things that wait for a first desk decision (`GET families/held`); not yet seen live nor timed. Programs stopped for shutdown.
- 2026-12-16 (Opus 5.5): the development list, items 2 to 8. The held list on Families seen on pmc-2026 (19 things, 133 records) and kept ten minutes (4 s a page to 1.1 s). Dry runs marked in Settings (the last eight runs of pmc-2026 are all dry). The checks' counts: the making was dropped when the front page gave up after 3 s and begun again by the next page; now kept (counts after about 30 s, not 1 to 2 minutes). Desk: the deciding buttons say "for the N ticked"; Skip for now opens the next card in its list and field. Tests for records decided one by one and for a carry-out that decides and merges; the latter found that a plan counts never-matched names a carry-out cannot decide (held). Families footer: 208 above the line, 194 not looked at. Held for Fable: the unfound list by records, the sure lists on the front page, the never-matched names. The plan's desk section is not yet tidied.
- 2026-12-18 (Fable 5.2 again). A family's plan counts the names no matching has read apart. The plan's desk section cut to open items (the old text in archive/). Names nothing was found for: a list of their own, largest first (they hold 22,890 records against the waiting names' 16,691). The unasked search on an unfound card bounded (cards 3 to 6.5 s; an earlier 9 to 21 s was my mis-measurement). THE WORKS RULE: counted (820 names loose), then built with guards for the owner's caution (a forename in full, a title a namesake would not share, dates not contradicting, a heading cited or dated), dry-run (428 waiting names), made reversible (take-back whole or by name, a list among the checks, a build step off unless the manifest's byWorkRecord names fields) and APPLIED on his word after a backup: 483 names, 574 records. "Kemp, Brian" was on it and wrong (the library's own record of the book names a namesake); the owner mended it. From that, his design question: help without conveying authority, and the tired reviewer who presses what the card suggests; the answer is to be sought in the interface, by comparison runs with Fable as the user. A seeded set found (56 waiting names with researched answers, 6 of them traps), a second design of the waiting card built behind a switch (?design=b), and the first careful run under design A started. Full test loop passed (Agents 101, Api 50, Alignment 326, Dates.Service 24, Dates 1461, Examples 943, ExamplesSite 55, LinkedArtNet 486, Workbench 5). Backups 09:15, 10:38, 11:39.
- 2026-12-19 (Fable 5.2, two sessions): the owner's design question, by comparison runs with a simulated tired cataloguer on 56 seeded cards (docs/19-test-rounds.md section C). Designs C to F of the waiting card behind a switch (`?design=`): the records beside each candidate; the work's tag removed; more to go on, asked outside on opening (back end `desk/{id}/more`, works under a heading, what other decided names stand on it); no endorsement on a library's word. Wrong decisions of 56: A 5, B 2, C 2, D 8. The helper tested with no paid call: three models answered the 56 questions from the text alone; the question now carries what the work's record names; a test switch `?helper=stored` shows a kept answer on pressing; Opus's answers kept on the 56 cards. Full run of F with the button: all 56 decided, 2 wrong. One trap (Williamson) taken in every run. Skips left by runs found and taken off. The plan tidied. The full test loop was not run that day (run 2026-12-20).
- 2026-12-20 (Fable 5.2). Morning, the card: the 18 repeated once (every card decided alike); the count of cards on a library's word alone mended (about 670 of Williamson's kind); a SECOND SET of 50 unseen cards, key made blind, run once under F with the button: 46 decided, 38 right, 6 wrong, five of them where no single candidate is the answer (doc 19 section D). The owner at Clark, Jane and McKeown, William: no wider match by default (counted: about 8 more headings a card); "the aim is a sensible minimum"; the card is left where it stands. Design F made the default and the helper's numbering mended. THE AFTER-LIST built on the check "Names decided by a work's record" (638 names, 573 on a library's word alone), with a fit question out as a file and answers in (fit_advice, schema 26). Then THE LINKED ART OUTPUT: a local schema as the published one plus a list of changes (two: Rob Sanderson's succession pattern, a period's equivalent), `Align validate-output`; the kept library output passes it whole (185,525). THE ARCHIVE written (`Align write-archive`): 9,421 descriptions as 8,083 sets and 1,338 objects, a file a set, nothing copied down as `about`, the level's word a project type (upstream: linked.art #679, #783; docs/upstream-issues.md section 8); addresses that look up a library record made links (1,796), others web pages (677); a sort value; one set for the whole archive; the creator as written. What is said of an entity made printable as it stands, its source beside it (the owner: "not framed in terms of alignment activity but as general information"); the archive's authority notes on 1,840 entities; copying ULAN and Wikidata lines built and removed on his word (a page links to them); relations as sentences naming both bodies; both helpers asked for a plain sentence (`about`, `in_words`; no answer holds one yet, no paid call made). The library profile copied onto pmc-2026 and THE WHOLE of pmc-2026 written: 55,847 works, 58,130 copies, 70,204 entities, the archive: 195,442 documents, all valid against the local schema; 7 archive links point at records the profile leaves out (to mend). The plan tidied (the old text in archive/00-plan-to-2026-12-20.md). Backup 23:58. Full test loop passed at day end (Agents 101, Api 51, Alignment 331, Dates.Service 24, Dates 1461, Examples 947, ExamplesSite 55, LinkedArtNet 486, Workbench 5). Both programs stopped. Nothing pushed.
- 2026-12-21 (Fable 5.2). The order agreed: safety, the output to a first kept version, the training project, matching again, the parsers on the public site. Safety: a restore check (`tools/restore-check.sh`). The Wikidata facts load done (twenty kinds of statement on 4.3 million records, 4 h 27 min) and a line of them on the desk's candidates. The training project designed (docs/20). THE READ-THROUGH OF THE OUTPUT with the owner, in seven stops: the archive's leave-out rules (318 left out, 23 tops); a tree on the Output page; the archive's creators as links (19); a record number that passes an ISBN's check written as an ISBN too (12,577); publishers named in a phrase read as their members (`Align joined-names`: 1,031 values, applied, the library collected again, 686 names reconciled); the desk's "It is more than one name", used by the owner on "Sir John Soane's Museum and the Bank of England"; Tate found already kept as a family, and the output no longer gives a body another connected body's name; the output leaves out the project's entities no name stands on (1,842); an entity's page shows what its identifiers link to, and a place on a map. The whole output written into `full-3`, then `full-4`. Open: stop 3 (the role "artist" as what a work is about) awaits his yes.
- 2026-12-21, afternoon and evening (Fable 5.2): the output read through with the owner, seven stops. (1) Leave-out rules for the archive, in the project's rules: pmc-2026 leaves out the institutional records, drafts, not open and no level, and what sits under them: 318 left out, 9,103 written, 23 tops. (2) A tree beside a document ("Where this is"); archive creators collected as strings and written as links. (4) A record number that passes an ISBN's check digit is an ISBN too: 12,577 written, 5,424 already stated, 470 state another, 132 fail the check. (5) Publisher phrases as lists by rule (`joined-names`): dry run 1,042 values in 1,506 records; applied, run `run-20261221-170834-gzq82d` (backup 17:07), 1,031 values decided as lists; the desk's "It is more than one name", used by the owner on "Sir John Soane's Museum and the Bank of England". The reconcile on his word, run `run-20261221-173907-aent8j` (backup 17:37): 686 names, 204 onto an entity the project had, 98 accepted, 82 queued, 302 new. (6) Tate: his family of 2026-12-02 already said it; a connected body's usual name is no longer written as another name. (7) The pull and the map: first on the entity page (my misreading), then on the Output page where he meant them. Entities no name stands on are not written (1,842). (3) One named in a role: counted over the 239 "artist" records (72 died before the year of publication, 116 not before, 50 no death date, 1 no year), then built in three layers on his word (profile table, `aboutIfDiedBefore`, the entity's card); on for "artist": 72 written as subjects. `full-4`: 193,753 documents, 433,917 links, none dangling, all pass. One mistake caught before it wrote: the first apply would have reconciled each member against his "don't reconcile yet"; stopped during its backup and changed.
- 2026-12-22 (Fable 5.2), start of day: the full test loop, a backup, and the plan tidied (the read-through as what stands and what is open; the text before in archive/00-plan-to-2026-12-22.md).
- 2026-12-22 (Fable 5.2), morning: the owner's look at stop 3. The death-date rule gave way to one that needs no dates: one named in a role whom the record's own subjects also name is what the work is about (187 of the 239 "artist" records; 36 more have a heading with the surname that is another entity, likely duplicates; 16 none). The card "Named in a role" came off the entity page as confusing; an entity's page gained one dated link to its document in the newest output. VERSION 1 of pmc-2026's output kept: `full-4`, 193,753 documents, all valid, none dangling; version file, the documents as an archive and the store's dump set aside in Dropbox `linkedart/output-versions/`.
- 2026-12-22 (Fable 5.2), afternoon and evening: version 1 of the output kept; THE TRAINING PROJECT begun (docs/20). The generator (`make-training`) and its sources in training/: 400 ordinary records, 57 lesson records, seven planted houses (58 names, 135 records), a key of 1,921 names; trial project training-try6 (earlier trials removed). `Align member` adds a member to a project built by command. The families threshold scales down on a small project. Checks: the project's own entities of one label are paired (54 pairs on pmc-2026 by the listing's condition); the import's place check is left out where nothing was imported. The AI helpers ask Opus 5.6 first, costed at 5.5's price on the owner's understanding. Plan: Wellcome as a bench project; names recognised in archival description, read by a downloaded package on the user's own subscription (to design with him). Day end: every test project passes (3,522 tests), backup linkedart-20261222-1841.dump. No reconcile of pmc-2026, no paid AI call, no push.
- 2026-12-23 (Fable 5.2): the training project's walk made whole, and a second usability run. A project's home place, chosen from the gazetteer's nations (kept in a file); the check of places matched outside it, by record on the owner's word ("It may be Boston MA in one record and Boston, Lincs in another"), every place at home of the name offered. Lesson 12 (eight real books whose author has a namesake); a record's own identifier is its cataloguer's decision, so four planted wrong ones fill the cited check. The output from the workbench: a profile drafted at the build, a page of its rows, a button to write. CI red since 2026-12-11 traced to line endings in the API description's copy. A project started from the workbench (the export streamed through, or chosen from the person's own incoming folder: the owner on very large files and on other people's). The learner's guide written (training/guide, seven steps). FOUND: no collector kept a string's count of records (1 on every project); mended, pmc-2026 corrected. The run (48 minutes, 76 decisions; reports/usability-run-2): the guide corrected from it; list A built by two forks (search by initials, set-aside, plain words, the next card's wait traced to one query; the thin check by its qualifier; families' years); a check of authors dead before their book counted before building (137 on pmc-2026 with a living namesake, eight in nine right) and chosen by the owner with the rule to follow in step 4. Docker stopped answering mid-tests and was updated by the owner. The plan tidied (the day in archive/00-plan-to-2026-12-23.md).
- 2026-12-23, evening (Fable 5.2). Built and seen on the trial (`12ea842`): the check of authors dead before their book (127 people in 232 records on pmc-2026, 2 on the trial), the thin check following a join it has, with a map link, the card's search no longer shortened to initials (the owner: "too broad"), and several exports into one project (a list file per source system, a file added later from Settings; tests only, not yet on a real project). The owner, as step 4's counting began: no fine-tuning by counts unless a usability run suggested it; keep to the wider goals (the training project finished, the parsers on the public site, Wellcome as a bench project). So one pass only at the waiting publishers: counted by their candidates, a dry run of two rules read (40 rows each), his "yes", written as `Align publisher-rule` (`7ed7abf`) and APPLIED to pmc-2026 after a backup (18:32): a lone body whose heading names the records' place, 129 names in 343 records; one body before persons for names of two words or more, 111 in 415; waiting publishers 1,396 to 1,156 names; against a person's later decisions on pmc-families 85 of 90 agree. THE THIRD USABILITY RUN (`reports/usability-run-3`, project `training-run3`): the walk and a late batch of records completed without error, 98 desk decisions, 3 of about 85 differ from the key; about 60 were one obvious press, which asks for a page of proposals in bulk (a design for the owner). Mended from it (`8927003`): the guide and a page on adding a file, counts that agree after an addition, set-aside out of what waits, the age of a candidate at the records with a warning, and the ticked-count button, whose cause was a field named `id` hiding the form's own. Tests at the last commit: Alignment 417, Api 98, Workbench 12; the full loop last ran at `12ea842` and is owed in the morning with a backup and the plan's tidy. Both programs stopped at his shutdown. No paid AI call, no reconcile, no push.

## 2026-12-24 (Fable)

- CI green on 3f381f5, the first since 12-11. Morning loop over tests/* all passing; backup linkedart-20261224-1133.
- The bulk-proposals page was counted and did not carry its design (a lone stored candidate is taken about half
  the time): not built. His word: mend "worth running again", move to the wider goals, come back after more
  usability runs. The mend: a not-a-name form or a family added no longer says the rules changed.
- The training guide is in the workbench's Help with the catalogue and key as downloads and ten pictures, taken
  from a project (training-ada) made as its first step says. His correction: user material says what is; draft
  notes and not-yet lists came out of the guides.
- The families' line scales for a small project (one record in fifty, never under 2) and is not drawn before
  anything is matched.
- The archive set: design agreed; EAD is read natively; the Wynter papers written (126 descriptions) and made
  into EAD with a key; added to training-ada through Settings and matched; the guide's step 8 rewritten.
  His longer-term note on what a model's reading of description could say beyond names is in doc 21.
- Tests at the last commit: Alignment 425, Api 100, Workbench 14.
- The archive is written to the output (sets and objects, ISAD(G) notes, links to the library's records); a page
  for descriptions that are not written (a rule, tried, saved, taken back). Six published EAD samples read: EAD3's
  second schema recognised, containers kept, a component's own id used where it has no reference code.
- The third set: his word on the design; the page "How is this file read?" with a CSV reader and rules per
  source; Fenn's photographs written (149 rows) with a key; loaded into training-ada as a learner would; guide
  step 9. On his asking, pictures for the cards as an experiment outside the set: drawn ones for real places and
  people, generated ones (his, by an image generator) for the invented places only.
- Tests at the last commit: Alignment 441, Api 105, Workbench 15.
- Reading a photograph's written record showed the people shown written as makers, the row as a text and the date
  as a publishing. His word: a reading says what a row is and what each name is to it; shown and about are
  different; a building is a place; a column can be another record's number. Built, tried on training-ada by
  changing its saved reading, guide step 9 rewritten.
- His word: the choices should cover what Linked Art can say, checked against its examples; an audit listed 27
  capabilities; he chose four to add (picture or IIIF address; location, collection, language on the pages;
  materials and technique as terms; another number). Built; not yet seen in a browser.
- Pictures for Fenn's cards, outside the set: 95 drawn, 43 of 54 generated by him and finished; the later prompts
  rewritten by year and standpoint after the first repeats came out alike.
- Full test loop at the day's last code commit: Agents 108, Api 108, Alignment 460, Dates.Service 24, Dates 1461,
  Examples 947, ExamplesSite 75, LinkedArtNet 486, Workbench 15, all pass.
