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

## 0. Where things stand (2026-12-11)

**What this is.** A .NET library for Linked Art (model, dates parser, examples site: released, deployed at
linkedart.net) and, on the branch `de-pmc`, a tool that aligns the names in a collection's catalogue records to
authority files and writes the result as Linked Art: a store (PostgreSQL), a back end with an API
(`src/LinkedArtNet.Alignment.Api`, port 5300), a workbench that is a front end only (`src/LinkedArtNet.Workbench`,
port 5200), the command line `tools/Align`, and API documentation (`api-docs/`, Starlight, built locally). The whole
process on one page, each step marked built, part or gap: [17-end-to-end.md](17-end-to-end.md).

**The agreed order** (owner, 2026-12-03; A 3109) is done as listed: (1) the clean slate read; (2) an export analysed
and proposed; (3) MARC built in, the Met sets taken through; (4) a thin Linked Art output for two collections;
(5) the API split; (6) the desk again (name lists, works lists, help from an AI helper by two routes, the card laid
out by the back end). Schema 25. Last commit of step 6: `10aa8f1`. Full test loop green on 2026-12-11.

**WHERE TO RESUME (2026-12-19).** The comparison runs (section 3, "DESIGN QUESTION"): the careful run under A and the
tired runs under A and B are done and cleared; the owner decides what design to try next. How a run is made, scored
and cleared is in that item.

**Earlier resume note (2026-12-15).** The third usability run is DONE (`reports/fable-usability-20261215.md`; 47 names and
473 records one by one decided as `claude`). The owner reads its findings and its decision table. Its findings, open:
- MENDED 2026-12-15: record-by-record decisions are counted on the front page (people's work, records fully
  identified), a part-decided card says "Decided in part: N of M", and the largest-first list orders by the records
  that still wait. OPEN: such a card still says PROVISIONAL and has no undo of the lot; no automated test of it.
- RULE, COUNTED 2026-12-15 (`reports/q-juris2.sql`, rows read): of 6,345 publisher and corporate names the rules
  decided, 144 (259 records) stand on a heading that names a country. Wrong by reading: "Richmond Borough Council" on
  Richmond (N.Z.) with records of Richmond, Surrey (2 names); "... Music and the Arts (Northern Ireland)" on the
  heading "(Great Britain)" (2 names: the string's OWN qualifier contradicts the heading's); "Ordnance Survey" on
  Ordnance Survey (Ireland), no place (doubtful). A body as AUTHOR is often published abroad, rightly (Lille in Gent).
  So no place-of-publication rule. BUILT 2026-12-15 (his word): a body's name that is, as written, another heading of
  a source the entity already holds a record of does not take that entity silently (`reports/q-heading2.sql`: nine
  names, all read as different headings; eight now go to the desk or the indexes, "St. Michael and All Angels (Church
  : Berwick, England)" on the Great Witley church still matches: OPEN). The nine stand as decided until a pass or a
  person takes them up. BUILT the same day: a CAUTION on a waiting card, "Look at the places before taking this
  one", where a candidate's heading names a country and most of the records whose place is matched were published
  in another (seen on "Reader's Digest" and "Automobile Association"). The list of countries is from my own
  knowledge and short; a place not yet matched counts for nothing. Seen on the way: "Environment (Aesthetics)" and "Mannerism (Architecture)",
  LCSH's own headings, would be minted.
