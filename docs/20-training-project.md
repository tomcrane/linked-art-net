# 20. A training project: a design for the owner

Status (2026-12-21): A PROPOSAL, nothing built. The owner's note of that day: "A training dataset of fake MARC (and/or
Dublin Core) that teaches you how to use the bench by exercising all its features." Written by Fable for him to change;
the questions at the end are his.

## What it is for

One small made-up catalogue that does four jobs at once:

1. **It teaches.** A person new to the workbench walks it in an afternoon and meets every kind of decision the tool
   asks for, each on a record planted to show it, with the right answer known.
2. **It forces the stranger's path.** It can only be made by doing what another institution would do: a dump of
   records, no special rules, a project made from it. Every step that still needs a terminal shows itself, and is
   built as it is met (a person confirming the proposal in the workbench; `build-project --export` as a job; a page
   of jobs).
3. **It is the fixture.** The same records are what the tests build, what a usability run is given (a frozen set
   nobody has tuned a screen for), and what doc 16's pictures are taken of.
4. **It is what is shown.** Another institution sees a catalogue that is not PMC's, so no screen can lean on PMC.

## What is in it

A made-up institution with a library and a small archive. The records are invented; **the people, bodies and places
in them are mostly real**, because matching can only be taught against the real authority files (a made-up painter
has no record to find). A few names are invented on purpose: they are the lesson "no authority has this one".

About 300 library records as MARC (binary and MARCXML: the reader is built) and one archive of about 40
descriptions. Each record is planted for a lesson; a record may serve two.

| # | Lesson | Planted |
|---|---|---|
| 1 | A name that simply matches | a heading with dates that one authority record fits |
| 2 | Namesakes | two people of one name, told apart by dates; a third with no dates, for the desk |
| 3 | One person, several spellings | initials, a fuller form, a misspelling, a title added: a family of strings |
| 4 | A name no authority holds | invented people and a local society: made as the project's own |
| 5 | A wrong match to take back | a heading the rules match with confidence, wrongly: found, undone, the rule's list read |
| 6 | A body that changed its name | an earlier and a later name, the succession said once |
| 7 | A part of a body | a library of an academy, a department of a museum: the subordinate heading |
| 8 | Places | a town with a namesake abroad; a place inside a publisher's statement |
| 9 | A family | a family as a body, its members as people |
| 10 | Publishers as written | "Printed for ...", "in association with ...", a firm under three forms |
| 11 | Subjects that subdivide | a heading with a period and a place hung on it |
| 12 | A work another library holds | a title found as a work, and one that is not |
| 13 | Roles | relator terms and codes, one unknown to the table |
| 14 | Dates of every awkward kind | circa, ranges, centuries, "active", open-ended: what the dates parser is for |
| 15 | An archive | a collection, series, files and items; names given at a level above; an item that points at a library record |
| 16 | The helper | cards where a second opinion helps, with stored answers (no paid call to learn the screen) |
| 17 | The output | written, looked through, checked, kept as a version; one decision changed and the two versions compared |

## How it is made, and kept right

- **One table makes everything.** A hand-written file of lessons (each: the records' fields, and for every name in
  them the right answer: this authority record, or "the project's own", or "these two are one") is turned by a small
  generator into the MARC file, the archive file, and the ANSWER KEY. Records and key cannot drift apart. It lives in
  the repository (`training/`), credited: invented by us, the authority records' numbers from the authorities.
- **A learner's own copy.** "Start the training project" makes `training-<login>` from the files (a job), so two
  learners do not undo each other, and one can be thrown away and begun again.
- **"How am I doing" is a list, not a score.** A page compares the learner's decisions with the key and says, by
  lesson, which records are as the key has them and which differ, with the key's reason for each. No points. A
  difference is not always the learner's mistake, and the page says so (the key is one cataloguer's reading).
- **The guide is the walk.** One page per lesson: what to open, what to notice, what to do, what should then be
  true. In the docs site beside the API reference, linked from the workbench's front page for a training project.
- **Without the authority files.** The tests and anyone without the 36 GB of authority records need a sliver: the
  few hundred real records the lessons name, exported once from the store, credited (LoC: public domain; Getty:
  ODC-By; Wikidata: CC0), loaded into an empty store in seconds.
