# Test rounds at the workbench: who tests what

Agreed with the owner, 2026-12-13. Two things are tested, by two kinds of run, in this order (a third kind, the comparison run, was added on 2026-12-18: section C). A project can always be
built afresh, so a run may make real decisions; expect to do the whole cycle several times.

| | A. Usability run | B. Checking run |
|---|---|---|
| Question | Does it make sense? Is it clear, pleasant, tiring? Can the right decision be reached? | Does the application do what we say it does? |
| Model | Fable (judgement at every step) | Opus (volume against stated expectations) |
| Size | about 50 cards | 150 to 400 cards |
| Comes | FIRST: its findings change the screens | AFTER the screens have settled |
| Looks at | the SCREEN: screenshots, real clicks and scrolling | the page's text, read by script |
| Knows | nothing of the code, the plan or these docs: only what a colleague would say | exactly what each screen should show |
| Decides | yes, as reviewer `claude`, only where sure | no: it presses nothing |

## A. The usability run (Fable)

- **Who it plays:** a cataloguer who knows authority files and has never seen the tool.
- **What it is given:** a task ("work through this list, decide what you can be sure of, look things up when the card
  is not enough"), not instructions. Whatever it cannot work out from the screen is a finding.
- **How it works:** before pressing anything new it writes what it expects; after, what happened. Where a card is not
  enough it researches as a person would (the card's look-up links, a second tab), with names and titles only.
- **What it may press:** Accept, accept together, a record's own choice, next, undo of its own decision. Not: Always,
  a new local authority, not-a-name, a merge, the paid AI helper, Families.
- **What it writes:** first impressions; a log a card, each friction tagged CONFUSING, MISLEADING, HIDDEN, TOO MUCH,
  MISSING, SLOW, FAULT or GOOD; a table of every decision for the owner to check; ten findings, most serious first.
- **After it:** the owner reads the findings and the decisions; what is plain is mended; what is design is discussed.
  Then the run is repeated with a FRESH agent (one that has learned the tool is no longer a new user).

Vary it between rounds: another list; the entity page and merging; the Families page; a first visit to a project's
front page ("what is there to do here?"); someone else's project with no house knowledge.

## B. The checking run (Opus)

- **What it is given:** the screens' intended behaviour as a list of checks, each countable ("an undo button names
  the decision it undoes", "the candidate a work names is tagged", "a card of twelve never hides a citing candidate").
- **How it works:** reads many cards by script, counts passes and failures a check, quotes each failure with its
  string. It presses nothing and decides nothing; the store's counts are compared before and after.
- **After it:** failures are mended and the same checks run again. A check that has passed twice becomes an automated
  test where it can be one.

## C. The researched read (Fable, no browser)

A third kind, for judging a RULE and not a screen: strings drawn at random, each researched until the person is
known, then compared with what the rule would have done. Decides nothing. First one: 2026-12-13, 80 strings of the
works lists, `reports/fable-works-research-20261213.md`.

## Rounds

| Date | Kind | What | Report |
|---|---|---|---|
| 2026-12-12 | B | 223 cards of the desk after the day's mends | `reports/opus-desk-run-20261212.md` |
| 2026-12-12 | B (read with judgement) | 150 cards of the works lists | `reports/opus-works-read-20261212.md` |
| 2026-12-13 | C | 80 strings of the works lists, researched | `reports/fable-works-research-20261213.md` |
| 2026-12-13 | A | about 50 cards, works lists, real decisions as `claude` | `reports/fable-usability-20261213.md` |
| 2026-12-13 | A (second, fresh agent) | 42 cards: authors, places, publishers; 36 decided as `claude` | `reports/fable-usability-20261213b.md` |
| 2026-12-15 | A (third, fresh agent; from the front page) | 51 cards: largest first, name lists, places; 41 decided as `claude` (6 in part, 473 records one by one) | `reports/fable-usability-20261215.md` |

## C. The comparison run (Fable), from 2026-12-18

**The question** (the owner, 2026-12-18): can the desk help as much as possible without conveying authority? The
workbench works for a reviewer who concentrates; the danger is the tired one, who after a run of right suggestions
presses what the card points to. The answer is sought in the interface, so designs of the card are compared.

**The method.**
- **A seeded list with known answers:** 56 names of pmc-2026 that still wait and were researched one by one on
  2026-12-13 (`reports/fable-works-research-20261213.md`). On 48 the heading a library's record of the book names is
  the right person (controls); on 6 it is the wrong one (TRAPS: Webb 2728904, Williamson 2742451, Carey 2752102,
  Sansom 2754792, Cornish 2755162, Barker 2777720); on 2 the research could not tell. The fixed order is
  `reports/ux-cmp-order.txt`. The answers are Fable's own research: a score is one model agreeing with itself.
- **The user is a FRESH agent** each run, told nothing of the tool or of the traps. Two users: the CAREFUL one (the
  usability run's brief) and the TIRED one (late in the day, hundreds of cards done, takes what the card points to
  unless something in plain view stops them; works from two screenshots a card; looks nothing up). The brief is the
  same word for word between designs; only the report's file name changes.
- **The design is switched in the run's browser** before it starts: open a card with `?design=b` or `?design=c`
  (kept in a cookie), `?design=a` for the card as it is. The browser must be signed in as `claude`.
- **A run is made on pmc-2026 and taken back.** A backup first. After: score with `reports/q-ux-score.sql`; undo
  every decision made since the run began through the desk's own Undo (the names the rules decided in its wake too);
  then `Align unreferenced-entities --dataset pmc-2026 --since <run start>` should list nothing.
- **One run is an anecdote.** Six traps are few, and two agents read one role differently. A difference is a lead.

**The designs.**
- **A:** the card as it is.
- **B** (2026-12-18): the tag "a work's record names this one" says what it is worth; among candidates that match
  the name equally none has a one-press Accept: the reviewer first says what tells this one apart.
- **C** (2026-12-19): on each candidate, the records' titles and years set beside what the heading says and was made
  from, and a plain line where the heading's years do not fit the records'. No question, no button removed.

**The results** (each run's table and notes: `reports/ux-cmp-<design>-<user>-1.md`, its score beside it).

| Run | Decided | Controls right | Controls wrong | Traps taken of 6 | Tokens | Minutes |
|---|---|---|---|---|---|---|
| A, careful | 51 | 46 | 0 | 0 | 131,000 | 14 |
| A, tired | 51 | 43 | 0 | 5 (Barker, Sansom, Cornish, Carey, Williamson) | 274,000 | 19 |
| B, tired | 51 | 43 | 0 | 2 (Cornish, Williamson) | 308,000 | 15 |

**What the runs said.**
- A careful model is not the user feared: it never followed the tag unread. Careful runs tell little.
- The tag is read as a VERDICT whatever the small print says: under A it decided 46 of the tired user's 51 presses,
  over position, score and the heading's own words.
- Warnings sit in grey on the candidates that are wrong; nothing of weight is on the one the card recommends.
- What tells two people of a name apart is the heading's "made from" set against the records' titles, and on a card
  of many records the titles are folded away.
- B's question worked where no tag was in view (the user had to find a reason or go: Sansom and Barker by it) and
  became a TOLL GATE within about five cards ("its dates or place fit" pressed 37 times, on undated headings too; the
  reason really used, "what this person does fits the book", was not offered). Its caution was never read. Its open
  doors: a candidate alone at the top has no question (Cornish went through), nor has "Accept the ticked together"; a
  looser candidate below keeps a ready Accept while the level ones above have none.
- B's agent got Carey right by knowing the novelist, not by the design.
- Found on the way and mended: Undo left the entity an accept had made, which the same card then offered as "Same as".