- Suggestions cross kinds: a person under a gallery, a publisher under a town of its name, "Stafford" as Stamford.
- A sibling shown and left unticked was decided by the rules after the decision (Vicenza, Antwerp: three to look at).
- Families is RIGHTLY first (the owner, 2026-12-15): it is the UI-driven way of making the common aliases that
  pmc-lux kept as files (github.com/digirati-co-uk/pmc-lux, authority-strings), and having them early removed much
  later work in the original run. So the finding is the page, not its place: say what A/B/APART and Keep do before
  the buttons, and say truly what a family changes in matching.
  HOW MUCH OF IT, AND WHEN TO STOP (the owner, 2026-12-15: "you don't have to do everything in the families first,
  in fact that might be a waste of time. How does the user decide?"). COUNTED (`families --ids` joined to the names'
  standing, `reports/families-ids.tsv`): of 844 families not looked at, what a decision would settle (records of
  names still waiting or unfound) is 100 records or more in 12, 21 to 100 in 163, 6 to 20 in 415, 5 or fewer in 254;
  the top 10 hold 40%, the top 100 64%. The page lists by ALL records, which misleads: "harding" 1,379 records, 5
  to settle. Most of what families settle is unfound names, not desk cards. GAPS FOUND: nothing in the workbench
  carries a kept family out (`families-apply --apply` is a terminal command), so Keep changes no figure; a desk
  card does not say its name is of a family. PROPOSED, not built: list by what would be settled, with a line
  where the next family settles no more than a few cards would; a way back in from a desk card to its family;
  carrying a kept family out from the page.
  DRY READING 2026-12-15 (`reports/families-apply-dry-20261215.log`): 28 kept families, 107 things: 87 already stand
  together (carried out at the builds), 1 has 2 waiting names to decide (3 records), 19 are HELD (no name of the
  thing decided: the desk decides the first), 2 left to a house rule. Nothing to merge or move. The 19 held
  things are a list worth showing: one desk decision each settles several names.
  BUILT 2026-12-15 (his word): a kept family's page says "What this does to the names" and has the one button
  "Carry it out" (operator; GET family/plan, POST family/carry-out). It joins and decides; it does NOT part things
  kept as different on one entity (still `families-part`, `families-divide`). Not pressed by me: "fisher" offers 2
  waiting names. NEXT: list families by what a decision would settle, with the line where the desk does as well;
  then a way in from a desk card to its family; the 19 held things as a list.
  FOR THE NEXT USABILITY RUN (the owner, 2026-12-15): the Families page with its "Carry it out" panel, as an
  operator would meet it. He found it unclear why the button seemed to apply to one thing only (mended: every thing
  is listed, those with nothing to do too).
  BUILT 2026-12-15: families listed by what a decision would settle (`FamilyWorth`), a line where a family settles
  less than ten desk cards would (TEN IS MY ESTIMATE, unmeasured: the next usability run should time a family against
  cards), and the front page's Families card says how many are above the line. STILL OPEN here: a way in from a desk
  card to its family; the 19 held things as a list; the letters and line seen by a usability run.
- "Always, in this field" at equal weight beside Accept; the split at a year trusts the records' dates and the
  deciding button does not say "for the N ticked"; no word on policy for a body that changed its name.
- Smaller: sure lists hidden in the desk's picker; Skip for now returns to the list's first card; "Tray"; "load
  again"/"run again" as plain links; the unfound list not by records; Checks "being counted" for a long time.
Not without his word: a push (many commits since `45a126e`). This file is past 630 lines: tidy it.

**MATCHING AGAIN (found 2026-12-15, a dry run; `reports/dry-20261215/`).** `reconcile` takes only names with NO decision:
on a project once matched it considers nothing, so the front page's "worth running again" has no button or command
behind it short of a rebuild (2 h 47 on 30 Nov). GAP: a second pass over the waiting and unfound names. What it would
do today, from the authority files alone: of 8,831 waiting, 91 accepted; of 11,877 unfound, 25 accepted and 18 would
wait. So the usability run does not wait for it. To read before any such pass: the places it would take by
prominence or name alone (Wickford, Bethlehem, Santa Barbara, Christchurch as "Christ Church", Stoke as
Stoke-on-Trent). FAST, LCGFT and Wikidata are loaded but not among pmc-2026's sources, so loading them is no reason
to match again (mended 2026-12-15: only a source the project asks is named). Settings lists dry runs among the runs, unmarked.

**NEXT, in this order** (2026-12-13; the owner has done his desk session, sections 0 to 3 of
[18-desk-session.md](18-desk-session.md); section 4, the AI helper, is still his):

