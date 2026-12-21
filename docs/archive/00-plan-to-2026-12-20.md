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

## 0. Where things stand (2026-12-19)

**What this is.** A .NET library for Linked Art (model, dates parser, examples site: released, deployed at
linkedart.net) and, on the branch `de-pmc`, a tool that aligns the names in a collection's catalogue records to
authority files and writes the result as Linked Art: a store (PostgreSQL), a back end with an API
(`src/LinkedArtNet.Alignment.Api`, port 5300), a workbench that is a front end only (`src/LinkedArtNet.Workbench`,
port 5200), the command line `tools/Align`, and API documentation (`api-docs/`, Starlight, built locally). The whole
process on one page, each step marked built, part or gap: [17-end-to-end.md](17-end-to-end.md).

**Done so far.** The agreed order of 2026-12-03 (clean slate, an export analysed, MARC and the Met sets, a thin
Linked Art output, the API split, the desk again); three usability runs and the front page designed from them
(2026-12-13 to 15); the families page made to carry a decision out; the rule for the one a work's record names,
applied to pmc-2026 (2026-12-18). The plan as it stood before this tidy, with every count:
[archive/00-plan-to-2026-12-19.md](archive/00-plan-to-2026-12-19.md).

**WHERE TO RESUME.** The owner's design question (2026-12-18): help with alignment without conveying authority, above
all for the tired reviewer who presses what the card suggests. It is being answered by COMPARISON RUNS, Fable playing
the user on 56 seeded cards under different designs of the card: method, designs and every result in
[19-test-rounds.md](19-test-rounds.md), section C. Done: careful under A; tired under A and B; designs C
and D built and run on 2026-12-19 (wrong decisions by the tired user: A 5, B 2, C 2, D 8, where D's are one
trap and seven controls taken by first place once the tag was gone; all cleared). DESIGN E (more to go on, and
asking outside for more) is BUILT AND NOT RUN. NEXT STEPS, agreed 2026-12-19, in this order:
1. DONE 2026-12-19: design E's presentation mended before any run (section C of doc 19 says what and what not):
   the one-line description beside the candidate's name at full weight; "made from" not repeated in the panel; the
   candidates in an order that carries the evidence, or a plain word that the order means nothing; on a card of
   several candidates of one name the back end asks for more by itself, since a tired user presses nothing optional.
2. DONE 2026-12-19 (doc 19 section C: right one first on 47 of 50; local line speaks on 3 of 6 traps). A FREE CHECK: read the 56 seeded cards under E WITHOUT asking outside (`&hold=1`) and count on how many the local
   line alone tells the right candidate from the wrong; if few of the six traps, asking must be the default.
3g. THE CARD'S GROUND, AND CAUTION TO MATCH (the owner, 2026-12-20: "the key is the UI conveying a varying sense of
   caution each type"). NOT BUILT. The code can say what a card's answer would rest on, by the conditions of
   reports/q-library-word2.sql: (1) a candidate's own sources cite one of these books (the library wrong 0 of 10 in
   the second set's key); (2) a library's attribution alone, nothing against (wrong 4 of 20); (3) something against
   it, dates or a rival's sources (wrong 3 of 10); (4) no library names a candidate. Also computable: several
   people under one string (records far apart in date or subject; 5 of 50), and, where a helper has answered, the
   helper and the library's record pointing to different people (6 of the 7 wrong ones). NOT computable: subject
   fit (Williamson): that needs a reader. HOW, proposed: the card STATES ITS GROUND where the bold sentence stands,
   with the rate, not a warning (cautions became wallpaper): "Its own sources name this book" / "This rests on a
   library's attribution alone; in a checked sample that was the wrong person about one time in five" /
   "Something here stands against the library's attribution". The same grade then drives: how forward the
   helper's button stands; the order of the queue (the well-grounded cleared fast, the rest together); a CHECK
   AFTERWARDS listing every decision made on a library's word alone, with its take-back (the sensible minimum:
   the residue caught by a list). TEST before building: of the cards the tired user got wrong on the second set,
   how many each grade would have flagged.
   AGREED READING (the owner, 2026-12-20, after Clark, Jane: her heading "Clark, Jane Osborn" was in the store and
   not offered; ten minutes of research cleared it, "I wouldn't have spotted the issue unless I was really spending
   a long time"): NO WIDER MATCH BY DEFAULT (too many namesakes on every card for the few where a library is wrong,
   which no program can pick out: the evidence, the book's FIT with the heading's other works, is not on the card).
   This kind is RESIDUE; stop reworking the card for it. Instead, none built: (i) the rate stated, not a warning;
   (ii) the AFTER-LIST of decisions made on a library's word alone, with take-back, where a fresh person or a
   helper in a batch asks the one narrow question "does this book fit this heading's other works?" (the helper's
   medium confidence is a flag for it); (iii) ON DEMAND, one press: "others of this name in the store", folded.
   A FULLER HELPER, put to the owner 2026-12-20, none built: (1) a helper with one tool, "headings in the store of
   this name in any fuller form"; (2) a helper that looks things up outside (what the key's agents did: right on
   Clark and McKeown; about 8,700 tokens and minutes a card, so a batch, not a button; names and titles leave the
   machine, paid on his key: a standing word needed); (3) the narrow FIT question over the after-list. Proposed:
   3 as the sweep, 1 and 2 only for what 3 flags; always a proposal with its pages shown, never a silent change.
   AND McKeown, William (doc 19 D): the right heading "McKeown, William C." was in the store and not offered,
   while bracketed fuller forms were, at 0.85. COUNTED 2026-12-20 (doc 19 D): matching a further forename
   would add about 8 headings a card on average, over 20 on one card in fourteen: NOT as a default; on demand only.
