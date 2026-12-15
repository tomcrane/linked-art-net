# Test rounds at the workbench: who tests what

Agreed with the owner, 2026-12-13. Two things are tested, by two kinds of run, in this order. A project can always be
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
