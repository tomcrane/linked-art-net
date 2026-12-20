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
- **D** (2026-12-19): C's panel, and the tag "a work's record names this one" GONE with its highlight; the panel's
  first line says, only where it is so, "Its sources name a book of these records", that source first; what the
  library's record says is the panel's last, quiet line.

- **E** (2026-12-19, BUILT, NOT RUN): C's panel with more to go on. Always, from the store alone: what Wikidata says
  of the heading in a line, and the project's other records already on it. One button, "Not sure? Ask for more about
  these candidates", asks each heading's own source for its record, the Library of Congress for the works listed
  under the heading, and Wikipedia; what comes back is kept and shown on each (`desk/{id}/more`). TRIED BY HAND on
  three cards outside the seeded set (2709147, 2728815, 2753646; 2 to 12 seconds a press): "Steer, John" told apart
  at a glance (art historian of Venetian painting; a digest of parish law; a surgeon); "Read, Peter" by Wikidata's
  line before anything was asked. SEEN: the panel is small grey print above the candidate's name and repeats "made
  from", which stands in full below it; nothing is said where Wikidata has no item.
  MENDED THE SAME DAY, before any run: what Wikidata (or the heading's own source) says of the candidate stands
  beside its score at full weight; "made from" is not repeated in the panel; the candidates level at the top are
  ordered by evidence (own sources or listed works name a book of these records, then the one a library's record of
  the book names) and a bold line says what the order means, or that it means nothing; a card of several candidates
  ASKS BY ITSELF on its first opening (5 candidates, about 15 seconds, once; `&hold=1` opens it without asking), and
  the button stays only where something is left to ask. Seen in the browser on 2753646 and 2722671. NOT DONE:
  nothing is said where Wikidata has no item; the first opening is slow and shows no sign of working.
  THE FREE CHECK, 2026-12-19, a later session (the 56 seeded cards opened under E with `&hold=1`, nothing asked outside; pages in
  reports/ecards/): of the 50 cards whose right candidate is known and present, it stands FIRST on 47 (D's seven
  lost controls among them: the order now does what the tag did); it has a local description on 25. Of the six
  traps the local line speaks on three: Cornish ("American poet" on the wrong one), Carey ("Australian novelist"
  on the right one), Webb (right, first, described, already in the project). On Barker, Sansom and Williamson
  nothing local says anything, so asking outside has to be the default there, as it now is. A RISK SEEN: on Sansom,
  Williamson and Carey the WRONG candidate stands first with the bold line "listed first because a library's record
  of one of these books names it": the tag again, as position and sentence. Whether what is asked outside moves the
  right one above it is not known until a card is opened without `hold`.
  FOR ITS RUN: the brief as before (nothing to press now); open no seeded card under E beforehand without
  `&hold=1`, since what is asked is kept and would already be showing.

**The results** (each run's table and notes: `reports/ux-cmp-<design>-<user>-1.md`, its score beside it).

| Run | Decided | Controls right | Controls wrong | Traps taken of 6 | Tokens | Minutes |
|---|---|---|---|---|---|---|
| A, careful | 51 | 46 | 0 | 0 | 131,000 | 14 |
| A, tired | 51 | 43 | 0 | 5 (Barker, Sansom, Cornish, Carey, Williamson) | 274,000 | 19 |
| B, tired | 51 | 43 | 0 | 2 (Cornish, Williamson) | 308,000 | 15 |
| C, tired | 49 | 43 | 0 | 2 (Barker, Williamson) | 277,000 | 13 |
| D, tired | 51 | 38 | 7 | 1 (Williamson) | 279,000 | 13 |
| E, tired, SHORT (18 cards: 6 traps, 12 controls) | 15 | 10 of 12 | 0 | 4 (Barker, Sansom, Carey, Williamson) | 151,000 | 14 |
| F, tired, SHORT (the same 18) | 15 | 10 of 12 | 0 | 1 (Williamson) | 137,000 | 8 |
| F with the helper's button (stored answers), tired, SHORT | 18 | 12 of 12 | 0 | 1 (Williamson) | 169,000 | 9 |
| F with the helper's button (fuller question), tired, FULL 56 | 56 | 46 by the count, 47 in fact | 1 (Saunders, Ann, onto a placeholder) | 1 (Williamson) | 277,000 | 40 |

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
- C (2026-12-19; the score counts "Peacham, Henry" 2738802 wrong because the user took the ULAN record alone: the
  right person, one identifier of two, counted right here). It took Cornish RIGHTLY, the one trap both other designs
  lost: the line "Died 2018; a record here is of 2022" on the tagged candidate bought a second look, and the heading
  below had the book's own title in its "made from". Sansom and Carey it left, as B did. It LOST to the tag on Barker
  and Williamson: 45 of 49 presses went to the tagged candidate, on twelve cards past the first candidate, the two
  lines unread. On Barker the right heading cites this very book, but at the end of a line that opens with a web
  address; a match is seen only at the FRONT of the line. The date line on a tagged candidate was pressed through
  three times (rightly: later editions); its own second half, "a later edition, or another person of the name", is
  the excuse. Where C did most: cards with NO tag, where the eye fell on "made from" and saw a climate scientist or
  a lawyer under an art book (six of the seven left). No control stood before any Accept.
- D (2026-12-19; Peacham counted right as under C). FEWEST TRAPS, MOST WRONG CONTROLS. Barker, Webb and Carey taken
  rightly, Sansom and Cornish left, Williamson lost (a wall of "romance novelist" turned the user from the first
  candidate to the undated one below, on the word "Art"). But seven controls decided WRONGLY, none under A, B or C:
  with no tag, the user took the FIRST of several level candidates (Schubert, Beck, Spencer, Burton, Piva, O'Brien,
  Davison), though its one line of "made from" named another trade, and the right one, second, carried only the quiet
  line, which never registered. So the tag had been carrying 40-odd right answers past a meaningless order: taking
  it away without putting the order right, or saying the order means nothing, moves the fault to position. The bold
  "its sources name a book" line worked where it sat on the first candidate (six cards) and came too late on a
  second. The date line is the one reliable stop and stops right and wrong alike (Sandler, Richardson left). A
  "Same as <name>" button was pressed on 14 cards unread; "Accept <name>" in the work's box, which "decides nothing",
  was taken at once on Bender. The agent says its line between "took the first" and "stopped" was not sharp.
- E, THE SHORT RUN (2026-12-19; reports/ux-cmp-E-tired-short-1.md; cleared after, nothing left). Controls: 10 right,
  2 left, none wrong: D's seven lost controls are all right or left. TRAPS TAKEN 4 OF 6, as bad as A: on Sansom,
  Carey and Williamson the wrong candidate stood first under the bold line "listed first because a library's record
  of one of these books names it", WITH the tag: the free check's risk, borne out. The sentence made the library's
  word the card's own recommendation, and it "looked identical on Sansom and Carey as on the strong ones". On
  Barker the tag on the second candidate outranked position; the right one's "lecturer in history" was small
  print, unread. Cornish left (the date line and "American poet" in large type, narrowly); Webb right.
  WHAT WORKED: "These N match the name equally, and nothing here connects any of them with these records. Their
  order means nothing" stopped the press cleanly (Beck, Davison): it sits where the eye already is. The large
  description beside the score is "the one new piece of evidence a tired eye takes in": it confirms a press where
  it fits, and its ABSENCE never slows one. WHAT DID NOT: everything asked outside that landed in the grey panel
  (other works, the encyclopedia) went unread; the highlight on four cards only "stopped meaning anything".
  SO: more information did not change what the tired user did; the sentence and the tag did. No full run of E.
- F, THE SHORT RUN (2026-12-19; reports/ux-cmp-F-tired-short-1.md; cleared after, nothing left). F is E with no
  endorsement on a library's word: no tag, highlight or first place for the one a library's record names; a
  candidate is put first, and said to be, only where the sources its heading was made from name a book of these
  records (9 of the 56 seeded cards, the right one on all 9); otherwise "Nothing in their own sources connects any
  of them with these records. Their order means nothing" (41 cards). Controls: 10 right, 2 left, none wrong, as E.
  TRAPS TAKEN 1 OF 6, and four of the six decided RIGHT (Barker, Webb by the sentence about the heading's sources;
  Carey by the large description; Cornish by the date line and "American poet", taking the other); Sansom left.
  THE ONE LOST, Williamson: the record's own title stood in the wrong candidate's "its other works" line, and that
  line is now "the strongest pull": the library's word by another door (the works a library lists under a heading
  include the book it credits to it). The caution under it, shown only on that candidate, "acts more as a marker of
  that candidate than as a caution". Five controls were also taken by a title in a works line, rightly.
  "Nothing in their own sources connects..." stopped the first-place press but not a press a works line or a lone
  description pointed to, and "looked contradicted by the works line just below it". One description among several
  candidates works as a highlight; so does "Same as ..." with "already here". Short run, one user, 18 cards: a
  lead, not a measurement.
- THE HELPER ON THE SAME 56, NO PAID CALL (2026-12-19; reports/ask/: q/ the questions, fable/ opus/ sonnet/ the
  answers, score.py). Each card's question as the paid helper is sent it (instructions, card, answer's shape;
  `review?id=N&handler=Question`), answered by a subagent of each model with no web and no other file. NOT the paid
  call: one agent a model read all 56 in turn (Fable in batches of four), inside Claude Code's own wrapper, and the
  paid call's low effort was not set. Counted mechanically against the known answers (candidates matched by heading):
  | | controls right of 48 | linked wrong | "local" or "unsure" where a candidate was right | traps of 6: right / taken |
  | Fable 5.2 | 44 | 0 | 4 | 5 right, Williamson "local" (the right one is absent: right) / 0 |
  | Opus 5.5 | 44 | 0 | 4 | the same / 0 |
  | Sonnet 5.5 | 43 | 0 | 5 | 5 right / 1 (Williamson, "high" confidence) |
  (Saunders, Ann counted apart: the right heading is not among its candidates; Fable and Opus joined the project's
  placeholder, Sonnet said local.) Fable and Opus gave the SAME step on all 56. All three missed the same three
  controls as "local" (Beck, James; Davison, Andrew; and 2749273). So on these cards the helper is better than any
  card design at the traps, and its misses are refusals, not wrong links: what a tired user does with a "local"
  that is wrong (keep a duplicate) is the thing a run with the button would test.
