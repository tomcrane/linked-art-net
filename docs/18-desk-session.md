# A session at the desk: what to try

Written 2026-12-11 for the owner's session of 2026-12-12, after step 5 (the API split) and step 6 (the desk) were
built. Everything here was built since he last used the workbench and has been tried only by tests and by a look as
`claude` with nothing pressed, unless a line says otherwise. Each line says what to do, what should happen, and what
would be a fault. Tick or annotate as you go; faults go to section 3 of the plan
(or, from a session that is not Fable, to its "Held for Fable" block).

Addresses are for the project `pmc-2026` on this machine. Another project's are the same with its key.

## 0. Starting

- [ ] Run `start-all.bat` at the repository root. Three windows: the back end (port 5300), the workbench (5200), the
  API documentation (4321). The workbench is now only a front end: it has no database of its own and shows nothing
  until the back end is up.
- [ ] Open <http://localhost:5200/>. You should be asked to sign in, then see the projects.
- [ ] Stop the back end's window and reload a workbench page. FAULT if the page hangs or shows a stack trace: it
  should say plainly that the back end cannot be reached. Start it again.
- [ ] A card takes two to four seconds from the back end (measured 2026-12-11). Say if that is too slow to work with:
  it is the price of every waiting card being read under today's rules.

## 1. The desk as it was, after the move behind the API

The whole desk now goes through the back end. Nothing should have changed for a person. Decide a handful of real
strings, of different kinds, and watch for anything that differs from before.

- [ ] <http://localhost:5200/p/pmc-2026/review>: the queue. Accept a candidate; Accept these as one; Same as an
  entity; Keep as local authority; Not a name; Skip for now; a note. After each, the green notice, the link to the
  entity, and where the desk goes next.
- [ ] Undo last decision, on a card you have just decided: what stood before comes back.
- [ ] **Undo on a waiting card no one has decided** (mended 2026-12-11). It should say "Nothing to undo: no one has
  decided this string, and it is as the last run left it", and the card stays. FAULT if the string vanishes from the
  queue: before the mend one press took away its only decision.
- [ ] **"Why it waits for a person"** on waiting cards (restored 2026-12-11; it had gone unsaid since 2026-12-01).
  <http://localhost:5200/p/pmc-2026/review?context=place>: e.g. "12 candidates are level at 1.00". Is the sentence
  true of the card, and useful?
- [ ] A place card with a map, e.g. <http://localhost:5200/p/pmc-2026/review?id=2705246> ("Farnham"): 12 lettered
  cards, the Surrey one first, markers that light their card. The order and the map are now worked out by the back
  end: FAULT if the order of candidates looks different from what you remember on any card (home place first among
  level candidates; an auction house first on sale catalogues; a record a source cites for this string's own
  records first of all).
- [ ] **A card a person decided** (mended 2026-12-11): <http://localhost:5200/p/pmc-2026/review?method=human&context=place>
  ("Birmingham"). It should show the candidate it was decided as, marked "decided as this", "The 11 other candidates
  it was chosen from" folded away, and the map. Before the mend every such card showed no candidates. Look at a few
  more under "decided by a person": where the string had no candidates the page should say so.
- [ ] A card with ULAN candidates: the "made from" lines and the pull of a ULAN record. Getty remade its service on
  2026-12-07 and the pull was rewritten on 2026-12-11; **it has not been tried against Getty from the desk.** It
  should now show ULAN's other names, roles and sources. FAULT if ULAN cards say the record could not be fetched.
- [ ] Merge with a confirm step: tick "together" on two groups that are each one of the project's entities; the page
  shows what will happen before it is done.
- [ ] The other pages that moved behind the API, each opened once: project home, Members, Search, Entities, an
  Entity page, Merge, Families, Checks, Set aside, Variants, By hand, For cataloguers.

## 2. New: lists of names the project already has

In the "Kind" chooser on the desk, under the three old lists. Each is waiting strings whose name is also the name of
exactly ONE entity of the project that has an identifier. The cards are ordinary cards.

- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-dates>: the dates agree (8 strings). These should be the
  surest. Is "Same as" right for every one?
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-alone>: no other candidate (54). E.g. "Boundary Gallery".
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-few>: one or two others (275).
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-many>: several others (634). Common names: expect many to
  be someone else.
- [ ] The notice at the top of each says what the list is, and that 125 strings were left out because their dates
  disagree with the entity's. Is that wording clear?
- [ ] Decide a string in a list: it should leave the list at once, and "next" should stay within the list. The
  counts in the chooser lag by up to two minutes.