- **Dublin Core second.** The note says "and/or Dublin Core". MARC first because its reader is built; then the same
  lessons' archive or a third small set as Dublin Core (CSV or XML), which is how the general reader, CSV and JSON
  (all open under "the vanilla project") get built against something real.

## The order of building, each a stopping place

1. The lessons table, the generator, the MARC file, the key (lessons 1 to 5 first: enough to prove the shape).
2. The stranger's path run on it whole, from a terminal; a list of every step that needed one.
3. Those steps as jobs and pages, in the order the list gives; the learner's own copy.
4. The rest of the lessons; the archive; the "how am I doing" page.
5. The guide; the sliver of authorities; the tests moved onto it.
6. A usability run with someone who has seen neither the tool nor the data; doc 16's pictures retaken from it.

## Questions for the owner

1. Real people and bodies in invented records: agreed? (The alternative, an invented authority file, teaches the
   screens but not the judgement.)
   (owner) - yes, agreed; user needs to be able to research them for real
2. MARC first and Dublin Core second, or both from the start?
   (owner) - maybe two distinct datasets, one MARC one DC, to show that a project can be built from multiple sources (is the archive a third?)
3. A copy for each learner, or one shared project that is reset?
   (owner) - not sure. What do you recommend? The documentation for the bench can use these sets, starting from the user starting a new project, uploading data, etc. That might influence the answer to this question.
4. Does the guide live in the docs site, in the workbench, or both?
   (owner) - in the docs site I think
   (2026-12-24) The text is `training/guide/`; the workbench shows it in Help (`/help/training`) with the
   catalogue and the key as downloads, since a learner has a workbench and no repository. The docs site is not
   yet given it.
5. Is the answer key shown on request ("why does the key say this?") or only after a decision is made?
   (owner) - not sure, we will need to usability-test the instructions
6. A name for the made-up institution (page text names no real project; mine would be plain: "the Example Library").
   (owner) - "The Example Library and Archive"
7. Lesson 16 uses stored helper answers. Should a training project ever make a paid call?
   (owner) - Configurable I think. The AI calls are a real part of the process so serious training should include them.

(owner) - generally, you can spend time and be creative in constructing our fake library and archive. It should feel real enough to the user. Not decieving them that it is real, they know it's not, but not so simplistic that it doesn't feel like real work.

## Fable's replies to the answers (2026-12-22), for the owner's word

- **2, sources.** Three sources into ONE project, which is the point he makes: the library as MARC, the archive as
  the third, and a small set as Dublin Core that is naturally something else the institution has (its digitised
  photographs or prints, as CSV or XML). The reward of the walk is one person met in all three. MARC is built
  first because its reader exists; the Dublin Core set is what the general reader gets built against.
- **3, whose copy.** Each learner makes THEIR OWN project by the real path: new project, upload the files, read the
  proposal, confirm it. That is what the documentation walks, so the files are the product and no "start the
  training project" button is needed; a project that went wrong is thrown away and made again. Beside it, one
  finished project made by us from the same files (read-only: the key carried out), to compare against and for
  the tests and pictures.
- **5, the key.** Begin with: shown after a decision, record by record, on the "how am I doing" page; the other way
  (on request before deciding) tried in the same usability run, and the run decides.
- **7, paid calls.** A setting of the project: stored answers by default; the real helper where whoever runs the
  training turns it on and has a key.