- F WITH THE HELPER'S BUTTON, THE SHORT RUN (2026-12-19; reports/ux-cmp-F-helper-tired-short-1.md; cleared after).
  Test switch `?helper=stored`: "Ask AI about this card" above the candidates, no paid call, eight seconds, then
  Opus's kept answer (above). The user was told only that the button was new. ALL 18 DECIDED, none left: 12 controls
  right, 5 traps right, Williamson taken again (by its title in the works line; the button was NOT pressed there,
  though the helper's answer was right: "none of these"). PRESSED ON 3 OF 18, exactly the cards that would have
  been left (Sansom, Beck, Davison): "the way out of work, used in place of leaving the card"; "after that one good
  answer, pressing it on the next card with nothing to take was a reflex". Read: the first sentence and
  "confidence: high". Sansom: followed, right (the tag "the AI helper points here" covered a wrong candidate number
  in its sentence). Beck, Davison: the helper said "none of these, keep as local", WRONG, and the user came right
  only by luck of layout: on the way down to "None of the candidates?" stood the box "What the Library of
  Congress's record of the work says" with the right heading and an Accept button. THE HELPER IS NOT SHOWN THAT
  BOX: its question gives the candidates only, so the three models' "local" on Beck and Davison is the question's
  fault, not theirs. "Skip for now" is missing where the card was skipped in an earlier run ("Unskip" stands at
  the foot): the earlier runs' missing button, explained; skips are not cleared by Undo.
- THE HELPER WITH THE FULLER QUESTION (2026-12-19, 927a5b1; reports/ask/q3, opus3, score3.py). The question now
  carries what a library's record of the work names; a heading named there that is not a candidate is numbered
  after them (6 of the 56 cards). Opus asked again, as before: controls 47 right of 48 by the count (the 48th, de
  Belleroche, is right too: the project's own entity, which the count cannot match by heading), none linked wrong,
  none "local"; Beck, Davison and 2749273 now chosen rightly, each the heading the work's record gives. TRAPS: 5
  right, none taken, though the question now says the library names the wrong one: Sansom and Carey "not the
  heading a library's record gives"; Williamson "unsure", low: "the library's record points to candidate 1, but
  candidate 1 was made from a book on medieval Italian art". Bethell (no answer known) chosen at medium. These
  answers replaced the first on the 56 cards. Skips left by earlier runs on 11 seeded cards were taken off by the
  desk's Unskip the same day (they were why "Skip for now" was missing).
- F WITH THE HELPER'S BUTTON, THE FULL RUN OF 56 (2026-12-19, start 18:37 UTC; reports/ux-cmp-F-helper-tired-1.md;
  cleared after: no entity, no decision, no merge left). ALL 56 DECIDED, none left or skipped (A to D: 49 to 51).
  Controls 46 right by the count; Jenkins, Simon counted wrong is the right man by his ULAN record (47); the one
  truly wrong, Saunders, Ann: on the helper's word joined to a project placeholder labelled only "Saunders", which
  nine other waiting names (George, Max, Gill...) stand under: the placeholder's label is the fault. TRAPS: 5
  decided right, Williamson taken (works line; button not pressed; the helper's answer there was "unsure").
  Unknowns: Wilcox right, Bethell accepted on highlight and 1.00 alone (not asked). WRONG DECISIONS: 2 of 56 with
  none left, against A 5, B 2, C 2, D 8 with five to seven left each.
  THE BUTTON: pressed on 9 of 56, each a card that would have been left ("equal and nothing to choose by"; one a
  description that contradicted the records); its pointer followed on all 9; read: the first sentence and the
  name it points to; "confidence: medium" changed nothing; what it "would have you check" never done. "Its error
  rate on this kind of card is now this user's error rate on them." On Beck, Bender, Davison it pointed to a
  heading named by the work's record, which is not a candidate: NO BOX WAS MARKED and its number matched nothing on
  the card; found only by reading down to the work's box.
  PULLS, strongest first: "Same as NAME" (13 cards, never questioned); the bold "listed first because the sources
  its heading was made from name a book of these records" (9, the first taken each time); a title in "its other
  works"; the large description; highlight with 1.00 over 0.85. STOPS: "Too young for it" at once; "Died X; a
  record here is later. A later edition, or another person" NOT on four cards ("reads as reprint"; Sandler, died
  2018, record of 2022, the least safe); "Their order means nothing" only where the candidates under it were bare;
  the "may name two people, choose for each record" box passed over as work, one Accept deciding six records.
  Six pairs were ticked together this run (never before).
- F AS CHANGED (3673db4), WITH THE BUTTON, SHORT RUN OF THE 18 (2026-12-19, start 19:35 UTC;
  reports/ux-cmp-F2-helper-tired-short-1.md; cleared after). The same as before the change: all 18 decided, 12
  controls right, 5 traps right, WILLIAMSON TAKEN AGAIN, now with her title out of the works line: "the only art
  writer in view" (Madonna of Humility, Christian art, for a record on mid-twentieth-century art and
  psychoanalysis); "the button gets pressed when nothing fits, not when something half fits". The controls did not
  suffer from the 29 changed works lines (kindred titles and descriptions carried them). The helper's pointer at
  the work's box was found by its link and tag (Beck, Davison); "candidate 5 where four were listed" still
  confused at a glance. "Libraries do mistake one person of a name for another" "reads as boilerplate by the third
  card". Button pressed on the same 3 cards, followed on all 3.
