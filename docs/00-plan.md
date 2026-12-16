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

**WHERE TO RESUME (2026-12-15).** The third usability run is DONE (`reports/fable-usability-20261215.md`; 47 names and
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

1. DONE 2026-12-15 (Opus): a desk card whose name belongs to a family says so and links to the family's page.
2. DONE 2026-12-15 (Opus): the kept things that wait for the desk listed on the Families page (`GET families/held`).
   Seen on pmc-2026 2026-12-16: 19 things, 133 records. It cost 4 s a page; now held ten minutes (made again when a
   name it offers is decided, or a family is said of or carried out): 1.1 s after the first opening.
3. DONE 2026-12-16 (Opus): dry runs marked "dry run" in the Settings list of runs (`dry` on the wire).
4. DONE 2026-12-16 (Opus): the checks' making was dropped when the asking page gave up (the front page waits 3 s), and
   begun again by the next; it now keeps what it made. On pmc-2026 the counts show after about 30 s, not 1 to 2 minutes.
5. PART 2026-12-16 (Opus): DONE the deciding buttons say "for the N ticked" while records are ticked; DONE "Skip
   for now" opens the card after it in its list and field. HELD for Fable (below): the unfound list by records, the
   sure lists on the front page.
6. DONE 2026-12-16 (Opus): tests for records decided one by one on the front page, and for carrying a family out that
   decides a name and merges an entity (a move is still untested). It found a mismatch, held below.
7. Housekeeping: tidy this plan (682 lines; the day's account to `15-log.md`), retake doc 16's stale pictures.
8. Families list footer: its count of families above the line includes those already spoken of (the front page's 194
   counts only those not looked at; the line falls near skip=200). Say so in the footer, or show both.

NOT for Opus (Fable's, with the owner): the usability runs; suggestions that cross kinds; the second matching pass;
"St. Michael and All Angels" still matched wrongly (string 2767972); siblings the rules decide after a split; the
weight of "Always, in this field"; a policy word for a body that changed its name; whether ten cards a family is right.

The briefs and notes of the first two rounds (2026-11-25 to 29) are in the archive: 'THE PASS OVER OPUS'S ENTRIES'
(A 5565), the old "Held for Fable" notes (A 5671 to 6421), the second round (A 6423 to 6721). What of them is still
open is in section 3 under "The desk".

**Held for Fable** (append below; newest last; a line or a short paragraph each, with the string or page):
- 2026-12-16 (Opus), item 5, the unfound list by records: the store's list walk (`NextForDeskAmongAsync`) takes only
  `queued` strings, so a largest-first list of unfound names changes a query every desk list uses; and whether to reorder
  the unfound list itself or add a list to the picker is a choice. Not built.
- 2026-12-16 (Opus), item 5, the sure lists: the usability run's change 9 asks to offer "no other candidate" and "work's
  record names the first candidate" on the front page with their counts (the picker shows a count only after choosing).
  A change to the front page's ways in: not built.
- 2026-12-16 (Opus), item 6: a kept family's plan counts a name never matched (no decision at all) among those it will
  decide, but carrying it out skips it in silence (the desk's Same as needs a decision to replace). Not met on a matched
  project (pmc-2026 has none undecided); met where families are kept before the first matching. Whether the plan leaves
  them out or the carry-out decides them is a choice. Found by the new test, which now queues the name first.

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

- THE FIRST USABILITY RUN (Fable as a new cataloguer, 2026-12-13; 50 cards, 48 decided as `claude`, for the owner to
  check; reports/fable-usability-20261213.md, read its ten findings). Most serious: (1) the HIGHLIGHTED FIRST CANDIDATE
  IS USUALLY WRONG on the works lists and "1.00" is only the spelling; the one the work names is never sorted first
  (2707430, 2770753); (2) impossible candidates shown at full length (2710478: ten men of 1625-1856 for a 1920 book);
  (3) dates misused (2758856 a dated string "nothing tells them apart"; 2760688 the right man at 0.00 for 1936 against
  1938); (4) one man offered twice with no way to join (ULAN candidate and the LoC heading the work names: 2711073,
  2711524); (5) the page too long, Skip/Next 6 to 12 screens down, "and 1 more" cannot be opened. Also: no label on
  the two drop-downs; the paid AI button is the first control; "decided queued" reads as a contradiction; "Next" did
  nothing on 2759291; "ask the web" is a paragraph only an AI answer box takes. GOOD, keep: the works section and its
  warning, the desk going on to the same name, "made from", undo. Entities it thinks wrong: "Thomas, Sarah, 1965-"
  (n96080422) and "Martin, Simon, 1965-" (nb2015001136). DESIGN WITH THE OWNER before building (1), (2) and (5).

  BUILT 2026-12-13 of (5): a bar that stays in view (the string, jumps, Skip, Next); the rarer answers and the ways
  out folded on every card; "and N more" opens ("show every record", `allRecords`). AGREED with the owner, NOT BUILT:
  (1) order by evidence then spelling, the one a work names first when its heading is dated or qualified, a bare one
  tagged only; highlight only where there is evidence beyond the name; the score said in words; (2) candidates ruled
  out by dates folded to a line each, never removed; a near miss in dates stays in play (count first). OPEN DESIGN:
  records against candidates above the fold; grouping records by place makes the first group look like THE evidence
  (his words: "the better clues may be later"); the tray, which he uses little. SEEN WHILE CHECKING: 2759291 Reynolds:
  the notice "one candidate's own source cites a record" stands on a CATCH-ALL heading, and highlights it.
  BUILT later that day: (2) candidates the rules ruled out are a line each with the reason, the full ones folded
  below (not on a decided card, never one holding a project entity); (1) the one a work names leads when its heading
  is dated or qualified and not a catch-all, the first is boxed only with evidence beyond the name or when nothing is
  level with it (`layout.leads`, `layout.highlight`), the score has words beside it; a catch-all heading no longer
  counts as citing a record; the foot keeps only Undo, Unskip and the note (Skip and Next are in the bar). NOT BUILT:
  the date near miss (1936 against 1938: "O'Neill, Terry" 2760688), to count first. BUILT: a PROFILE of all a
  string's records at the head of the records card (four records or more: 737 of 8,871 waiting strings; `RecordProfile`,
  `Align profile --string`): count, years, each other field's commonest values, the records dated far from the rest;
  the groups below all start folded. In code, no AI. TRIED AND LEFT OUT: "shares nothing with any other record" (read
  on 50 strings: noise). OPEN: the records still stand above the candidates; a field's count does not yet open just
  those records (its name regroups by the field).
  DATE NEAR MISS, counted 2026-12-13: 1,443 date conflicts on 509 waiting cards; 21 strings have a candidate ruled out
  for dates within two years (read: some 19 the same person). BUILT on the page: such a candidate is not folded and
  says so; the rule still rules it out (changing the veto is a rule change, not made). 93 strings are 3 to 5 years off.
  PLACES (the owner at "Southampton", 2026-12-13): BUILT the gazetteer's kind of place on the candidate ("inhabited
  place", "unitary authority") and in the per-record choices. OPEN: TGN's unitary authority Southampton is joined with
  LoC's "Hampshire (England)" through its variant "County of Southampton" and offered as "Same as Hampshire": count
  how many groups join a TGN place to a LoC heading of another name before changing the join. COUNTED 2026-12-13:
  140 waiting cards join a TGN and a LoC record "placed through tgn"; on 29 the two names differ. Of 30 pairs read, some
  20 are one place in two spellings (Antwerpen/Antwerp, Chennai/Madras) and some 10 are two places (Southampton/Hampshire,
  Berwick/Berwickshire, Brooklyn/Hills River (P.E.I.), Bethlehem/Carmel (Ind.), Northampton/Fish Pond). The join to read:
  the LoC heading's VARIANT name carried it, not its own. RULE CHANGED 2026-12-13 (the owner's word): a heading is placed
  through a holder only when its own name is the string's or one of the holder's (`OwnNameIs`). On the 140 cards: the
  two-place joins are gone (Hampshire, Hills River, Carmel, Gorham, Pine Grove, North Kingstown), the two-spelling ones
  stay. NOT YET RUN on the store: it takes effect on cards at the next back end start, and on stored decisions at the
  next reconcile, which would then settle by vote at least Southampton (two strings), Wickford, Santa Barbara and
  Bethlehem: READ what each takes before that reconcile.
- SECOND USABILITY RUN, 2026-12-13 (`reports/fable-usability-20261213b.md`; 42 cards, 36 decided; NOT YET READ BY ME OR
  ACTED ON). Its ten, most serious first: (1) wrong candidate first or marked out (the work tag on the wrong Peter
  Bower; Bangor, Maine before Gwynedd; a Manitoba airport for St Andrews; an empty placeholder tinted); (2) "N records
  agree they are one thing" sometimes untrue (Flynn, Tom 2707226), no way to flag a bad entity from the card; (3) "nothing
  tells them apart" when subject dates, the publisher's town or impossible dates do; (4) things decided that it did not
  decide (variants left unticked; "Same as what you just decided" on another kind of thing); (5) no sign a decision made
  a difference: Swindon, 153 records, then Decided DOWN one and Unresolved UP one on the front page, three totals
  disagree; (6) record-by-record does not scale (H.M.S.O. 201 records: no grouping by year, no "all the rest as");
  (7) same-name places (three identical Saint-Etienne lines; Munich absent for "Munchen"); (8) the card moves (search
  reloads to the top, the deciding button changes side, Skip says nothing); (9) place and publisher actions 8 to 20 s;
  (10) the words ("no silent answer", "prominence stands aside", Tray/PROVISIONAL/STORE; "may name two people" wrong
  4 of 4). TO CHECK: entities it made (Munich (Germany), Gerard, Bangor for Gwynedd, Temple, Philip, 1957- which may
  duplicate "Temple, Philip" nb2010031434); "Coombs, David (introduction by)" and "Verona" settled by the rules after.
  READ IN FULL 2026-12-14. MENDED that day: a decision says the records it carried ("153 records now say ..."); Skip
  says what it did; "1 identifier"; the paid AI button at the foot until asked; an empty placeholder never leads; "may
  name two people" by dates only of the leading choice; search returns to its section; a looked-again card names WHICH
  candidate the rules would take and shows it first (the owner at Southampton). NOT LOOKED AT IN THE BROWSER (Chrome was
  not connected). STILL OPEN from the run: place order by sitelinks puts America before Britain (Bangor, Sherborne, St
  Andrews: use the records' publishers and the home place); joins that are untrue (Flynn, Tom entity uhhzajpa holds an
  American designer's ULAN; Davies 1970; a Manitoba airport with a rural municipality); Munich absent for "Munchen"
  with umlaut (2707131); candidates dead long before the record not marked for authors (2707062, 2707582, 2705432);
  an unticked variant decided by the rules after (Coombs, Verona); record-by-record at scale (H.M.S.O. 201 records: by
  year, "all the rest as", the telling field as a column); front page: "Decided" counts strings on an entity so a
  by-record string moves to "Unresolved", three totals and no figure for what is left; the manifest editor on the front
  page; field names in the system's words; place and publisher acts 8 to 20 s; the words (finding 10); Undo leaves the
  entity it made; no Undo on some banners; "the desk goes to those under the name next" and did not; profile leads
  with the shelfmark and omits the string's own field on a subject card.
  PLACE ORDER, counted and built 2026-12-14: of 181 waiting place cards 24 had a place abroad first with a British one
  below; read against their publishers some 21 are British. Now the home place leads among level candidates unless the
  rules found one "the prominent one" or the string carries a qualifier (order only). KNOWN LIMITS: it is wrong where
  the place is abroad (Launceston, Tasmania: now second); in four of the 24 the first British place is not the right
  one (Hatfield, Whitby, Nelson, Compton). BETTER, NOT BUILT: order by what the records say (the publisher's place:
  "Falmouth Art Gallery", "Queen Victoria Museum"), which the card already works out as hints for a group of records.
  UNTRUE JOIN TRACED 2026-12-14 ("Flynn, Tom, 1956-" uhhzajpa: LoC's art writer with ULAN's "American designer,
  contemporary"): the rule "ulan's one record of the name, which loc dates" joins ULAN's only record of a name to
  LoC's dated one and a vote accepts. COUNTED: 139 strings decided by vote on it (56 keywords, 42 keywords:head, 35
  persauthorfull of which 28 carry a written role, 4 archive, 2 publisher); 42 where ULAN says only "contemporary" or a
  century. Of 40 read (my own knowledge, unchecked) some 30 right, 8 to 10 wrong or doubtful: an author, bookseller or
  publisher joined to an artist of the name (Evans, Mark [1954-]; Schmidt, Georg [1896-1965]; Bell, John (bookseller)),
  or ULAN's own dates at odds (Wilson, Edward, 1872-1912 with "active 1874"; Blathwayt 1688-1742 with "born ca. 1649").
  RULE CHANGED 2026-12-14 (his word): the lone record is not joined where it was at work before the string's person
  was twelve, where its description gives a birth over five years off, or where its source gives it only a span of
  years (or a quarter-century "flourished") and the string is written with a role not a maker's. Run over the 139:
  27 refused, the refused record SET ASIDE (his word) so all 27 are accepted on the dated record alone, none to the desk. The other direction (LoC's
  one record joined to ULAN's dated one: 3,446 strings, 267 with a role) is NOT changed by the role test and none is
  refused by the dates test. NEW CHECK "Identifiers joined by a name alone" (checks?check=joined): 33 listed; take the
  identifier off, or say they are one person. OPEN: (b) the mirror is unguarded: a string with working dates joined to a record
  born too late for them ("Kennedy, Joseph, op 1861-1888" with LoC's 1858-1937), not counted; (c) ULAN "active 1794"
  beside a bookseller is still joined (Bell, John).
  HALF AN ENTITY WRONG, BUILT 2026-12-14: on a card, under a project entity holding two or more identifiers, a fold
  lists each with what its record says and takes one off (desk act entity-identifier-off; noted on the entity; not its
  last one). Seen on 2707226; the button NOT pressed (the Flynn entity still holds the designer: his to press, or at
  the check "joined"). STILL OPEN from finding 2: say on what "N records agree" rests; untick one member of a group.
  LONG DEAD, SAID 2026-12-14: in a field that names who made or issued a record, a candidate whose life ended more
  than 25 years before the first record now says so ("died 1728, 294 years before the record this string is in
  (2022): the author of a reprint, or a namesake"). Words only: no score, order or decision changes. NOT COUNTED how
  many waiting cards carry it. OPEN: should such a candidate stand below an undated one of the name?
  THE WORK TAG OVER A GROUP (the owner, 2026-12-14, at "Flynn, Tom"): "a work's record names this one" stood over a
  group of LoC's writer and ULAN's designer and read as if both were supported; one work of four records names only
  LoC n97085673. MENDED: over a group the tag says which record. SEEN, OPEN: the works lookup by title alone brings
  wrong works ("Sean Henry" found "Henry VIII : royal beheader" by Sean Price; "Ben Johnson" a book of 1638); they
  name no candidate here, so did no harm, but nothing checks the work found is the record's book. Not counted.
  A CANDIDATE ENTITY ON A CHECK'S LIST (the owner, 2026-12-14: "the top candidate groups the Tom Flynns together so
  the instinct is to just accept"): its row on the card now says "Look before taking this one" with the check's
  words, and its group is not marked out. Seen on 2732781 (Evans, Mark). It reaches only what a check lists (33 joined
  identifiers, the namesakes, duplicates); a group of sources' records never yet an entity is not reached. OPEN, the
  general form: show what each record of a group SAYS side by side, and say when they disagree (nationality, trade).
  THE MIRROR COUNTED 2026-12-14 (a string with working dates, a candidate with a birth year, "dates not comparable"):
  250 live candidates on valid decisions; on 26 the work began before the candidate was twelve; 14 of those decided
  by the rules (single 5, vote 4, exact-single 3, exact-name 2), 9 waiting, 3 asserted. READ (my own judgement): where
  the birth is a LoC heading's year the match is wrong ("Browne, Joseph, op 1765-1783" on 1758-1835; Lee, Millar,
  Paul, Ritchie, Kennedy: all 6 rule-decided ones); where it is ULAN's it is ULAN's dates that are loose and the
  match looks right (Bridges, Judkins, Le Capelain, Norie). MADE 2026-12-14 (his word): a conflict where a birth its
  source states to the year puts the person under twelve when the string's work began; not where the work begins in
  the birth year, nor where the "life" is under 25 years (working years written as a life). Run over the 26: 13
  candidates ruled out; the LoC namesakes go and ULAN's artist is taken (Lee, Millar, Kennedy, Paul, Browne). ONE
  DOUBTFUL: "Webb, William James, fl 1853-1878" loses LoC's "Webb, W. J. (William James), 1844-1890" (at nine) and
  would be MINTED at a reconcile, where it waited at the desk: a full-name match with a loose date, perhaps.
  LONG DEAD FIRST, COUNTED 2026-12-14 (reports/q-longdead.sql; waiting author cards, deaths read from LoC headings
  only, so an undercount): of 5,257 waiting, 393 show FIRST a candidate dead more than 25 years before the first
  record; on 231 of them one alive at the records' dates stands level below ("Smith, Sydney (editor)" of 2013: the
  wit of 1771-1845 first, the one born 1980 at row 11; Johnston, Murray, Adair). Where none alive is below it is
  often a true reprint (Angelo, Henry; Chandler, Richard). MADE 2026-12-14 (his word): among level candidates, one
  long dead stands behind where one alive at the records' dates is level. And one alive then leads the level ones (his word, the same day). Order only; seen on 2731115.
  WORKS FOUND BY TITLE, COUNTED 2026-12-14 (reports/q-works2.sql): of 11,288 works found for 5,002 records, 5,554
  name nobody the record names; of 25 read some 20 are other books (a title before its colon: "New lease of life"
  found Simenon). NO HARM TO THE TAG OR THE ORDER: both need the work to name someone of the string's own name
  (LocWorks.MayBe). The noise is in "What the work says", which lists them. OPEN, small: leave out there a work
  that names nobody the record names, or say so beside it.
  RECORD BY RECORD AT SCALE, COUNTED 2026-12-14 (reports/q-scale*.sql): of 8,831 waiting cards 6,431 are in one record,
  1,985 in 2-5, 365 in 6-25, 50 in more than 25 (2,601 records), 2 in more than 100. READ, the 50: nearly all are ONE
  body for every record, waiting because a person of the name is level (Methuen, Cassell, Collins, Longman, Spink);
  only "H.M.S.O." (201) and "HMSO" (86) divide by record, and by DATE (His Majesty's to 1952, Her Majesty's after).
  So no general tool is called for: what is, is a split of a card's records at a year, and the desk in order of
  records (181 cards of more than ten records hold 4,585 of the 16,400 waiting records). BUILT 2026-12-14 (his word):
  the desk's list "in the most records, largest first" (method=most-records), linked from the front page; and the
  split at a year: over a card's records, "tick those dated before/from <year>", then Same as decides the ticked ones
  (seen on H.M.S.O.: 26 before 1952, 8 undated left; not pressed). It ticks what is on the page, so every record is
  asked for first (now 500 a group). OPEN: the undated are decided by hand; no split by a field's value other than date. FOR THE OUTPUT (the owner, the same day): H.M.S.O. shows the Linked
  Art should say MORE than the records do, the succession of His Majesty's by Her Majesty's Stationery Office asserted,
  so that a query for "HMSO" need not know to ask for both; see the families' relations and upstream-issues section 7.
  MUNICH TRACED 2026-12-14 ("München", 2707131): TGN labels the city "München (Kreisfreie Stadt München)" with no bare
  form, and a label with brackets scores 0.85 against the bare name, below three hamlets at 1.00. 784 of 2.99 million
  TGN records are so labelled; 20 strings here are the bare name of one, and for most the brackets DO tell apart
  ("China (historical)", "Egypt (ancient)", "Florence (near)"). MADE 2026-12-14 (his word): where the brackets only repeat the
  record's own name (München, "Los Angeles (Los Angeles county)") score it as the bare name: 2 strings here.
  From the authority files alone "München" is now accepted by vote on the city (TGN 7004333 + LoC n79059670).
  "Göttingen (Niedersachsen)" and "Brooklyn (borough)" (both waiting) would not be reached by it.
- DATABASE BACKUPS (the owner, 2026-12-14): BUILT, tools/backup.sh <folder>: pg_dump of everything but
  authority_records' rows (reloadable; its "pulled" facts are not in the bulk files), seven dailies and four weeklies
  kept. First dump made to his Dropbox folder (linkedart\db-backups): 323 MB, 28 tables, 3 minutes. OWED: run it at
  day end and before any reconcile (no schedule is set up); a restore into a scratch database, never yet tried.
  different records?" is overwhelming and he has never used it; the usability run to say whether it earns its place.
- THE "DATES AGREE" LIST AND A GROUP AT 0.00 (the owner at "Marshall, Lambert, 1810-1870", 2729367, 2026-12-12): the
  entity's dates came from another string of the same wording while its ULAN record says 1809-1873, so "dates agree"
  is the string agreeing with itself; and a group holding a live project entity at 1.00 beside a ruled-out record
  shows 0.00, and "why it waits" says the best candidate scores 0.00. Count both before mending.
- THE WORK LOOKUP, MENDED WHERE IT IS READ (2026-12-12; `LocWorks.IsOfRecord`): a kept work is shown and listed only
  when its line ends at the record's main title or goes on with the record's subtitle or dates. The works lists went
  203/1,182/86/182/45 to 194/1,138/85/172/28. STILL OPEN: the lookup still ASKS for the title to its colon and keeps
  the first four works, so the right book can be crowded out (trial calls: a search with subtitle words found
  nothing for three titles, so LoC often has no record of the catalogue at all); and a right person named by a
  DIFFERENT book about them is no longer shown ("Glenn Brown, 1966-").
- SHOULD A RULE ACCEPT THE CANDIDATE THE WORK NAMES? An Opus read of 150 cards, nothing pressed (2026-12-12,
  reports/opus-works-read-20261212.md; its verdicts, not the owner's): right 40 of 40 in works-first, 55 of 60 in
  works-level, 25 of 25 in works-below (where the score's own first was another person on 17), 15 of 15 in
  works-absent. What it says a rule needs: NOT an undated bare heading (nearly every wrong one: 2706662, 2708811,
  2708851, 2708063, 2711487, 2708528); the WHOLE title matched, not the title to its colon (2707491 "Tom Hunter",
  2708023 "Glenn Brown"; 12 unrelated works in 150); not a string that is several people (2712911, 2708977,
  2711374). To set beside the owner's own decisions (the tally) before any rule. Page faults it met: two candidates
  of one label and the works section not saying which (2707994); "born 1985: too late" of a heading with no date
  (2718814); works-absent listing a card that has the person (2706591, 2713311); an existing entity that looks wrong
  (2708283, Christopher Wood the painter for a writer on Victorian art).
- THE RIGHT ONE LEFT OFF A CARD OF TWELVE ("Jenkins, David (author)" 2705467, 2026-12-12): LoC no99012319, whose own
  source cites the string's book, was among 15 level candidates not shown; the owner found him by a web search. Mended:
  a citing candidate is never cut. NOT TRACED: why the rule "cited" had not taken him (his decision changed the state
  before I could replay it; perhaps the citations were loaded after the run of 11-30). Trace the next such case with
  `Align evaluate --string <id>` BEFORE it is decided, and count waiting strings with a citing candidate.
- CATCH-ALL HEADINGS THE WORKS NAME (2026-12-12): a sixth works list, `works-catch-all` (58 strings), and a warning on
  the card; they are out of the five lists a rule is judged by. STILL OPEN: an undated bare heading WITHOUT bracketed
  lines is not caught (the Opus read's wrong ones: 2706662, 2708811, 2708851, 2708063); count them before a rule.
- HIS SECTION 3 (2026-12-13), counted by list: works-level 25 of 31 onto the one the work names, works-first 12 of 12,
  works-below 10 of 11, works-absent 4 of 4, works-several 1 of 4. No plain rule for works-level. A researched read of
  80 (web searches, nothing decided) is in reports/fable-works-research-20261213.md: read it before proposing a rule.
  OPEN FROM HIS COMMENTS: the works lists are worked out from the card as the last run left it and fall behind the card
  (2706591 Poole in works-absent though on the card; 2708977 after a decision for one record); where the work names
  someone absent and a top candidate is the same person in another source, offer both together (Visscher: ULAN
  500015243 and LoC n80024100); LoC duplicates to report (Bowett n95113506 / nb2003049513; Niven); IDEA, not a step:
  keep what "ask the web" turns up (his own caution: "we end up being wikidata").
- THE RESEARCHED READ (Fable, 2026-12-13; 81 strings, each researched; its verdicts, not the owner's;
  reports/fable-works-research-20261213.md): the work's heading RIGHT 68, wrong 7, catch-all 4, cannot tell 2. A RULE
  THAT HELD IN THE SAMPLE: accept when the heading's own sources cite a title of the string (no bracketed lines): 14
  of 14; or the heading is DATED, the work is the record's own book, and the person is not born too late: 41 of 42
  (the failure 2776115 Kemp). Either: 47 of 48 of the 81. A BARE heading that cites nothing: 18 of 29, leave to a
  person. "First alone" is no safeguard; do not require "alive at the record's date" (5 right ones were dead); apply
  PER RECORD (2711862, 2761018, 2708977 hold two people). COUNT FIRST over the store before proposing it to him.
  FAULTS IT FOUND IN MATCHING (the right heading in the index, not offered): middle-initial headings (2745240 Beck,
  James H.; 2777509; 2749273; 2720484); day-dated headings (2708977 White, Peter, 1949 August 12-); 2733561 Saunders,
  Ann (all candidates surname-only); a parenthetical qualifier scored 0.85 under wrong 1.00s (2756183, 2755162).
- THE TALLY BY LIST (built 2026-12-12): each desk decision keeps the list it was made from and whether it went to
  someone a work's record names (`extra.fromList`, `extra.onNamed`); the notice over a list shows the count. Use it
  to judge a rule for `works-first` / `works-level` and one press for the "name the project has" lists. His 47
  decisions of that afternoon, before it was kept, all went to an entity the project already had.
- WHERE A CARD'S TIME GOES (timed 2026-12-12; the stages show at the foot of each card). The 0.66 s every page paid
  was the project's figures, asked for by every workbench page and shown by one: mended (`?figures=false`). STILL
  OPEN: reading a waiting string again under today's rules is 0.05 s on most cards and 5.0 s on "Nelson" (many
  namesakes): find what in it grows with the candidates. Some 0.2 s a page is still outside the back end's work.
- PERSON DECISIONS THAT LOST IDENTIFIERS (from "Peterborough", 2026-12-12; the replay guard and the desk warning are
  built): of the 12 standing in pmc-2026 that moved a string from an entity with identifiers to one with none, four
  have the same label on both sides and want the owner's eye: "Mr Colchester" 2713252, "Mr Richards" 2716962,
  "Mr Shuttleworth" 2714239, "Mr Smallbone" 2725609 (claude, 11-30); "Brockley" (place, carried) likewise.
- FROM THE OPUS RUN OF 2026-12-12 (reports/opus-desk-run-20261212.md; 223 cards, nothing decided), still open
  (its decided-card and "why it waits" findings were mended the same day): (1) first candidate doubtful on 8 of 20
  place cards: the county before the town (Lincoln, Northampton, Stafford), a place abroad before the UK one
  (Bangor, Woburn, Nelson), a minor place first (München, Sherborne). COUNT before changing the order. (2) The
  project's own entities often have no letter or map marker; some cards list one project entity twice; a candidate
  of the same name and dates at 0.00 (2772560). (3) A one-source candidate whose dates agree still waits and the
  kept reasons do not say why (2753975 "Isabey"): find the rule that holds it.
- The helper: measured against cards a person decided (before anyone relies on it); a spend ceiling; "do this for
  me"; a follow-up exchange; the teaching manner; speaking unasked before a merge; what the works say put in its
  question; read-only lookups as its tools (A 3815, A 7776 the design).
- Lists not built: entities no record names; a name in the other order ("Brian Sewell" for "Sewell, Brian", by the
  name parser's reading); the 246 minted strings a work names; "two sources, the same years" (66) and "one candidate
  with the name exact" (426) as filters.
- The `/help` guide says nothing of step 6; doc 16's pictures are stale (the table at its end says which).
- Decisions for a group of a string's records pressed on the group ("decide for these records"; doc 12 section 14
  step 3): the next large thing at the desk by the old reckoning; "Athens", "Viking", "St. Ives", "San Marino",
  "Kingston" wait on it (A 8460, A 7761 the design).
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
- The Checks page: a third answer "this string is someone else"; the lists made behind it as the card's are; the
  first asking of the counts takes 24 seconds and a cancelled asking starts again (A 3960, A 6609).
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