- **His general comment** (real enough to feel like work, not pretending to be real): the institution needs a
  subject, a history and a few collections with their own habits (a cataloguer of the 1970s who abbreviated, a
  donor's index cards typed up, a retro-conversion with its faults). PROPOSED SUBJECT, his to change: gardens,
  architecture and design. Not PMC's ground, well held by all three authority sources, and it has every lesson
  to hand: a society that changed its name, families of architects, firms of nurserymen as publishers, places with
  namesakes abroad. Named "The Example Library and Archive" (his).

## Agreed 2026-12-22

The owner: "Yes I'll go with that" (gardens, architecture and design), "and you can invent a detailed history of this
collection, as an introduction, to give context to the task." WRITTEN: [training/history.md](../training/history.md),
for him to read and change. It plants what the lessons need: a firm under four forms, two Josiahs, a body twice
renamed and one absorbed, a cataloguer's abbreviations, a bureau's retro-conversion, an archive with names at the
head of a series, a donor's cards as the Dublin Core set. Its real names are from general knowledge and are to be
checked against the authority records as the lessons table is written. NEXT: step 1 of the order of building above.

**The owner, the same day:** "The work the user has to do should demonstrate that many of the strings are
_automatically_ resolved and they are typically dealing with the residue." SO, for the lessons table:
- Most of the three hundred records are ORDINARY: names the rules settle alone. The planted difficulties are the
  minority (a target to hold the table to: about four names in five settled with no person, counted on the first
  reconcile and stated in the guide, whatever the figure turns out to be).
- The walk BEGINS with what the tool did: the front page's count after loading, then a reading of a few automatic
  matches and why each was safe (lesson 1 becomes this). Only then the desk.
- Lesson 5 (a wrong match to take back) is the other side of it: automatic does not mean always right, and the
  rule's list is how one is found.
- The "how am I doing" page counts the learner's decisions against the residue, not against every name.
- AND (the owner, a minute later): "but the residue must be big enough to exercise all our features and feel like
  real work." So the size is set from the residue, not the reverse: every lesson has SEVERAL cards (the first shows
  the kind, the later ones are the practice, and at least one is harder than the guide's example), which is about
  120 to 150 things to decide over the three sources: an afternoon and more. If four in five are to settle alone,
  that is 600 to 750 distinct names, so the library set grows as far as it must (perhaps 400 to 500 records, not
  300) and the ordinary records are made in bulk by the generator from real, plainly written headings. Both
  figures are counted on the first reconcile and the table adjusted, never the screens.

## Step 1 begun, 2026-12-22: the ordinary records, measured

BUILT: `training/` (its README credits every source), `Align make-training --folder training [--ordinary N]
[--seed N]`, the generator (`TrainingSet`): 400 ordinary records as MARCXML and a key of 1,400-odd lines, from 695
real people (ULAN's architects, landscape architects and gardeners that the Library of Congress holds with both
dates; the 604 written of in English make the shelf), 33 real bodies and subject headings, 13 real publishers
each in its own years and town. Titles invented. `lessons.json` is not written yet.

MEASURED on a trial project (`training-try`, built by `build-project --marc ... --no-families`; 30 seconds for
the reconcile): 536 strings, ALL decided, 522 with no person. Against the key, of 520 distinct headings: 510
settled alone AND as the key has them, none settled wrongly, 10 left for a person. So plain headings are about
98 in 100 automatic, and THE RESIDUE HAS TO BE PLANTED: the lessons, and the cataloguers' habits of the history.
What was left by itself, each a real thing to keep or to mend:
- five people with a TITLE in the heading made as the project's own, not matched ("Grimthorpe, Edmund Beckett,
  Baron, 1816-1905", "Wyatt, M. Digby (Matthew Digby), Sir, 1820-1877"): a finding for MATCHING AGAIN, and a
  lesson as it stands;
- "Casson, Hugh, 1910-1999", "Earle, C. W., Mrs., 1836-1925" queued; "Victoria and Albert Museum" and the subject
  "Landscape architecture" queued (two records of that name);
- five of thirteen publishers queued (the imprint is not the heading: "John Murray", "Constable").
The build STOPS for the Families page before the reconcile, as it should for a stranger: a step of the walk.
NOT YET: places and publishers in the key; the lessons; the archive and the Dublin Core set; a body that fits
its book (a nursery firm on an architect's memoir). The trial project is of an earlier draw of the generator
and is scratch: no command removes a project.

## Lessons 2 to 4 planted, and a cataloguer's habit, measured (2026-12-22, later)

BUILT: `training/lessons.json`, 34 records written by hand in a short form the generator expands (lesson 2,
namesakes: the two John Nashes, the two Charles Barrys, the two Voyseys, the two Uvedale Prices; lesson 3, one
person in several spellings: Jekyll, Lutyens, the two Loudons, Robinson, Repton; lesson 4, the institution's own
people and bodies). Several of these are real books, so that a learner can look them up: the README says which
kind of record is which. And ONE HABIT of the history made a lever: one ordinary book in seven is on a card of
Miss Calloway's (surname and initials, no dates), with the key knowing who it is.

MEASURED on `training-try3` (434 records, 589 strings, 551 distinct names in the key):
- 503 settled alone and as the key has them; 8 invented names made the project's own, as the key has them;
- **48 for a person** (about 1 in 11): 18 nothing found, 20 queued for the desk, 6 of the ordinary shelf, and
- **4 settled alone and WRONGLY**, none of them contrived, which is lesson 5 found and not planted:
  "Nash, John" with no dates is ONE string in three records, two the architect's and one the painter's, and the
  rules gave all three to the architect (the answer is a decision record by record); "Earle, C. W." went to a
  Charles Warrington Earle (1845-1893) and is Mrs C. W. Earle the garden writer; two cards more.
- Of 35 cards in Miss Calloway's hand: 4 settled alone and rightly, 28 left for a person, 3 wrong. So the size
  of the residue is turned by how many books she catalogued, without a line of hand-written lessons.
STILL SHORT of the 120 to 150: lessons 6 to 14 (bodies renamed and parts of bodies, places, a family, publishers
as written, subjects that subdivide, works, roles, dates), the archive and the photographs will bring it there;
the card rate is the fine adjustment. The key's "alone" for the planted names is my expectation and was wrong
for 9 of them (7 the rules settled rightly that I had left to a person): it should be SET FROM A MEASURE, not
guessed, once the lessons are all in.
HOUSEKEEPING: I said no command removes a project, and was WRONG: `Align remove-project --dataset X` says what a
project holds and removes nothing; `--remove --confirm X` removes it (what the plan has open is a workbench
BUTTON for it). `training-try` and `-try2` removed that way 2026-12-22; `training-try3` is THE trial project,
and each new trial removes the one before. The earlier line above ("no command removes a project") is wrong too.

## Every page must have something on it (the owner, 2026-12-22: "There are no families and checks here")

On `training-try3` the Families page lists nothing and every check counts 0. Both work; the catalogue gives them
nothing: every body and publisher is written one way each time, there is no "s.n.", no two entities for one
person, no place worth a second look. So the lessons are to be driven FROM THE WORKBENCH'S PAGES, not from my list
of seventeen: a table of every page and check, what must be planted for it to have real work on it, and the count
a trial shows. A page with 0 is a hole in the catalogue (or a feature a plain project can never reach, which is
worth knowing too).

| Page or check | Needs in the catalogue | On `training-try3` |
|---|---|---|
| The desk | names the rules cannot settle | 32 cards |
| Names nothing was found for | names under another spelling, and the institution's own | 42 |
| Families | a house written several ways: Thackwray's four imprints, the Institute's three names, the Horticultural Society and the Royal one, Longman's imprints over a century, a firm and its branches | 0; on `training-try4`, with the houses planted: 13 listed, 7 of them real work (below) |
| Check: entities that may be one thing | one person made twice (a card's "Jekyll, G." kept as the project's own beside Gertrude Jekyll; Miss Wynter as author and as subject) | 0 |
| Check: entities that are not names | "s.n.", "S.l.", "n.p.", "[publisher not identified]" in imprints | 0 |
| Check: people aligned to a namesake | a match to someone born after the book ("Nash, John" of 1823 given a later man): the wrong matches already found should LAND here, and one did not | 0 |
| Check: identifiers joined by a name alone | to read what it needs | 0 |
| Check: authors whose book another record cites | a real book whose author the authority's record cites (lesson 12) | 0 |
| Check: places that say too little | places of publication with namesakes: Cambridge, Richmond, Perth, Boston | 0 |
| Check: places the import aligned to a namesake | belongs to the 2024 import; a plain project may never reach it: to confirm, and if so it should not show | 0 |
| Variants, By hand, Set aside, For cataloguers | to read what each needs | not looked at |
| Output | the whole walk's end: written, checked, a version kept, one decision changed, two versions compared | not written |

NEXT, in this order: Families and the checks (they are what he looked for and found empty), then the rest of
the table, each row planted and counted on a fresh trial.

## Families that need work (the owner, 2026-12-22: "we need to invent some that require work, including maybe an AI lookup")

His look at `training-try3`: the few gatherings the Families page had were all really apart, nothing to decide.
BUILT: `training/houses.json`, seven houses written by hand, each name said to be the SAME thing, a PART of it or
APART, with the reason, and the generator puts each name in as many records as its line says (135 records,
`ELA-H`, lesson 6; the catalogue is now 569 records):
- **Longman**: eleven imprints of one house over 180 years, and "Longman and Broderip", music sellers, apart.
- **Thackwray** (invented): the firm under five names, and a memorial trust that is not the firm.
- **The institution itself** (invented): three names, its library a part, two other bodies of the town apart; its
  present name shares no word with the other two, so no gathering finds it: joined by hand.
- **The horticultural societies**: the Horticultural Society of London and the Royal one are one body; initials and
  Miss Calloway's abbreviation; a committee and the garden at Wisley are parts; Scotland and Massachusetts apart.
- **The architects' institutes**, **the South Kensington museums** (three names of one museum, a branch, and the
  Science Museum apart) and **the Veitch nurseries**, where the TOWN of the imprint tells Chelsea from Exeter and
  one name is a judgement. Veitch, Longman and the museums are the ones to ask the AI helper about: their answer
  is history a cataloguer would have to look up.

MEASURED on `training-try4` (569 records, 685 strings; `training-try3` removed):
- of the 58 planted names: 25 matched as the key has them, 11 matched to the authority's record OF THAT ONE NAME
  (the Library of Congress keeps a record for each of Longman's imprints: the key takes either, in a new `or`), 24
  nothing found, 6 at the desk; twice the rules knew more than my key (the RIBA's library and the V&A's, which is
  the National Art Library, have records) and the key is corrected;
- 98 of the 685 strings are a person's (it was 74 of 589): bodies 17, publishers 31, people 44, the rest 6;
- the Families page lists 13: thackwray (17 records to settle in 6 names), marrowfield (22 in 8), veitch (15 in
  6), society + horticultural (17 in 7), institute + architects (21 in 8), museum (2 in 1) and Longman's.

TWO FINDINGS ABOUT THE TOOL ON A SMALL PROJECT (his to decide; nothing changed):
1. **Small words become families.** A word is "common", and passed over, when it is in more than 40 names; this
   project has about 100 names of bodies and publishers, so "and" is a seed and Longman's family is "and + green +
   longmans + longman", 30 names with Macmillan and Co, Chatto and Windus and Faber and Faber in it. Likewise
   "press", "royal", "sons", "britain + great", "for + printed". On pmc-2026 the floor was never met.
2. **Every family is under the line.** The page says "from here on, the desk does as well" above ALL thirteen:
   the line is what ten desk cards settle, and here ten cards settle 103 records because Oxford University Press
   (73 records) and Macmillan (43) wait at the desk. True, and it tells a learner not to bother with Families.
   Once those cards are decided the line falls; the guide could say so, or the lesson order put the desk first.
NOT DONE: no family opened and decided, the AI helper not asked (his money), the checks still count 0.

FINDING 1 MENDED (the owner, 2026-12-22: "yes I think so. Some proportion that still leaves meaningful work"): a
word is common when it is in more than ONE NAME IN EIGHT of a small project (never fewer than ten names); the
floor of forty is met at 320 names, so a large project is as it was (pmc-2026 has 14,531 names: unchanged).
On `training-try4` (100 names, so twelve): "and" (23 names), "royal", "society", "institute" and "of" are no
longer seeds. Thirteen families still, now: horticultural (11 names), architects (8), veitch (8), marrowfield
(9), museum (8), thackwray (8), and Longman's as TWO, "longman" (9) and "green + longmans" (9), which a learner
has to see are one house; with five gatherings of nothing to pass over (press, sons, architectural, britain +
great, for + printed). The proportion is my choice from this one project's counts, not measured on others.
Finding 2 (every family under the line) stands.

## The checks, planted and counted (2026-12-22, afternoon)

BUILT: 23 records of lesson 7 in `lessons.json` (imprints that say nothing is known or hold a slip; towns with
namesakes; the institution's people entered a second time; a name whose only namesake was a child when the book
was printed; a person entered in the field for bodies). Trial project now `training-try8` (600 records; try6 had 592).

| Check | On `training-try6` | What was learned |
|---|---|---|
| Entities that are not names | **3** ("S", "?", "L") | "s.n.", "S.l." and "[publisher not identified]" never reach it: the collector knows them and makes no entity, which is right. What reaches the check is the slip. "n.p." (in four planted imprints) is not known to either and goes to the desk. |
| People aligned to a namesake | 0 | The rules now refuse the match themselves: "Earle, C. W." on a book of 1852 is QUEUED, not given to the Earle born in 1845. So on a plain project this check lists only what a person (or an import) decided wrongly: a learner can make it list one by deciding a card wrongly on purpose, which is a fair lesson in taking back. |
| Entities that may be one thing | 0 | It compares only entities that HOLD AN IDENTIFIER. "Wynter, Adelaide" as a person and as a body, and "Wynter, A." beside her, are all the project's own and are never compared. Where a plain project most needs this check (its own people made twice) it is silent. FOR THE OWNER: should it also pair the project's own entities of one label? |
| Places that say too little | 0 | Planted towns were matched ("Richmond", "Perth", "Kingston", "Boston": each to ONE place of the name, which one not yet read) or queued ("Cambridge", "Newport"). To read: whether an English book's "Richmond" went to Virginia; a plain project has no home place set, and the check that would catch it belongs to the 2024 import. |
| Places the import aligned to a namesake | 0 | Belongs to the 2024 import; a plain project cannot reach it. FOR THE OWNER: hide it where no import was made? |
| Places matched outside the home country (built 2026-12-23) | nothing listed: the trial has NO HOME PLACE | The four planted towns the rules settled all went abroad (the section at the end). With "United Kingdom" given as home the check lists all four (`Align places-abroad --dataset training-try6 --home "United Kingdom"`, read only): Boston, Kingston, Perth, Richmond, two of them with one place of the name at home. A project made by `build-project` is never asked where home is, so the page says "the project has not said where home is": the build, or a page of the project's rules, must ask. With a home place the RULES would also prefer the place at home, so fewer would be listed: to measure on the next trial. |
| Identifiers joined by a name alone; Authors whose book another record cites | 0 and 0, AFTER planting (2026-12-23, `training-try8`) | Eight real books planted as lesson 12 (`ELA-L1201` to `1208`: "Classical architecture" by a bare "Adam, Robert", "Creating paradise" by "Wilson, Richard", ...), each a pair the 2024 import got wrong on the first project. The rules as they stand get ALL EIGHT RIGHT with no person, by the record that cites the book (method `cited`): Robert Adam born 1948, not the one who died in 1792. So the lesson shows the automation, and the check stays empty. Likewise the 364 joins by a name alone on the trial are all ones the rules still allow. BOTH CHECKS LIST ONLY WHAT AN IMPORT OR A PERSON DECIDED AGAINST THE EVIDENCE, and a plain project has no import: a record's own identifiers ($0) are kept but not used by the reconcile. FOR THE OWNER: see the plan. HIS CHOICE (2026-12-23): the earlier catalogue's identifiers. It needed no rule change: I had read a stale comment, and the rules already take a record's own identifier ($0) as its cataloguer's decision. A planted name may now carry one (`had` in `lessons.json`); four of the eight carry the WRONG namesake's and one the right one. On `training-try9`: the four stand on the wrong person by the catalogue's word (Robert Adam who died in 1792, for a book of 1991) and **the cited check lists exactly those 4**; the other four are still settled rightly by the rules. The joined check stays at 0: nothing a catalogue can carry makes such a join. |

So of eight checks, one has work, one can be given work by a learner's own mistake, two are unreachable or silent on
a plain project, and the rest are to plant. The checks were built for a large imported project and it shows.

THE LEARNER STARTS IN THE WORKBENCH (built 2026-12-23, on his word that the training begins with importing a
file): "New project" on the list of projects takes `training/library.marcxml`, a name, a key and where home is,
and asks the back end for the build; the page "The build" (`/p/<key>/build`) follows it, says why it stops for
the families, and carries it on. No terminal. It needs the back end to have a folder of exports and, for a
learner who is not one of its owners, `Api__NewProjectsBy=anyone`. The learner becomes the project's operator.
NOT YET: the build from the workbench always stops for the families (the trials so far were built with
`--no-families`), so a measured run of this path is still to do; and a trial started this way is still removed
by command.

TWO CHECKS CHANGED on his word (2026-12-22: "yes I think so"; "yes, but the training will start with the user
importing a file, I think"):
- **Entities that may be one thing** now also pairs the project's OWN entities of one label, where a string was
  decided as each. COUNTED FIRST with the list's own condition: taking every entity of one label would have added
  2,750 pairs on pmc-2026, nearly all the placeholder a waiting string stands on; taking only those a decision
  settled on adds 54 there (read: "Harewood" a body and a place, "Taschen (Firm)" twice, "Stevenson, Robert
  Louis" with and without an identifier) and 1 on the trial ("Wynter, Adelaide" as a person and as a body).
  NOT caught, and not this check's to catch: "Wynter, A." beside "Wynter, Adelaide" (labels differ).
- **Places the import aligned to a namesake** is left out of a project that holds no identifier taken from an
  earlier alignment. A WORD ON "IMPORT": this check's import is the 2024 alignment whose identifiers pmc brought
  with it, not the loading of a file of records; a learner who uploads a file still has no such identifiers, so
  the check is hidden for them. If he meant otherwise, it is one condition to change.

### Where the planted towns were matched (read 2026-12-23, `training-try6`)

Six records of lesson 7 give a bare town as the place of publication, in a British library's catalogue.

| Written | What the rules did | Matched to |
|---|---|---|
| Boston | settled alone (vote) | Boston (Mass.), n79045553; TGN 7013445 |
| Kingston | settled alone (vote) | Kingston (Jamaica), n79018833; TGN 1016870 |
| Perth | settled alone (vote) | Perth (W.A.), n79011231; TGN 7001977 |
| Richmond | settled alone (vote) | Richmond (Va.), n79060700; TGN 7013964 |
| Cambridge | waits at the desk | |
| Newport | waits at the desk | |

All four that were settled went to the larger namesake abroad, and NO CHECK LISTS THEM: the only check that reads
places is the one for an import's identifiers, which is left out where nothing was imported. For a learner this is
the lesson itself (a town with namesakes), but it is taught only if something shows them the four. FOR THE OWNER,
nothing built: (a) a check of its own, "places matched outside the project's home country", which needs the
project to say where home is (the card already works out a home place for its hints); or (b) the rules hold a bare
town with namesakes for the desk, a change to what the rules decide, to be counted on pmc-2026 first. The key does
not yet hold places, so the four are not yet counted as wrong.

WHAT FOLLOWED (2026-12-23). The owner chose the check: "Places matched outside the home country" is built
(`checks?check=abroad`; each row offers "It is right" and "It is the one at home"; by record since the same
day: the row shows the records the name stands in, each ticked, and the buttons decide the ticked ones, so one
"Boston" can be Massachusetts in one record and Lincolnshire in the next). A project says where home is
at the build (`build-project --home "United Kingdom"`, which says so plainly when it is not given), afterwards
(`Align manifest --home`), or on the workbench's Settings page ("Where home is"). The trial was built again WITH
home, as `training-try7` (`training-try6` removed): the rules STILL settle the four abroad, because the rule that
prefers home gives way to a namesake abroad that is far more written about (Boston in Massachusetts against
Boston in Lincolnshire); I had said the missing home place was the cause, and it was not. So the check is where
the four are caught: on `training-try7` it lists exactly Boston, Kingston, Perth and Richmond, two of them with
one place of the name at home. That is the lesson with work to do in it.

## The output, from the workbench (2026-12-23)

The owner's word ("1 yes 2 yes"): the learner's work on the output is done in the workbench, with no terminal.

- **The build drafts the profile.** `build-project` has a step `output-profile` after the collect: every field of
  the export a row, what MARC itself settles filled in, the rest undecided. On the training file that is 28 rows
  with 2 undecided (008, the coded dates and language; 245 $c, the statement of responsibility). A profile the
  project already has is left as it is.
- **The build leaves the export for the writing.** Given the back end's folder of exports
  (`--exports <folder>`, or the variable `Api__Folders__Exports` the back end itself reads), it copies the file
  there as `<project>-<file name>` and records that name with the profile. Without the folder it says so, and
  the Output page says why it offers no button.
- **"What each field becomes"** (`/p/{project}/output-profile`, linked from Output and Settings): the table, the
  undecided rows first with a sample value and a choice. The learner says what the two rows are, or leaves one
  out with the reason.
- **"Write the output"** on the Output page: says how many fields are undecided and that their values will be
  written nowhere, writes into a new folder named by the date and time, shows the job's step and last lines, and
  then the folder to look through.

Not yet seen on a trial project: the next trial (`training-try10`) is built with `--exports`, with the back end
started with the same folder.