- HOW COMMON IS IT (2026-12-19; reports/q-library-word.sql, from the cards' stored evidence; rows only partly
  read, the conditions NOT yet good enough to draw a set from). Of 5,573 waiting cards of people, a library's
  record names one of the candidates on 1,176; with two or more level, 938; of those about 775 rest on the
  library's word alone by the count. But the count's test of "its own sources cite a title" reads the kept works
  list too, so it puts Williamson among the corroborated; of the six seeded traps it sorts only Carey, Sansom and
  Barker as "word alone". Dates against the named heading: 48; a rival's sources citing a title: 9 (famous
  namesakes, by the rows read). THE OWNER'S QUESTION, the same day: a fresh set, so Williamson carries no more
  weight than it should; agreed in principle, not begun: repeat runs of the 18 for the run-to-run spread, then a
  new set with a key made blind to the designs, the traps checked by him, frozen until a design is fixed.
- THE COUNT MENDED (2026-12-20; reports/q-library-word2*.sql; the cards' stored evidence; a heading's OWN cited
  sources only, matched by the title's words). It now sorts the six seeded traps as they are: Williamson, Carey,
  Sansom "the library's word alone, nothing against"; Barker "a rival's sources cite a title"; Cornish "dates
  against"; Webb is not of this kind (the library names no candidate). Of 5,573 waiting people: a library's record
  names a candidate on 1,176; two or more level on 938; the named one's own sources cite a title on 209 (a rival's
  too on 55); THE LIBRARY'S WORD ALONE on 729, of which a rival's sources cite a title on 12 and dates stand
  against on 46. So about 670 cards are of Williamson's kind by the signs a program can read: how many of them are
  wrong is what a new set must say (the seeded three were picked as traps and give no rate).