3i. MOVING ON FROM THE CARD, agreed 2026-12-20 (the owner: "we could be here forever"; "we can always circle
   back"). No further usability run until something substantial changes, then once, on the frozen set. IN THIS ORDER:
   (1) DESIGN F IS THE DESK'S CARD: make it the default, mend the helper's numbering (its sentence's number is not
   the screen's place on five cards of 50). (2) THE AFTER-LIST: decisions made on a library's word alone, with
   take-back; the owner: a good thing to hand to AI IN BATCH, by the server's helper and also by the user's own
   agent and model on their own tokens (the question "does this book fit this heading's other works?"; see "the
   helper by the user's own agent", section 3). (3) THE LINKED ART OUTPUT, the main line: the owner wants to see
   how it turns out, where the knowledge the tool gained is added to it, and how the ARCHIVAL HIERARCHY comes out.
   For succession use ROB SANDERSON'S PATTERN (docs/upstream-issues.md section 7) though it breaks the published
   schema; keep a LOCAL SCHEMA of our own, more permissive for that case, which also gives him something to look at.
   Held as designs: the varying caution (3g), the fuller helper, the fuller-name match (count in doc 19 D).
3j. THE AFTER-LIST, COUNTED 2026-12-20 (reports/q-after-list*.sql; people of pmc-2026, decisions standing): joined
   to a heading that a library's record of the work names, where that heading's own sources cite none of the
   titles: 272 by the RULE "work" (of its 334) and 97 by a PERSON (of 221 human decisions): 369. Read 24: most look
   right (many are a fuller form of an unusual name, not level namesakes, so the one-in-five rate does not carry
   over). SHAPE PUT TO THE OWNER, not built: a check page listing them (name, heading, the book, who or what
   decided, open the card, take back); a FIT question per row ("does this book fit this heading's other works?")
   PART 1 BUILT 2026-12-20: the existing check "Names decided by a work's record" (checks?check=work) now also
   lists what a PERSON decided onto a library-named heading, says the ground of each row, and `alone=true` shows
   only the library's word alone; take-back by the rule's own or the desk's undo. BY THE LIST'S OWN CONDITION (all
   fields, the rule's record-level decisions, the stricter citation test) it holds 638 names, 573 on the library's
   word alone, 156 by a person: more than the 369 first counted with a looser test over people only. PART 2 BUILT
   2026-12-20: on that page "Have an AI helper read these": the questions out as a file (FitAdvisor; GET
   checks/work/questions), the answers in (POST checks/work/answers; table fit_advice, schema 26), shown on the row,
   "does not fit" listed first. NOT BUILT: the back end's own paid helper asking them at a press. As first shaped:
   asked in batch, by a file of questions out and a file of answers in (the user's own agent, as desk-help does) and
   later by the server's helper; the list then sorts "does not fit" first. A fit answer is a flag, never a change.
3h. THE SECOND SET RUN, 2026-12-20 (doc 19 section D): 46 decided, 38 right, 6 WRONG, 4 rightly left. Five of the
   six are cards where no single candidate is the answer (none is right, or two people). OPEN, each on his word:
   (a) the owner checks reports/set2/to-check.md (16 cards; Clark, Jane first); (b) MEND: the helper's candidate
   number differs from the screen's order on five cards; (c) "Same as NAME" and the bold "listed first" line are
   taken without a look: the ground's grade (3g) would have to speak there; (d) "none of these" and "two people"
   are the hard cases: the card makes taking one a single press and the right act several.
3f. THE SECOND SET, begun 2026-12-20 (the owner: no design removes every mistake, "the aim is a sensible minimum").
   50 waiting cards of people never opened before, drawn by reports/q-newset.sql in a fixed pseudo-random order:
   20 "a library's word alone, nothing against", 10 "something against" (dates, or a rival's sources), 10 "the named
   one's sources cite a title", 10 "a library names no candidate". Ids in reports/set2/ids.txt; cards as text in
   reports/set2/cards/; the KEY by two fresh agents with web lookups, blind to the designs, in reports/set2/key/.
   RULES: the set is FROZEN: not opened under any design, no design changed after looking at it; the owner checks
   the cards the key says a library got wrong; then ONE run of the design as it stands (F with the button; the
   helper's answers for the 50 made first, from the question text alone), and a second brief (another temper) if
   wanted. The seeded 56 are a tuning set now, not a test.
3e. RUN 2026-12-19 (the 18, F as changed, with the button): unchanged, Williamson taken again, no control lost
   (doc 19 section C). NEXT, on the owner's word, in this order: (a) DONE 2026-12-20, one repeat, every card decided alike, so a repeat is no second sample (doc 19): the same 18 run two or three times more,
   unchanged, for the run-to-run spread; (b) DONE 2026-12-20, about 670 of Williamson's kind, doc 19: the count of library-word-only cards mended (it read the kept works
   list as a heading's own source); (c) a NEW SET of about 50, key made blind to the designs, traps checked by the
   owner, frozen until a design is fixed. Small: the library's attribution is said twice on one candidate under F.
3d. BUILT 2026-12-19, RUN (3e): (1) design F's "its other works" leaves out the book of these records and says so
   once, quietly ("besides the book of these records, which a library credits to this heading"): 29 of the 56 seeded
   cards change; (2) the helper's pointer at a heading the work's record names is tagged in the work's box, and its
   answer says it is not one of the numbered candidates, with a link there (3 seeded cards). NEXT, on the owner's
   word: a short run of the same 18 with the button, to see what the 29 changed works lines do to the controls.
3c. DONE 2026-12-19: the helper's question carries what the work's record names (927a5b1); Opus asked again (no
   control missed, no trap taken), those answers KEPT on the 56 cards; FULL RUN of F with the button: all 56 decided,
   2 wrong (Williamson by the works line; Saunders, Ann onto a placeholder labelled "Saunders"), doc 19 section C.
   PUT TO THE OWNER, none built: (1) the works line where it only repeats the library's word; (2) the helper's
   pointer at a heading the work's record names is marked nowhere on the card; (3) a placeholder labelled by a
   surname alone taking joins; (4) the date line read as "reprint"; (5) where the button stands outside the test
   switch, and its cost if pressed on every bare card (9 of 56 here); (6) one-at-a-time against a batch.
3b. THE HELPER'S BUTTON, tested with no paid call 2026-12-19 (doc 19 section C): three models answered the 56
   seeded questions (Fable and Opus: no wrong link, no trap taken; Sonnet took one); Opus's answers are KEPT on the 56
   cards (sent in by claude, marked a test); test switch `?helper=stored` shows a kept answer on pressing. Short run
   of F with the button: all 18 decided, 1 trap taken, button pressed on the 3 cards that would have been left.
   TO DO, on the owner's word: the helper's question to carry what the work's record names (it said "local" on two
   cards whose right heading stood in that box); where the button stands; skips left by the runs (cleared how?);
   whether one-at-a-time answers differ from a batch's (a dozen cards re-asked singly).
3a. DESIGN F (`?design=f`; E with no endorsement on a library's word), built and SHORT RUN 2026-12-19: traps taken 1
   of 6 (Williamson, by its title in the wrong candidate's "its other works" line), controls 10 of 12 right, none
   wrong (doc 19 section C). NEXT, on the owner's word: the works line where it only repeats the library's word; then
   a full run of 56. ALSO GOING: the helper's answers to the 56 seeded cards by Fable, Opus and Sonnet from the
   question text alone (reports/ask/), to be scored against the known answers; then a test switch so "Ask AI about
   this card" shows a stored answer, for a tired-user run with the button and no paid call.
3. DONE 2026-12-19: traps taken 4 of 6, controls 10 of 12 right and none wrong; NO full run of E (doc 19 section
   C). Put to the owner: what the card says of the one a library's record names. It was: A SHORT RUN, about 18 cards (the six traps, the seven controls D lost, five plain), the tired user's brief as
   before; a FULL run of 56 only if that looks promising. Backup first; score and clear as section C says.
4. HELD until a run shows more information changes what a tired user does: a Wikidata reload with occupation, field,
   employer and places; other outside sources; the AI helper given the same answers (section 3, "MORE TO GO ON").

**After that, in the agreed order:** the open desk findings of the usability runs (section 3, "The desk"); the front
page's open points (section 3, "The workbench as a whole"); a second matching pass (section 3, "Matching and the
rules"); then the Linked Art output.

**Nothing is pushed since `45a126e`.** A push is the owner's. `main` is what is deployed and is far behind.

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
- Remote sources and a wider Wikidata for what no authority holds (A 8734, A 8777).

### Collecting, and someone else's project
- AN ARCHIVE AS A PROJECT (the owner, 2026-12-20): a collection known to be an archive might do without the work
  lookups altogether (an item is "letter", not a title a library also holds), so the desk must read sensibly with
  no work's record; a project says which evidence it has (the manifest). For the output: an item's own description
  is scant and the detail sits further up the hierarchy, so the item's HumanMadeObject or LinguisticObject must
  draw on its parents. Not designed. The desk's findings sorted by what is general and what is this catalogue's:
  doc 19 section D and the reply of that day.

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
  an eventual web page", "not framed in terms of alignment activity but as general information"; what AI gave at
  alignment time goes into the store in that neutral form, to be reused. And a balance: no copying of short strings
  that are linkable (ULAN, Wikidata lines; a page pulls those in when it draws, "That's linked data!"); our own
  knowledge, like chains of succession, "is genuinely new, not linkable in that form anywhere". BUILT same day:
  `EntityNote` (text, source beside it); the archive's authority notes on 1,840 entities; the relation and
  "not yet identified" statements reworded; a relation is a sentence naming both bodies (`FamilyRelation.Sentence`);
  on his word, BOTH HELPERS ARE ASKED FOR A PLAIN SENTENCE (and any later helper where it applies; the fit question
  judges a decision and has none): the desk helper's `about` (kept in desk_advice, shown on the card, written on the
  entity only where a person took that answer, marked a helper's and unchecked), the family helper's `in_words` on
  each relation (used in place of the made sentence). NO ANSWER HOLDS EITHER YET: the stored answers predate the
  fields, and no paid call was made; the first file of answers by his own agent will be the test. Relations of kind
  `published_with` and `other` with no sentence are not printed (desk notes; e.g. the V&A and the South Kensington
  Museum, 1899, is kept as "other" and so unsaid: a kind to mend at the Families page). Not checked: that keeping a
  family's answer carries `InWords` into the manifest. The decision behind an equivalent belongs in a change log.
- THE ARCHIVE written, first form (2026-12-20; `Align write-archive`, `Output/ArchiveDocuments.cs`): 9,421
  descriptions as 8,083 sets and 1,338 objects, all valid against the published schema. The owner, same day:
  a file stays a SET; not everything is about what the level above is generally about, so nothing is copied down
  as `about` (archival context on landing at one thing is for a page to show, from the hierarchy); the level's
  word stays a project type until upstream settles terms (docs/upstream-issues.md section 8). Was open:
  (a) a FILE is a set here and was an object in the 2024 output (`C:\pmc\full_output\archive`): which? (b) what an
  item inherits: now a note of the names of the nearest level above (970 descriptions), not an `about` of its own;
  (c) the level's own word ("Series") is a Type at an address of the project's. URL placed later the same day:
  1,796 are links to a library record's document (the address searches the catalogue for its number; 1,748 of
  1,780 distinct terms are record numbers), 677 web pages; and a sort value. pmc-2026 HAS NO SAVED OUTPUT PROFILE
  (pmc-families had "library"): copied onto pmc-2026 on the owner's word, 2026-12-20, by `output-profile --take`
  then `--put` (69 rows, 5 undecided). Added after: one set for the whole archive named for its keeper (the
  Repository field), the tops its members; CreatorName said as written under "Creator" (to be a link, the collector
  must put those 19 names on the desk). THUMBNAILS: bare file names of the archive's own scans (1,594, all .jpg),
  not addresses: the 2024 output built addresses on a catalogue host; the owner has no picture server's address,
  so they stay counted and unplaced until there is somewhere they are served.
  THE WHOLE of pmc-2026 written into one folder (`reports/out-pmc-2026-full`, 2026-12-20): 55,847 works and 58,130
  copies, 70,204 entities, the archive: 195,442 documents, all valid against the local schema. TO MEND: 7 of the
  1,796 archive links (4 records) point at library records the profile leaves out (journals, "missing"), so at no
  document: the writer should offer only records that are written. Not checked: that each linked record is one the library profile
  writes. Not placed yet, counted by the run: Thumbnail and its caption UserText1 (1,594; 2024 made a representation, which needs
  the picture server's address in the manifest), CreatorName (19, never put on the desk), RelatedRecord (31),
  Preservica (7). Not done: one set for the whole archive with the Centre as its keeper (2024 had it); a sort
  value; `write-output` and the workbench do not run it; field names are one system's, not a profile's.
- Not written: the archive's records; the sale as an Activity with its sellers and date; provenance (a former owner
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