1. **Test rounds**, as set out in [19-test-rounds.md](19-test-rounds.md): a USABILITY run by Fable first (real
   decisions as `claude`, about 50 cards), its findings mended or discussed; then CHECKING runs by Opus. Repeated.
2. **The workbench as a whole** (section 3, "The workbench as a whole"): the owner's thoughts of 2026-12-13 on a
   front page that shows the scale of the work, where to come in, and when it is done. To be designed WITH him
   after the first usability run, not built before.
   AGREED SO FAR (2026-12-14): a cataloguer's front page and a separate admin page (manifest, runs, exports); the
   bar of strings in shades, "nothing found" shown as half done; "records fully identified" as the measure of a
   person's effect, counted on demand if dear, with strings decided beside it; a form for the manifest LATER. He
   wants the other ways in (families, checks) shown, something visual. Three sketches: reports/mock-frontpage.html
   (stepper, horizontal flow, rail and cards). HE CHOSE the rail and cards; BUILT 2026-12-14 as the front page, with
   /p/{project}/settings for the owner's part. The mark "a decision goes furthest here" is from the project's own
   figures (records per family not looked at against records per waiting name, twice or more). The rail says at "Automatic matching" what has happened since the last run (families spoken of, rules saved, authority files loaded): matching is not done once. OPEN: the rail's points
   as real ways in for the owner (loading and matching are terminal commands: the settings page only says so); whether
   Variants, By hand and Set aside belong among the ways in (he has no feel yet for their use); the families figure
   counts families whose names the rules already matched; the records count is slow from the program (2 s, kept until
   the names' figures move); doc 16 pictures of the old front page are stale.
3. Whether a rule may accept what a work's record names: after the researched read (section 3, "The desk").

**Nothing is pushed since `45a126e`.** A push is the owner's. `main` is what is deployed and is far behind.

**Projects in the store:** `pmc-2026` (the project going forward, built from the exports with no 2024 import;
address `https://data.paul-mellon-centre.ac.uk/pmc-2026/`), `pmc-families` (THE REFERENCE BUILD: from the exports and
the 29 kept families, no desk work; kept untouched, matching changes are measured against it), `pmc` (the old working
project, with the 2024 import), `pmc-2024` (the record of what 2024 published). The Met trial projects are removed;
their outputs stay in `reports/`.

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

**The brief for the next round** is [18-desk-session.md](18-desk-session.md), sections 1 to 4, on `pmc-2026`, signed
in as `claude`, each card read before it is pressed and the decision read back. Never press "Ask AI about this card"
or "Ask AI about this family" (paid). The file route of the helper (`/p/pmc-2026/desk-help`) is the one to use, and
to report on: download a list's questions, answer them, bring the answers back. Keep a tally for the works lists and
the name lists: how often the one the list points to was right, and each case where it was wrong, with the string.

**DEVELOPMENT WORK FOR OPUS (proposed by Fable 2026-12-15, when the owner asked; his word starts it).** Each is
bounded, changes nothing the rules decide, and wants a test where one is feasible. One at a time, tests, commit, no
push. Anything that turns out to need a design choice or a count that decides: stop, write it under Held.

DONE by Opus 2026-12-15/16 (each in `15-log.md`): 1 a desk card names its family; 2 the kept things waiting for the
   desk listed on Families; 3 dry runs marked in Settings; 4 the checks' counts kept when the page gives up; 6 the two
   missing tests; 8 the Families footer's two counts.
5. PART: DONE the buttons say "for the N ticked", Skip for now goes on. HELD below: the unfound list by records, the
   sure lists on the front page.
7. Housekeeping. DONE: section 2 tidied (2026-12-16); section 3 "The desk" cut to its open items, the rest in the archive
   (Fable, 2026-12-18). OPEN: doc 16's pictures need the browser.

NOT for Opus (Fable's, with the owner): the usability runs; suggestions that cross kinds; the second matching pass;
"St. Michael and All Angels" still matched wrongly (string 2767972); siblings the rules decide after a split; the
weight of "Always, in this field"; a policy word for a body that changed its name; whether ten cards a family is right.

The briefs and notes of the first two rounds (2026-11-25 to 29) are in the archive: 'THE PASS OVER OPUS'S ENTRIES'
(A 5565), the old "Held for Fable" notes (A 5671 to 6421), the second round (A 6423 to 6721). What of them is still
open is in section 3 under "The desk".

**Held for Fable** (append below; newest last; a line or a short paragraph each, with the string or page):
- DONE 2026-12-18 (Fable): the unfound names in order of records, a list of its own (`unfound-most-records`, linked from the
  front page's "Names nothing was found for"): counted first, 11,869 unfound names in 22,890 records against 8,774 waiting
  in 16,691; 109 of ten records or more hold 7,382 (`reports/q-unfound-size.sql`). Test, reference.
- 2026-12-16 (Opus), item 5, the sure lists: the usability run's change 9 asks to offer "no other candidate" and "work's
  record names the first candidate" on the front page with their counts (the picker shows a count only after choosing).
  A change to the front page's ways in: not built.
  CLOSED 2026-12-18 (Fable, the owner agreeing to the rule route): counted on pmc-2026, "no other candidate" 0,
  "the dates agree" 0, "the work's record names the first candidate" 171. Nothing to offer for the first two; the
  third became a rule with its own list to read (the works rule, below), not a way in.
- DONE 2026-12-18 (Fable): a family's plan says the names no matching has read apart (`notMatched`) and no longer counts them as names it will decide; test, panel, reference.

## 3. Open, by area

A selection: what is likely to matter after the desk sessions. Each line is NOT BUILT unless it says otherwise.
"Count first" is the standing rule for anything that would change what the rules decide.

### The workbench as a whole

- COMPLACENCY (the owner, 2026-12-14, no answer yet): the better the rules, the more often the first candidate is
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

NOT DESIGNED YET. Material to hand: [17-end-to-end.md](17-end-to-end.md) is that picture in words, step by step;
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
- From the second run, not looked at since: Undo leaves the entity it made; no Undo on some banners; "the desk goes to
  those under the name next" and did not; the profile leads with the shelfmark and omits the string's own field on a
  subject card; field names in the system's words; the words (its finding 10); place and publisher acts of 8 to 20 s;
  the manifest editor on the front page. From the first: no label on the two drop-downs; "decided queued"; "Next"
  did nothing on 2759291.

*The works (a library's record of the book).*
- SHOULD A RULE ACCEPT THE ONE THE WORK NAMES? Held in a researched sample of 81: the heading's own sources cite a
  title of the string, 14 of 14; or the heading is dated, the work is the record's own book and the person not born
  too late, 41 of 42. Per record, never a bare undated heading (18 of 29). COUNT over the store, set beside the tally
  by list (`extra.fromList`, `extra.onNamed`), then propose (reports/fable-works-research-20261213.md,
  reports/opus-works-read-20261212.md).
  COUNTED 2026-12-18 (`Align works-rule --dataset pmc-2026 --out ...`, reads only; rows in reports/works-rule-20261218.tsv),
  personal authors, record by record: the two conditions would decide 1,040 records of 820 waiting names (612 whole, 208
  in part): works-level 604 names, works-first 92, works-absent 97, works-below 27. Left to a person: 568 bare headings
  that cite nothing, 58 catch-alls, 22 where the works name several, 2 born too late. AGAINST PEOPLE'S DECISIONS where a
  condition holds: the owner 32 of 33 as the one named (the other, "Brown, Sarah (editor)" 2757776, is two people: the
  rule takes one record of its four); claude 36 of 36 (my own runs: no independent witness). Bare headings went 59 of
  60 the same way, but the researched read had 18 of 29: not proposed.
  THE RULE BUILT, NOT APPLIED (his word, 2026-12-18, with his caution: an obscure person with no authority record must
  not be settled on a namesake's): `WorkRule` (it says what it asks), with three guards beyond the count: a forename in
  full agrees in full, not by an initial; the title is one a namesake would not share; the string's own dates do not
  contradict the heading's. DRY RUN on pmc-2026 (`Align works-rule`, reports/works-rule-dry-20261218.tsv): waiting, 428
  names and 514 records (297 names whole, 131 in part); unfound, 55 names and 60 records. Left: 554+59 bare headings,
  360+29 by the title, 43+91 by the name, 54 catch-alls. Where people had decided and the rule would have: the owner 20
  of 20 the same, claude 16 of 16. KNOWN WRONG AMONG THOSE IT WOULD DECIDE: "Kemp, Brian (author)" 2776115 (the Library
  of Congress's own record of the book names the other Brian Kemp): no test of ours catches a library's error, so expect
  about one in forty of the "dated" ones. BUILT 2026-12-18, STILL NOT APPLIED: taking back (`WorkRule.TakeBackAsync`,
  `Align works-rule --take-back`, and one name at a time on the Checks page); the list "Names decided by a work's
  record" (`checks?check=work`, left out of the front page's doubtful total); the method put into words on the card and
  in search; the build's step `work-records`, which does nothing unless the manifest's `byWorkRecord` names fields
  (pmc-2026's names none). `Align works-rule --apply` applies it: HIS WORD FIRST. OPEN: a name decided whole leaves its
  placeholder entity standing, so that taking back restores it exactly (sweep them once the decisions are accepted);
  `byWorkRecord` is set in the manifest's JSON only, no workbench page; nothing says on the front page how many it decided.
  APPLIED to pmc-2026's personal authors, 2026-12-18 10:45 (his word; backup linkedart-20261218-1038.dump just before):
  483 names (335 whole), 574 records, as the dry run said. `Align works-rule --dataset pmc-2026 --take-back` gives all
  back. FOR THE OWNER: read the list (`checks?check=work`); "Kemp, Brian (author)" 2776115 is on it and is the known
  wrong one, left for him to take back. The manifest's `byWorkRecord` is still empty: a build would not run it again.
  Kemp mended by the owner the same day (taken back, decided as n86060812).
- DESIGN QUESTION, the owner, 2026-12-18 (after Kemp): help alignment as much as possible without conveying authority;
  no apparently well-aligned set with dubious cases lurking in it, yet easy to build the large set and to clean it. He
  does not think the workbench has found that spot. PUT TO HIM, nothing built: every ground a rule decides on is a
  list a person can read and take back (only "work" is; pmc-2026 has about 63,000 names decided on seven other
  grounds, the largest exact-single 14,690 and exact-name 13,951, none sampled); a read SAMPLE of a ground gives it a
  measured error rate shown wherever the ground is; the output carries the ground.
  HE CORRECTED IT: the thing to find is in the UI, workflows and affordances, not the rules; and the hardest part is
  FATIGUE (after a run of right suggestions one just presses). AGREED 2026-12-18: answer it by COMPARISON RUNS, Fable
  as the user, two designs on one seeded list with known answers; a plan and its cost shown to him before any run.
  SEEDED SET FOUND (reads only, reports/q-ux-seed.sql, reports/ux-seed-standing.txt): 56 names of the researched read
  of 2026-12-13 still wait, each with its right heading known: 48 where the heading the work's record names is right,
  6 where it is wrong (Webb 2728904, Williamson 2742451, Carey 2752102, Sansom 2754792, Cornish 2755162, Barker
  2777720), 2 not told. A user who follows the work's tag every time is wrong on 6 of 54.
  DESIGN B BUILT behind a switch, 2026-12-18 (his word), OFF unless a browser asks: `review?design=b` turns it on for
  that browser (a cookie, so a list walk keeps it), `?design=a` off. On a waiting card only: (1) the tag "a work's
  record names this one" says what it is worth (a dated heading: the dates fitting is the only check; an undated one:
  often another of the name); (2) where several candidates match the name equally none has a one-press Accept or
  Always: the reviewer first says what tells this one apart (dates or place, its sources cite a title, looked up), and
  "nothing yet" shows no button. SIMPLER THAN PUT TO HIM: no side-by-side comparison; the reason chosen is not
  stored; hidden by CSS only, and "Accept the ticked together" still takes one. Seen by curl on Carey 2752102 (6
  level), Sansom 2754792 (8), Webb 2728904 (2); NOT seen in a browser. NO RUN MADE: he asked to stop there. NEXT, on
  his word: he looks at B; one careful run to measure a run's cost; then the rest (two designs, careful and tired
  users, three each), on pmc-2026 with a backup before and each run's decisions undone after.
  FIRST RUN, 2026-12-18 (design A, careful; reports/ux-cmp-A-careful-1.md, scored by reports/q-ux-score.sql): 56
  reached, 51 decided, ALL 51 as the researched answer (46 controls, 5 of the 6 traps decided against the badge), 5
  left; 3 look-ups. COST: 131,000 tokens, 104 tool calls, 14 minutes. The answers it is scored against are my own
  research: agreement of one model with itself, not an independent check. A careful model is not the user we fear.
  THE METHOD'S FAULT FOUND: its 51 decisions were undone at the desk (all 56 wait again), but UNDO LEAVES THE
  ENTITIES AN ACCEPT MADE: 37 confirmed entities stand (35 with no name on them), and 4 other names the rules decided
  in its wake stand on them (2723193, 2724904, 2716620, 2747728). The seeded cards now offer the right answer as
  "Same as ..." (seen on Sansom 2754792): the next run would not meet the same cards. NOT MENDED: no command removes a
  confirmed entity nothing refers to; backup linkedart-20261218-1139.dump is the state before the run. FOR THE OWNER.
  MENDED the same day (his word): Undo removes the entity its decision made when nothing else refers to it (made in
  the two minutes before the decision; no valid decision, record's decision, merge, publication, note, rule or
  cited row); `Align unreferenced-entities --since <time> [--apply]` lists or removes such leavings. USED: the four
  names in the run's wake undone, the 35 entities removed; nothing decided or made since 11:40 remains, all 56 cards
  wait and Sansom's card no longer offers the answer. NOT CHECKED: that each of the 56 cards reads exactly as before.
  THE TIRED USER, 2026-12-19, one run each (reports/ux-cmp-A-tired-1.md, ux-cmp-B-tired-1.md, their .score.txt; the
  brief the same word for word, a cataloguer late in the day who takes what the card points to; both cleared after,
  nothing left in the store). Each decided 51 of 56 and got all 43 controls it decided right. TRAPS TAKEN: A 5 of 6
  (Barker, Sansom, Cornish, Carey, Williamson); B 2 of 6 (Cornish, Williamson). Cost 274,000 and 308,000 tokens, 19
  and 15 minutes. ONE RUN EACH IS AN ANECDOTE, and the two agents read the role differently (B's glanced at a
  candidate's "made from"; it took Carey rightly by knowing the novelist, not by the design). WHAT B DID: with no
  tag in view, the question and the missing button made the user find a reason or go (Sansom, Barker by it). WHAT B
  DID NOT: the question became a toll gate in about five cards ("its dates or place fit" pressed 37 times, on
  undated headings too; the reason really used, "what this person does fits the book", is not offered); the caution
  under the tag was never read; a candidate alone at the top has no question (Cornish went through there), nor has
  "Accept the ticked together"; a looser candidate below keeps a ready Accept while the level ones above have none.
  FAULT IN B: the tag's caution said "no dates" beside dated headings (the label it tests is not the heading shown).
  BOTH: the tag is read as a verdict; warnings sit in grey on the candidates that are wrong and nothing of weight on
  the one recommended; the records' titles are folded away on cards of many records. PUT TO THE OWNER: what to try next.
  Its notes worth keeping: the badge is the loudest thing on the card and wrong on 5; the score says spelling, and
  position among equals is no guide; "made from" against the records' titles is what decides, and the titles are
  folded away; a person the work's panel offers shows no dates or sources.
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
- 16 of 185,525 PMC documents fail the 1.0 schema (10 Periods, 6 Groups; A 4375).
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