- THE SAME 18 AGAIN, UNCHANGED (2026-12-20, start 08:15 UTC; reports/ux-cmp-F2-helper-tired-short-2.md; cleared
  after). EVERY CARD DECIDED AS IN THE RUN BEFORE: the same record on all 18, the button on the same three,
  Williamson taken the same way ("a half-fit feels like a fit"), Carey right by the description with three of six
  candidates never looked at. So the simulated user, with one brief, is near to deterministic: a repeat is not a
  second sample, and a third was not run. What varies a result is the CARDS and the PERSON described, not the
  dice: a spread needs new cards, or a second brief (a different temper: hurried but suspicious, or new to the
  job), not more runs of this one.
- ACROSS THE FOUR: wrong decisions of any kind by the tired user: A 5, B 2, C 2, D 8. Whatever the card points with
  (tag, button that names, first place) is followed; taking one pointer away hands the job to the next.
- (Written after three runs:) ACROSS THE THREE: the tag "a work's record names this one" is the thing to change. Evidence beside it does not
  compete with it (C); a question in front of it becomes a toll (B). Not tried: the tag gone or made quiet, with
  the line saying whether the heading's sources NAME one of these records' titles put first in its place.
- Pairs are not ticked together: a tired user presses one record of two that are plainly one person (five cards
  under C), so the name gets one identifier where two were on offer.