- [ ] TO JUDGE: how often is the one entity the right answer in each part? That decides whether any part could be
  offered as one press, or decided by a rule. Known gap: a name written in the other order ("Brian Sewell" for
  "Sewell, Brian") is not met.

## 3. New: lists for what a library's record of the work names

Also in the chooser. The lookup of 2026-12-01 to 03 asked the Library of Congress for the works of 8,000 author
strings' records; what it found sat unread on the cards. These lists bring it out.

- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-level>: **the one to spend time on** (1,184 strings). The
  card has several candidates level at the top, and the work's record names one of them. Look for the section "What
  the Library of Congress's record of the work says". Does the one it names turn out right?
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-first>: it names the first candidate, alone at the top
  (203). Expect these to be nearly always right.
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-below>: it names a lower candidate (89). Who is right,
  the score or the work?
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-absent>: it names someone not on the card (182). There
  should be an Accept beside the name in the works section.
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-several>: several may be the person (45).
- [ ] TO JUDGE, and the reason to keep a tally: **should a rule accept the candidate the work names?** So far a person
  chose the one the works named 9 times of 9, and 11 of 11 in the first trial: too few. A few hundred decided from
  `works-level` and `works-first` would settle it. Note each case where the work's record was WRONG, with the string.

## 4. New: help with a card from an AI helper

On every waiting card there is now a line near the top. The helper decides nothing: it says which candidate, or none,
with reasons, and its answer is shown on the card with the candidate marked "the AI helper points here".

- [ ] On any waiting card, "the question as text" (a link): this is exactly what the helper is sent. Read one or two.
  E.g. <http://localhost:5200/p/pmc-2026/review?id=2705196> ("Penguin"). Is anything missing that you would want it
  to know? (Known: what the works say is not yet in the question.)
- [ ] **"Ask AI about this card"** (a button; a paid call on the key in `deploy/api/.env`, Opus 5.5, a minute at
  most). **It has never been pressed.** Press it once on a card you know the answer to. You should come back to the
  card with the helper's recommendation, reasons, what it recalled "from its general knowledge, not checked",
  its confidence, and the tokens it took. FAULT if the page errors, or if nothing appears. Then try it on a hard
  card. Say what it cost and whether the answer was worth it.
- [ ] After an answer: is the marked candidate the one it named? Does the card still leave the decision to you
  clearly enough?
- [ ] The second route, without paying: <http://localhost:5200/p/pmc-2026/desk-help?method=works-level> (also
  reached by "questions for this whole list, as a file" on a card). Download 5 questions (about 15 seconds). The file
  says how it is to be answered. This is the route for the Opus runs: an agent answers the file, an operator brings
  the answers back on the same page, and each answer appears on its card.
- [ ] If you have an answers file: "Take in the answers". Answers to a card whose candidates have changed since are
  refused and listed with why.
- [ ] TO SAY: may a reviewer press the paid button, or only an operator (as now)? Should there be a monthly ceiling
  before anyone else uses it?
- [ ] The older helper, at the Families page (<http://localhost:5200/p/pmc-2026/families?seed=agnew>, "Ask AI about
  this family"), now also asks through the back end. It has not been pressed since the move. Paid: once, if you
  wish.

## 5. The back end (step 5)

- [ ] <http://localhost:4321/linked-art-net/>: the API documentation, built locally. Read "First call" and the
  reference page for the desk with fresh eyes: is it what another application's author would need? (Not published:
  no deploy until you say.)
- [ ] The workbench has NO page for the back end's jobs (write output, load an authority, reconcile, build a
  project): they are started through the API or `Align`. Say whether a jobs page is wanted before the Opus runs.
- [ ] A hand change during an authority load is refused with "down for maintenance" (only if you happen to run a
  load; do not start one for this).

## 6. Things I could not try, or am unsure of

- The paid helper's real answers (section 4), and its cost per card.
- The ULAN pull against Getty from a card (section 1).
- Two machines: the workbench on one, the back end on another over Tailscale. Not run; yours to call.
- The pictures in the worked scenarios (`/help/scenarios`) and the guide (`/help`) predate the help line, the lists
  and the mended decided card. They are stale, and the guide does not yet describe any of section 2 to 4.
- Whether the lists' wording in the chooser is clear to someone who has not read this page.

## 7. What I would most like to know afterwards

1. Of the works lists, how often the work's record was right (a tally by list).
2. Of the name lists, whether "dates agree" and "no other candidate" are safe enough for one press.
3. Whether the helper's answer is worth its wait and its cost, and what the question lacks.
4. Any card that reads differently from before the split.
5. Whether two to four seconds a card is workable.
