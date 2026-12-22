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

## 0. Where things stand (2026-12-21)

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
[archive/00-plan-to-2026-12-20.md](archive/00-plan-to-2026-12-20.md) ("step 3g" and the like below are in the latter).

**WHERE TO RESUME (2026-12-21).** The Linked Art output is the main line. The whole of pmc-2026 is written (195,450
documents, all valid against the local schema, at `reports/output/pmc-2026/full`) and can be looked through in the
workbench (the page "Output", built and usability-run that day). The owner then asked for the plan reviewed and what
comes next considered ("lots of things have been noted in the plan for later but I am beginning to lose track of
them"): THE MAP is that review; THE ORDER below he AGREED the same day, with three changes written into it. The plan as it stood before:
[archive/00-plan-to-2026-12-21.md](archive/00-plan-to-2026-12-21.md).

**THE MAP: everything open, in eleven themes.** A line each; the lines themselves are in the section named.

| # | Theme | What is open | Where |
|---|---|---|---|
| 1 | The output, to a first KEPT version | read it with the owner (the 56 "top" sets, names that are words and not links); a work's language is named from the authority index since 2026-12-21 (in the next writing); the archive is in `write-output` but has no profile; sale, provenance, roles | 3, "The Linked Art output" |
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
2. THE OUTPUT TO VERSION 1 (theme 1), a few days. Read it with him on the Output page and settle what the reading
   shows (HELD until he can give it his attention; the rest of this step does not wait for it); put the archive into `write-output` (DONE 2026-12-21) and a profile (open); make the creator and related names links; then KEEP a
   version, so that `compare-output` and a change log have something real to stand on. Then stop on the output:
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

From his desk session (2026-12-12):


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

*The card: order and what is marked.*
- The records still stand above the candidates (the owner: "the better clues may be later"; grouping by place makes
  the first group look like THE evidence). A field's count in the profile does not open just those records.
- Place order: better by the publisher's place, which the card already works out as hints, than by the home place
  (wrong for a place abroad, Launceston; the first British one wrong for Hatfield, Whitby, Nelson, Compton). The
  county before the town (Lincoln, Northampton, Stafford): count.
- A date near miss is still ruled out: 21 strings within two years (some 19 the same person, 2760688), 93 at three to
  five. A rule change, to propose with the count.
- Long dead: should such a candidate stand below an UNDATED one of the name? How many cards carry the words: not counted.
- A group: say on what "N records agree they are one thing" rests; untick one member; show what each record SAYS
  side by side and say when they disagree (nationality, trade).
- A group holding a live project entity at 1.00 beside a ruled-out record shows 0.00 and "why it waits" repeats it;
  "dates agree" where the entity's dates came from a string of the same wording (2729367). Count both.
- Project entities with no letter or map marker; one listed twice; one of the same name and dates at 0.00 (2772560);
  a one-source candidate whose dates agree waits and nothing says why (2753975 "Isabey").
- "Different in different records?" is overwhelming and he has never used it; the tray he uses little. Does each earn
  its place?
- Record by record at scale: the undated are decided by hand; no split by a field's value other than the date.
- From the second run, not looked at since: no Undo on some banners; "the desk goes to
  those under the name next" and did not; the profile leads with the shelfmark and omits the string's own field on a
  subject card; field names in the system's words; the words (its finding 10); place and publisher acts of 8 to 20 s;
  the manifest editor on the front page. From the first: no label on the two drop-downs; "decided queued"; "Next"
  did nothing on 2759291.

*From the third usability run (2026-12-15), still open.* (The report: `reports/fable-usability-20261215.md`.)
- A part-decided card still says PROVISIONAL and has no undo of the lot; no automated test of it.
- Suggestions cross kinds: a person under a gallery, a publisher under a town of its name, "Stafford" as Stamford.
- A sibling shown and left unticked was decided by the rules after the decision (Vicenza, Antwerp: three to look at).
- "Always, in this field" at equal weight beside Accept; the split at a year trusts the records' dates; no word at
  the desk on policy for a body that changed its name.
- A heading that names a country: the caution's list of countries is short and from my own knowledge; a place not
  yet matched counts for nothing; "St. Michael and All Angels (Church : Berwick, England)" still matches the Great
  Witley church (2767972).
- Families: whether ten desk cards is the right line (my estimate, unmeasured); the page not yet seen by a run.
- Smaller: "Tray" looks like a label; "load again"/"run again" as plain links; Checks "being counted" for long.

*The works (a library's record of the book).*
- THE RULE FOR THE ONE A WORK'S RECORD NAMES (`WorkRule`; built and APPLIED 2026-12-18 on the owner's word): a
  waiting name is decided, record by record, where the works name one heading, the name agrees by a forename in full,
  the title is one a namesake would not share, the string's dates do not contradict, and the heading is cited or
  dated. On pmc-2026's personal authors: 483 names (335 whole), 574 records. What it decided is the list "Names decided
  by a work's record" (`checks?check=work`), each row taken back there; `Align works-rule --take-back` gives all
  back, with no flag it is a dry run. The build's step `work-records` runs it only where the manifest's `byWorkRecord`
  names fields (pmc-2026's names none). It goes by a library's cataloguing, which was wrong once in the read sample
  ("Kemp, Brian", mended by the owner): about one in forty of the dated ones.
  OPEN: a name decided whole leaves its placeholder entity standing (sweep once the decisions are accepted);
  `byWorkRecord` has no workbench page; the front page does not say how many it decided; the title and name guards
  turn away many right answers (389 and 134 names: not tuned).
- THE OWNER'S DESIGN QUESTION (2026-12-18, after Kemp): help as much as possible without conveying authority; no
  apparently well-aligned set with doubtful cases lurking in it; easy to build the large set and easy to clean it. To
  be found in the interface and its workflows, not in the rules; the hardest part is FATIGUE. Being answered by
  comparison runs: [19-test-rounds.md](19-test-rounds.md), section C. The designs are behind a switch on the card
  (`review?design=b` or `c` for that browser, `?design=a` off). Not yet looked at: the same question for names the
  rules ALREADY decided (about 63,000 on pmc-2026 on seven grounds, none sampled, none with a list to read).
- MORE TO GO ON (the owner, 2026-12-19). BUILT as design E and `desk/{id}/more`: local Wikidata descriptions (on
  3,836 of 5,532 waiting cards of people) and a candidate's other records in the project, always; on a press, the
  heading's own record, its other works at the Library of Congress, Wikipedia. OPEN: the Wikidata load keeps only
  names, dates, description and identifiers (occupation, field, employer, places, notable works are in the dump and
  dropped: a reload would add them); the bare heading "Read, Peter" (n 2753646's fourth candidate) keeps a works list
  with a namesake's titles from before a fix ("Pull in" on it asks again); the AI helper could be given the same
  answers (his thought); what is kept is a few lines on each record asked about, no more. OTHER SOURCES OF EVIDENCE,
  from my own knowledge, none checked for terms or endpoints: VIAF, live Wikidata, ORCID and Crossref, ISNI, SNAC and
  Archives Hub, Art UK, RKD, the German, French and British national libraries, Library Hub Discover, Open Library,
  Companies House and the Charity Commission for bodies.
- THE HELPER BY THE USER'S OWN AGENT (the owner, 2026-12-19): whatever AI a person has on tap, at any scale, with no
  strong coupling. BUILT already: the file route (`desk-help`: download a list's questions as text, each with the
  answer's JSON shape and a hash; "Take in the answers"; the answer shown on its card, deciding nothing; `GET
  desk/questions`, `POST desk/answers`, 200 at most). NOT BUILT, put to him: (1) "Copy this card's question" on a
  card, and paste the answer back there; (2) a BASKET: "add to my questions" on cards as one goes, then one download;
  (3) the questions carrying what design E's "more" holds, so an agent without the web is not blind; (4) an agent
  that posts answers itself: only ever to `desk/answers` (advice, never a decision), with a key that can do nothing
  else, expiring, per person; not before the tool is on the web. Never an agent that presses the desk's buttons.
- The lookup asks for the title to its colon and keeps the first four works: the right book crowded out, 5,554 of
  11,288 works found name nobody the record names. Small: leave those out of "What the work says", or say so. A right
  person named by a DIFFERENT book is no longer shown ("Glenn Brown, 1966-").
- The works lists fall behind the card (2706591, 2708977). An undated bare heading without bracketed lines is not
  caught as a catch-all (2706662, 2708811, 2708851, 2708063). Offer both together where the work names someone absent
  and a top candidate is the same person in another source (Visscher: ULAN 500015243, LoC n80024100).

*Matching, found at the desk.*
- The right heading in the index and not offered: middle-initial headings (2745240, 2777509, 2749273, 2720484);
  day-dated headings (2708977); 2733561 (every candidate surname only); a bracketed qualifier at 0.85 under wrong
  1.00s (2756183, 2755162; "Göttingen (Niedersachsen)", "Brooklyn (borough)").
- Joined by a name alone: ULAN "active 1794" beside a bookseller is still joined (Bell, John); the other direction
  (LoC's one record joined to ULAN's dated one, 3,446 strings) is unguarded by the role test.
- Why the rule "cited" had not taken "Jenkins, David" (2705467): trace the next such with `Align evaluate --string`
  BEFORE it is decided; count the waiting strings with a citing candidate.
- An unfound card takes 3 to 6.5 s (timed 2026-12-18 with nothing else running; 9 to 21 s was measured beside my own list
  counting), a waiting one about 3: the search made unasked under its name. MENDED the part that tried every shorter
  form of a long name; the search's stages are timed apart at the card's foot. OPEN: the search of the project's
  entities, about 1 s.
- Reading a waiting string again takes 5.0 s on "Nelson" (0.05 s on most): find what grows with the candidates.

*For the owner's eye (data, not building).*
- The check "Identifiers joined by a name alone": 33 listed; the Flynn entity (uhhzajpa) still holds the designer.
- Entities the usability runs made or doubted: Munich (Germany), Gerard, Bangor for Gwynedd, "Temple, Philip, 1957-"
  (perhaps a duplicate of nb2010031434); "Thomas, Sarah, 1965-" (n96080422), "Martin, Simon, 1965-" (nb2015001136);
  Christopher Wood the painter for a writer (2708283). LoC duplicates to report: Bowett n95113506 / nb2003049513; Niven.
- Person decisions that lost identifiers, the same label on both sides: "Mr Colchester" 2713252, "Mr Richards"
  2716962, "Mr Shuttleworth" 2714239, "Mr Smallbone" 2725609, "Brockley".
- Backups: run at day end and before a reconcile (no schedule); a restore into a scratch database never tried.
- For the output: the succession of His Majesty's by Her Majesty's Stationery Office asserted, so a query for "HMSO"
  need not know to ask for both (the families' relations; upstream-issues section 7).

*Older, still open.*
- The helper: measured against cards a person decided (before anyone relies on it); a spend ceiling; "do this for
  me"; a follow-up exchange; the teaching manner; speaking unasked before a merge; what the works say put in its
  question; read-only lookups as its tools (A 3815, A 7776 the design).
- Lists not built: entities no record names; a name in the other order ("Brian Sewell" for "Sewell, Brian", by the
  name parser's reading); the 246 minted strings a work names; "two sources, the same years" (66) and "one candidate
  with the name exact" (426) as filters.
- The `/help` guide says nothing of step 6; doc 16's pictures are stale (the table at its end says which).
- Decisions for a group of a string's records: BUILT another way (tick the records, the buttons say "for the N
  ticked"; the split at a year). To check that it answers these, which waited on it: "Athens", "Viking", "St. Ives", "San Marino",
  "Kingston" (A 8460, A 7761 the design).
- Taking a merge back: a merge keeps no account of what it moved; needs a journal written at the merge (A 7760).
- A split of an entity, the opposite of a merge (A 8857).
- Small things on the card, noted by the Opus rounds and never built; the next round is to say which still cost
  time (A 5616 to 5640, A 6443 to 6460): a button that names no target on a search row; "Same as" from a search row
  not carrying the card's own identifier or a note; three banners for one act; the search needing every word, not
  finding "Surname; Forename" or a title between forename and dates; Keep as local defaulting to Person in a body's
  field; an archive card showing only what the cataloguers' identifier reaches; "seen 1 time" for a string in many
  records.
- The user run's twelve patterns (a fresh agent as a user, 2026-12-01), most not built: words not understood
  ("prominence", ALIGNED and CONFIRMED), the deciding fact not on the page, long cards, the "none of these" form
  (A 2076). Its 18 unsure decisions are unchecked (A 2037).
- An entity emptied of its strings stays "aligned" and is offered by search: wants "remove it, nothing uses it", or
  back to provisional (A 7474, A 6576).
- The cataloguers' list: raising a finding from a record on a card or an entity; kinds beyond "not a name"
  ("the identifier is wrong", "the dates are wrong"); filters; what a collect does with a mended row (A 7493).
- The scroll place: only a form that asks should keep its place (A 2386).
- A workbench page for the project's own rules (the manifest: readings, exclusions, body words, houses, the output
  profile). All are JSON and commands now; the vanilla principle says they must be makeable through the workbench.
- A workbench button to remove a project; a project built by `build-project` has no members.
- The Checks page: a third answer "this string is someone else"; the lists made behind it as the card's are (A 3960, A 6609).
- Rows of data waiting at the desk or the checks, not building: the wrong publisher alignments (Pilgrim Press, John
  Donald, Merrell and others; A 5642); the duplicates (A 5646); topics classed as places (some 28; A 5650); the
  fifth check (62 rows) and sixth check (12) on `pmc`; the 28 family things of `pmc-families`, one decision each.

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
- AN ARCHIVE AS A PROJECT (the owner, 2026-12-20): a collection known to be an archive might do without the work
  lookups altogether (an item is "letter", not a title a library also holds), so the desk must read sensibly with
  no work's record; a project says which evidence it has (the manifest). For the output: an item's own description
  is scant and the detail sits further up the hierarchy, so the item's HumanMadeObject or LinguisticObject must
  draw on its parents. Not designed. The desk's findings sorted by what is general and what is this catalogue's:
  doc 19 section D and the reply of that day.

- A TRAINING PROJECT (the owner's note, 2026-12-21): "A training dataset of fake MARC (and/or Dublin Core) that
  teaches you how to use the bench by exercising all its features." NOT BUILT. A DESIGN AWAITS HIS WORD:
  [20-training-project.md](20-training-project.md) (seventeen lessons, one table that makes the records and the
  answer key, a learner's own copy, a list not a score, a sliver of real authority records for tests; seven
  questions for him at its end).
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
  READ WITH THE OWNER, 2026-12-21, stop 1 (the top of the archive): 33 of the 56 tops were not collections; his
  2024 converter (`ShouldSkipRecord`, branch `pmc-2`) left them out, and on his word the archive writer now has
  LEAVE-OUT RULES kept in the project's rules (`archiveLeaveOut`; `Align archive-leave-out --dataset X [--put
  rules.json]`; kinds is, isNot, startsWith, blank). Set on `pmc-2026`: the Centre's institutional records
  (`MgtSubGroup`, and `RefNo` starting "PMC" for the two files that lack the group), not open, not "Catalogued",
  no level: 317 left out (237, 78 drafts, 2), and what sits under a left-out description goes with it (his word, of
  `XAPO/2/2/15`, a catalogued file under a draft): 318 in all, 9,103 written, 23 tops (22 collections, `WR556`). OPEN from it: (a) the institutional records are left out
  "for now": gather them under one set later? (b) the names of the left-out: counted, 11 entities are named in them, NONE only there (one is otherwise only in
  the archive's authority file); the 2024 converter wrote every authority of the file whatever was skipped; (c) no workbench page sets these rules (the archive
  still has no profile page); (d) the whole output is to be written again with the rules (`full-3`). Stop 2 (a collection, down to an item): "What points here" felt odd for walking down, so a document that is in something or holds something now has a TREE beside it ("Where this is": the levels above, this one, its contents in order, 200 at most then "all N"; after Getty's and Wellcome's archive pages; membership is no longer listed under what points here). Not yet: the fellows of this one beside it (Wellcome's way), previous and next. CREATORS AS LINKS, his word 2026-12-21: the collect makes a string of each `CreatorName` (field "creator"; one written exactly as an authority name is that name's string) and the writer gives a set `created_by` where it is decided, the name as written kept beside it; `pmc-2026` collected again (backup 16:18): 19 creators, 2 already an authority name's string, 17 NEW STRINGS UNDECIDED until a reconcile (his word) or the desk: OPENING ONE AT THE DESK HAS THE RULES DECIDE IT (my look at "Waterhouse; Sir Ellis Kirkham (1905-1985)" decided it exact-name onto the project's Waterhouse; 16 remain); the card's record line now says "named as its creator" in place of "from <creator>". The entity page and the desk helper's question say it too (built, NOT YET RUNNING: a restart of both programs, held while he reads). WHAT THE RULES WOULD MAKE OF THE 16 (evaluate, nothing written): 7 onto an entity the project has (Wright, Haldin, Sunderland, Nicolson, Surry, Millar, Roberts), "Paul Oppé" accepted onto ULAN's "Oppé, A. Paul" at 0.93 (CHECK: the project has an Oppé already), Waterfield queued, 7 a new entity (Sharp, Simpson, Ingamells, Hayes, Joyce, Ford, and the Centre itself, which is no person). A reconcile is his word; then write the output again for the links. Was:  the creator and letter writers as links (the collection's "Creator: Paul Oppé" is a note of words though the person has a document). Stop 4 (a record number that is an ISBN): his word, a profile setting `recordNumberMayBeIsbn`: a record number with an ISBN's form that passes its check digit is written as an ISBN too, the record number kept; set on `pmc-2026` (counted in a scratch writing: 12,577 written where the record states no ISBN, 470 where it states another, 5,424 already stated, 132 with the form that fail the check); in the next whole writing. Stop 5 (publishers as one-off bodies): HIS WORD, yes: "X in association with Y" and its like are modelled so that aggregation by a publisher reaches them; he warns of "and" ("... with Irish Museum of Modern Art and Tate Gallery St Ives" is two, "Thames and Hudson" one). DRY RUN done (a script over the publisher strings, nothing written; the list is `reports/publisher-phrases-dry-run-20261221.tsv`, the script beside it): 978 strings (1,160 records) with "in association / collaboration / conjunction / cooperation with, on behalf of", 110 (401 records) "for X by Y"; 1,035 fall into two bodies, 31 into three, 1 into four, 21 have one side only; a half is cut at "and" ONLY where every piece is a publisher of the project in its own right (30 strings), a comma only in a list that ends "and"; 304 strings have every part aligned to an authority already, 211 more every part a publisher of the project, 448 have a part not seen before (634 distinct new names), 125 no part known. BUILT the same day on his yes (NOT APPLIED): a list field's rule gains `joined` (the project's `joiners` cut a list too), `forBy`, and `stated` (a value's parts as a person said them; one part keeps it whole); the reconciler and the library collector cut by the one rule; `Align joined-names --dataset X [--context publisher] [--out list.tsv]` is the dry run as a command (pmc-2026: 1,042 values, 1,506 records: 996 into two, 41 three, 5 four; 29 cut at "and"; 290 every body aligned, 202 every body known, 445 some new, 105 none known, 611 distinct new names; today 994 minted, 37 exact-name, 6 list, 5 by a person, which the apply leaves alone; list in `reports/joined-names-dry-run-20261221.tsv`), `--apply` saves the rule, states the 29 cuts and decides the values afresh in one run (`undo-run` takes back; `--take-back` takes the rule off). APPLIED to pmc-2026 on his yes, 2026-12-21 evening ("yes and yes. But don't reconcile yet"): backup `linkedart-20261221-1707.dump`; run `run-20261221-170834-gzq82d` decided 1,031 values as lists (5 a person decided left alone; `undo-run` takes back, `--take-back` the rule), the library collected again (every collect now cuts lists by the project's rules, not only one that makes strings); publisher lists 305 → 1,336; 671 NEW MEMBER NAMES WAIT UNDECIDED, each with its records, FOR A RECONCILE ON HIS WORD (the apply was changed to decide no member, `decideParts: false`; opening such a card at the desk decides it, so I open none). After the reconcile: remove the one-off bodies left with no string (`RemoveOrphanProvisionals`, check its command first), then the output again. THE DESK'S ACTION BUILT the same evening: on the card under "Something else", "It is more than one name": a box with the proposed names a line each (the rule's cut, else a cut at "and"), act `members`; the names are kept as the value's stated parts, get its records at once, and a larger value that holds it as a member reads as the names within; Undo forgets it. Only in a field the rules read as a list (pmc: publisher, corpauthor, place). OTHER FIELDS (his question): the rule is per field, `Align joined-names --context corpauthor` (9 values in pmc-2026, not applied: his word); a personal-name field is not a list in pmc (one person an element; its 8 values with "and" are titles and one artist's name), so the desk's action is not offered there: for a project whose export joins people in one value, to design (a list rule with an empty separator, or the action allowed on any field). "for X by Y" writes both as publishers, not X as the commissioner. STOP 6 (Tate), his answer 2026-12-21: unsure; the building that was the Tate Gallery is now Tate Britain, one of a group; in a collection with so many references "take control" at the bench and set it up by hand, or rules in the profile? MY PROPOSAL, awaiting his yes: both are one thing, the Families page (a kept family is the project's own knowledge, in its rules): a family "Tate" with Tate Britain, Modern, Liverpool, St Ives and the publishing arms as parts; "Tate Gallery" stays the body the authorities call so (779 records, LoC n80046785) and is not split by date; "Tate Britain" is set aside as another name of it so it is only a part; the one-off Tate bodies (about twenty, most now cut by the publisher rule) checked after the reconcile. MISSING for it: a way to say "formerly" / "became" between two entities with a date. STOP 7 (a person), his answer: right for the default view; WISHES, not built: a "pull" button on an entity that brings more from what it links to directly (first from the Wikidata facts already loaded, no outside call), and a map on a place; both would show mistakes sooner. Count first: places with coordinates. STOP 3 (a book and its copy, "Constable at Petworth"), his question 2026-12-21 evening: how would a rule pull Constable out of the author field as a subject? MY ANSWER, awaiting his yes: the field says it, "Constable, John [1776-1837] (artist)", and the output profile already gives each role an activity; "artist" is set to Creation (239 records); set to Other it is written as what the work is about. Risk: an artist's book, where the artist did make it. NOT CHANGED.
  BUILT that evening on his word ("what can you build while I am away, then do the reconcile"): (a) THE RECONCILE, backup `linkedart-20261221-1737.dump`, run `run-20261221-173907-aent8j`: 686 names (670 publisher members, 16 archive creators): 204 onto an entity the project had, 98 accepted from the authorities, 82 queued for the desk, 302 new bodies of the project's own. (b) Tate: THE FAMILY WAS ALREADY KEPT (his, 2026-12-02: the parts, the renamings of 2000 with their dates: the "small new thing" exists as the relations `renamed_to` and `succeeded_by` with `when`), so nothing new was designed; the output no longer writes as another name of a body the usual name of ANOTHER body it is connected to ("Tate Britain" on Tate Gallery). (c) the entity output leaves out the project's own entities no name stands on any more (1,842: the one-off bodies of values now read as their members, and placeholders whose name went elsewhere; kept in the store for an undo; written only if a document points at one). (d) THE PULL: an entity's page shows "What its identifiers link to" from the Wikidata facts already loaded (`GET entity/pulled`), each value that is an entity of the project a link to it; shown without a button, since it asks nothing outside (the page's older "Pull in from the sources" still goes out). (e) A MAP on a place: a fold that asks OpenStreetMap only when opened (coordinates from TGN; 1,907 of 2,811 places have them). (f) the whole output written again, `full-4`. NOT DONE: places on a person's page as a map; the pull's facts in the OUTPUT (they are Wikidata's statements, not ours: link, do not copy). CORRECTED by him the same evening: the pull and the map were meant for the OUTPUT PAGE (the Linked Art), the entity page having most of it already; BUILT THERE: a place's document has an "On a map" fold (its `defined_by` point), and "Pull in what this links to" (`?pull=1`, `GET output/{folder}/pulled`) lists every address the document points at, one step out, each in a few lines: a document of the output from what it holds, an authority's record from the store's copy; linked places have their own map fold. The entity page's section stays unless he says remove it. `full-4`: 193,753 documents, 433,948 links, none dangling, all pass the local schema; 68,828 entities (1,842 not written); 18 creators as links. STOP 3 again, his reply: "artist" as a subject may suit PMC and not another collection; "maybe decided per entity, with a profile-governed default". MY PROPOSAL, awaiting his yes: three layers: (1) the profile's default for the role (as now); (2) a general rule the profile can turn on: a maker who died before the work was published is what it is about, not who made it (Constable, d. 1837, in a catalogue of 2014) - COUNTED over the 239 records: 72 died before the year of publication, 116 have a death date not before it (to read: living artists, or dates that are not deaths), 50 no death date, 1 no year: so the rule alone settles under a third and the per-entity setting carries the rest; (3) a person's own setting on an entity ("as artist: subject / maker"), kept in the project's rules. BUILT on his word ("build the three layers", 2026-12-21, commit `0225882`): `OutputRole.AboutIfDiedBefore`, `OutputProfile.RolesOfEntities`, the entity page's card "Named in a role" (act `role-as`); the rule turned ON for "artist" in pmc-2026's library profile; the library records written again into `full-4`: 72 written as what the work is about, 193,753 documents, 0 dangling, all pass. OPEN: the 116 with a death date not before the year and the 50 with none are makers until someone says otherwise on the entity (no list of them in the workbench yet); no workbench page turns the rule on (the profile file through `output-profile --put`); the rule goes by the latest end the store holds, whatever source gave it. Stop 3 awaits his look at the result. Earlier seen: publishers as one-off strings ("Yale
  University Press in association with ...", about twenty under "Tate Gallery", one misspelt); "Tate Britain" both
  another name of the Tate Gallery and a part of it; "System-Assigned Number 0300104723" looks like an ISBN;
  "Class" on the text, not the copy; two accession numbers on one copy; "Archivist's note: P"; a work's language
  with no label; a letter's writer and recipient as words; "Constable at Petworth" as made by Constable (to check).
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
- Wellcome as a second institution; a QLever loader.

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