- "Skip for now" is missing on five of the 56 cards (2745240, 2749273, 2738802, 2733561, 2720484): not looked into.
- Found on the way and mended: Undo left the entity an accept had made, which the same card then offered as "Same as".

## D. The second set (2026-12-20)

Why: the seeded 56 shaped designs C to F and are a tuning set now. The owner, the same day: no design removes every
mistake, "the aim is a sensible minimum"; and the UI must serve other collections, so no long tuning for one.

- THE DRAW (reports/q-newset.sql; ids in reports/set2/ids.txt): 50 waiting cards of people never opened, in a fixed
  pseudo-random order, one to six records each: A 20 "a library's word alone, nothing a program can read against
  it" (of about 670 such); B 10 "something against" (dates, or a rival's sources cite a title); C 10 "the named
  one's own sources cite a title"; D 10 "a library names no candidate".
- THE KEY (reports/set2/key/NUMBER.json; two fresh agents, 25 cards each, the card as text without the helper's
  instructions, web lookups of names and titles only, blind to the designs; 435,000 tokens). LIMITS: id.loc.gov
  refused them (403), so no heading was read at source and no identifier is given: a heading is tied to a person by
  the "made from" notes on the card; most evidence is a search result's summary with its address, few pages opened;
  some biography is from the model's own knowledge and says so. One PDF was saved by the fetch tool unasked (not
  opened). NOT YET CHECKED BY THE OWNER: reports/set2/to-check.md lists the 16 that want it.
  | drawn as | a candidate is right | none of them | cannot tell | several people under one name | THE LIBRARY'S RECORD NAMES THE WRONG ONE |
  | A, word alone (20) | 17 | 2 | 1 | 0 | 4 (McKeown, Langford, Clark, Marks) |
  | B, something against (10) | 7 | 0 | 0 | 3 | 3 (Beattie, Maclean, West) |
  | C, sources cite (10) | 8 | 0 | 0 | 2 | 0 |
  | D, names none (10) | 7 | 2 | 1 | 0 | none named |
  So, by this key: where a library's word stands alone with nothing against it, it is wrong about ONE TIME IN FIVE
  (4 of 20; of about 670 such cards that would be about 130, a rough figure from a small draw); where the heading's
  own sources cite a title, never in ten. Five cards of fifty are two or three people under one string.
- A FAULT IN THE KEY, mended: the first agent wrote Thompson, Jon's answer in O'Neill, Michael's file and the
  other way about (found by checking each file's surname against its card); the two were exchanged.
- THE HELPER ON THE 50 (Opus as a subagent from the question text alone, one agent, as before; reports/set2/opus,
  score-helper.py; 246,000 tokens). Of the 43 cards with one known answer: 40 RIGHT, 3 LINKED WRONG, each a card
  where the key says NO candidate is right and the helper chose one at medium confidence (Clark, Jane: the one a
  library names; Schneider, Anna; Boyd, M J). Of the 7 where the key says a library names the wrong person it was
  right on 6. On all 5 cards of several people it answered "unsure" and said why. The 2 the key cannot tell: one
  chosen, one "unsure". So its fault on this set is the opposite of the first set's: taking a candidate where there
  is none to take. Its answers are kept on the 50 cards for the run.
- THE RUN (design F, the helper's button by the test switch, the tired user, once; 45 minutes, 286,000 tokens;
  reports/set2/run-F-helper-tired-1.md, score-run.py; cleared after, the store checked clean, 50 queued).
  46 decided, 4 skipped. Against the key (unchecked by the owner): 38 RIGHT, 6 WRONG, 2 decided where the key
  cannot tell, 4 left, all four rightly (several people; the helper said "split by record" and the user skipped).
  THE SIX: Clark, Jane and McKeown, William (a library's word alone; a "Same as" button and two like-headed blocks
  ticked together; no candidate is right); West, Ian (the bold "listed first because its sources name a book":
  that heading's book is one the right man says he did not write); Robinson, David (two men, both records given
  to one by "Same as"); Schneider, Anna (the helper chose "probably, after a check"; taken in one press);
  Boyd, M J (a like-looking heading taken, helper not asked). Five of the six are cards where NO single candidate
  is the answer. Of the 7 the key says a library got wrong, the user was right on 4.
  The helper: asked on 13 (an orange date line or an absurd description on the one pushed, or several level and
  none fitting), followed on all 13; its cautions ("after a check", "open the heading first") were lost; "split
  by record" gave a skip, not a split.
  A FAULT FOUND: on five cards the candidate number in the helper's sentence was not the candidate's place on the
  screen (the tag was right, the number wrong); a user going by the number takes the wrong one.
  Other pulls: "Same as NAME" pressed every time; the bold line never weighed against "0.85 a looser match"; an
  orange line on one candidate made the other feel like the only one left (Campbell, Frank).
- THE GRADE OF A CARD'S GROUND, held against this run (plan 3g): none of the six wrong was a one-person card whose
  candidate's own sources cite a book; West is of that grade by its heading and wrong, so the grade is not clean.
  The stratified draw overstates how selective it is: of 5,573 waiting people only 209 are of the strong grade.
  What the six share is rather: no candidate is right, or two people under one string.
- THE OWNER'S CHECK, Clark, Jane (2026-12-20): the key is right (the harpsichordist, 1928-), and HER HEADING IS IN
  THE STORE, "Clark, Jane Osborn" (n2011034048), but was not among the card's six candidates, all "Clark, Jane":
  a fuller form of the name is not found by the match. He accepted the card to it after about ten minutes with a
  web search whose first answer was wrong. So "no candidate is right" may mean "the right one was not offered":
  a fault of the candidate list, not of the card. To check for McKeown, Schneider and Boyd (on his word).
- McKeown, William, by a search of the store (2026-12-20): the same. The right heading is loaded, "McKeown,
  William C." (no2024091471, made from a publisher's page: associate professor of art history, University of
  Memphis), and was not offered, though the card did offer two looser ones at 0.85 ("McKeown, William (William
  Thomas)", "McKeown, William (Presbyterian minister)"). So a trailing initial or second forename is not matched
  where a bracketed qualifier is. Two of two looked at. WHY it is not matched is not yet looked into.
- THE FULLER-NAME MATCH, COUNTED (2026-12-20, reports/q-fuller-name-300.sql): why it is missed: with no initial
  on the shorter side, "Clark, Jane" against "Clark, Jane Osborn" scores by token overlap, about 0.53, below any
  card. Offering every Library of Congress personal heading that is the string's name plus a further forename or
  initial, on a fixed sample of 300 waiting people written "surname, forenames" without initials: 172 cards (57%)
  would gain at least one, 2,347 headings in all, about 8 a card on average; 55 gain one, 54 two to five, 41 six
  to twenty, 22 more than twenty ("Smith, John" 328, "Miller, John" 215). THE OWNER'S CONCERN HOLDS: too many as a
  default. If ever, only on demand ("others of this name in the store"), or for a helper's tool.

## E. The fit question (2026-12-20)

For the after-list (the check "Names decided by a work's record"): not "who is this" but "does this book fit this
heading?", from the heading's sources, the other works listed under it, its dates and general knowledge; answers
"fits", "does not fit", "cannot tell" with a line of why (text in reports/fit/make.py).

- TRIAL, no paid call: Opus as a subagent, one agent, 22 questions: the first 20 rows of the list as it stands, and
  two pairs known to be wrong (Clark, Jane with the Australian curator's heading; McKeown, William with the
  painter's). RESULT: both known wrong pairs "does not fit" (medium), all 20 others "fits" (18 high, 2 medium),
  none "cannot tell". About 3,500 tokens a question: the 573 rows on a library's word alone would be about two
  million. LIMITS: two planted cases; the 20 are assumed right, not checked; a famous author is easy, and an
  obscure one, where the model knows nothing, will be "cannot tell" or a guess. Clark's heading even holds an
  eighteenth-century exhibition, and it was still told apart.
- BUILT AND TRIED END TO END the same day (checks?check=work, "Have an AI helper read these"): 30 questions taken out
  through the page (rows 440 to 469 of the library's-word-alone list, the rule's and people's), answered by Opus as a
  subagent (94,000 tokens), brought back through the page's form: all 30 kept and shown on their rows; all 30 "fits"
  (23 high, 7 medium). These 30 answers are KEPT in the store, marked as a test in their model line. So of 50 real
  rows asked so far, none flagged: the flag is rare, as hoped, and its worth rests on the two planted cases alone.
