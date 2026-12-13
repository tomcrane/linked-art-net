# A session at the desk: what to try

Written 2026-12-11 for the owner's session of 2026-12-12, after step 5 (the API split) and step 6 (the desk) were
built. Everything here was built since he last used the workbench and has been tried only by tests and by a look as
`claude` with nothing pressed, unless a line says otherwise. Each line says what to do, what should happen, and what
would be a fault. Tick or annotate as you go; faults go to section 3 of the plan
(or, from a session that is not Fable, to its "Held for Fable" block).

Addresses are for the project `pmc-2026` on this machine. Another project's are the same with its key.

## 0. Starting

- [x] Run `start-all.bat` at the repository root. Three windows: the back end (port 5300), the workbench (5200), the
  API documentation (4321). The workbench is now only a front end: it has no database of its own and shows nothing
  until the back end is up.
- [x] Open <http://localhost:5200/>. You should be asked to sign in, then see the projects.
- [x] Stop the back end's window and reload a workbench page. FAULT if the page hangs or shows a stack trace: it
  should say plainly that the back end cannot be reached. Start it again.
- [x] A card takes two to four seconds from the back end (measured 2026-12-11). Say if that is too slow to work with:
  it is the price of every waiting card being read under today's rules. *COMMENT* - what takes the time on this load? 
REPLY (Claude, 2026-12-12) - Not measured by stage, so this is from the code, not a timing: a waiting card is not read from what the run stored, it is worked out again when asked (the string read under today's rules, its candidates looked up in the indexes of 19 million records and in the project's entities, scored and grouped), then its records and the hints (longer forms, fuller names, the works) are fetched. I can put a timing of each stage in the back end's log so we know which; say if you want it.

## 1. The desk as it was, after the move behind the API

The whole desk now goes through the back end. Nothing should have changed for a person. Decide a handful of real
strings, of different kinds, and watch for anything that differs from before.

- [ ] <http://localhost:5200/p/pmc-2026/review>: the queue. Accept a candidate; Accept these as one; Same as an
  entity; Keep as local authority; Not a name; Skip for now; a note. After each, the green notice, the link to the
  entity, and where the desk goes next.
- [ ] Undo last decision, on a card you have just decided: what stood before comes back.
COMMENT - In the scenario where you just realise you have made a mistake, there's no easy way back to the card you were just on. The confirmation message on the next card has no direct "undo", you'd have to find the card and undo it. The undo itself does appear to work though.
REPLY (Claude, 2026-12-12) - MENDED (not yet running: needs a restart). The notice on the next card now has "back to that card" and, where the act was a decision, an "Undo it" button that takes it back and opens its card again.
- [ ] **Undo on a waiting card no one has decided** (mended 2026-12-11). It should say "Nothing to undo: no one has
  decided this string, and it is as the last run left it", and the card stays. FAULT if the string vanishes from the
  queue: before the mend one press took away its only decision.
COMMENT - I don't think this works. "Undone; the earlier decision (queued) stands again." on a new card I haven't seen before that I immediately press undo-last-decision on.
  Unless I am misunderstanding and I really am undoing earlier human-or-machine decisions. But that makes it hard to find a genuinely undecided card.
  I also managed to end up with a querystring that duplicates a parameter: http://localhost:5200/p/pmc-2026/review?method=queued&context=place&method=queued
  (NB this seems wrong: http://localhost:5200/p/pmc-2026/review?method=queued&context=place&after=2705246)
  NEXT -> should go to the top of the next page rather than maintain scroll position
  I'll try "undo last decision on http://localhost:5200/p/pmc-2026/review?method=queued&context=place&after=2705556 ...
  This is the card with permalink http://localhost:5200/p/pmc-2026/review?id=2705778 - Verona
  Now says "Undone; the earlier decision (queued) stands again." - And then clicking undo again yields:
  "Nothing to undo: no one has decided this string, and it is as the last run left it." - but wouldn't every undo do that? It's confusing.
REPLY (Claude, 2026-12-12) - You were right and I was wrong: it did not work. MENDED (needs a restart). A run often decides a waiting string twice (its second look at the queue writes a second "queued" over the first); 8,165 of the 9,060 waiting strings are like that, and my mend of yesterday covered only the 895 that are not. On those 8,165, Undo took the run's later decision back and said "the earlier decision (queued) stands again"; the second press then found nothing behind and said "Nothing to undo". Now Undo does nothing on any card that waits as a run left it. Three strings lost a run's later decision this way today ("Verona", "King Penguin", "Palmer, Katrina"); they still wait and their cards read the same, since a waiting card is worked out afresh. The doubled `method=` in the address: the chooser sent the list twice (MENDED). "Next" opening part-way down: the page kept its place on every link by mistake (MENDED: it opens at the top). The address with `after=`: I do not know what looked wrong to you there; `after=N` means "the card that follows string N in this list", so it is not the card's own address (the card's own is `id=`, shown as "string N" under the chooser). Say if it was something else.
- [x] **"Why it waits for a person"** on waiting cards (restored 2026-12-11; it had gone unsaid since 2026-12-01).
  <http://localhost:5200/p/pmc-2026/review?context=place>: e.g. "12 candidates are level at 1.00". Is the sentence
  true of the card, and useful?
COMMENT - I think it is useful and seems to be correct.
- [x] A place card with a map, e.g. <http://localhost:5200/p/pmc-2026/review?id=2705246> ("Farnham"): 12 lettered
  cards, the Surrey one first, markers that light their card. The order and the map are now worked out by the back
  end: FAULT if the order of candidates looks different from what you remember on any card (home place first among
  level candidates; an auction house first on sale catalogues; a record a source cites for this string's own
  records first of all).
COMMENT - I think this looks OK but I need to see a lot more to be sure
- [ ] **A card a person decided** (mended 2026-12-11): <http://localhost:5200/p/pmc-2026/review?method=human&context=place>
  ("Birmingham"). It should show the candidate it was decided as, marked "decided as this", "The 11 other candidates
  it was chosen from" folded away, and the map. Before the mend every such card showed no candidates. Look at a few
  more under "decided by a person": where the string had no candidates the page should say so.
COMMENT - looks OK although I can't find one that no other candidates to check. 
REPLY (Claude, 2026-12-12) - The Christie's lines: you are right, they were decided together, by the house rule (each record by its place). The page said "alone by a reviewer" of any record with a decision of its own. MENDED (needs a restart): such a record now says "decided for this record by a rule of the project, from what the record says (a house rule)"; only a record a person decided says "alone by <who>".
"C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-12 124645.png" - all of these say "decided for this record _alone_ ..." which doesn't seem right? Weren't they decided en masse?
- [x] A card with ULAN candidates: the "made from" lines and the pull of a ULAN record. Getty remade its service on
  2026-12-07 and the pull was rewritten on 2026-12-11; **it has not been tried against Getty from the desk.** It
  should now show ULAN's other names, roles and sources. FAULT if ULAN cards say the record could not be fetched.
COMMENT - Seems OK  "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-12 125509.png"
- [x] Merge with a confirm step: tick "together" on two groups that are each one of the project's entities; the page
  shows what will happen before it is done.
- [ ] The other pages that moved behind the API, each opened once: project home, Members, Search, Entities, an
  Entity page, Merge, Families, Checks, Set aside, Variants, By hand, For cataloguers.
COMMENT - Invisible link "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-12 130053.png"
REPLY (Claude, 2026-12-12) - MENDED (needs a restart): the link in the dark "being asked" notice on Families took the page's dark link colour. (This means you pressed "Ask AI" on a family through the back end and it asked: good to know that route works.)

## 2. New: lists of names the project already has

In the "Kind" chooser on the desk, under the three old lists. Each is waiting strings whose name is also the name of
exactly ONE entity of the project that has an identifier. The cards are ordinary cards.

- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-dates>: the dates agree (8 strings). These should be the
  surest. Is "Same as" right for every one?
COMMENT - looks right but unsure about greyed out candiate - "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-12 154844.png"
REPLY (Claude, 2026-12-12) - A greyed candidate is one a rule has ruled out, here for "dates conflict": the string says 1810-1870 and ULAN and LoC say 1809-1873 (LoC's own "made from" shows the sources disagree about him: born 1810 died 1870 in one, died 1873 in another). It is the same man. Two faults this card shows, both open in the plan: the card is in the "dates agree" list because the project's entity took its dates from another string of the same wording, not from its ULAN record; and the group scores 0.00, and "why it waits" says "its best candidate scores 0.00", though the project's entity in it is live at 1.00.
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-alone>: no other candidate (54). E.g. "Boundary Gallery".
Merged Boundary Gallery. Not sure if I should have merged Hunterian Art Gallery with Museum, but the authorities suggested it
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-few>: one or two others (275).
Merged a few, left one for Keith Vaughan
- [ ] <http://localhost:5200/p/pmc-2026/review?method=known-many>: several others (634). Common names: expect many to
  be someone else.
http://localhost:5200/p/pmc-2026/review?id=2705246 - I think the "ask the web" text should include the puablisher field. I left Farnham alone (though it's fairly sure to be the Surrey one)
REPLY (Claude, 2026-12-12) - BUILT (needs a restart): the question adds ", published by X" where the record names a publisher and the string is not itself that.
- [ ] The notice at the top of each says what the list is, and that 125 strings were left out because their dates
  disagree with the entity's. Is that wording clear?
- [ ] Decide a string in a list: it should leave the list at once, and "next" should stay within the list. The
  counts in the chooser lag by up to two minutes.
- [ ] TO JUDGE: how often is the one entity the right answer in each part? That decides whether any part could be
  offered as one press, or decided by a rule. Known gap: a name written in the other order ("Brian Sewell" for
  "Sewell, Brian") is not met.
Fairly often judging by what I just did
REPLY (Claude, 2026-12-12) - COUNTED (reports/q-known2.sql), roughly: of your 47 decisions from 15:40 on, all 47 went to an entity the project already had: none made a new entity, a local authority or "not a name". For 34 that entity was among the candidates stored with the card; for the other 13 (Farnham, Tucker, Vaughan, Sontag...) I cannot tell from the store whether the card offered it, since a waiting card is worked out afresh. I cannot split the count by list: a decided string leaves its list and the store does not keep which list it was in.
http://localhost:5200/p/pmc-2026/review?id=2705486 - I think this is Richard Foster not Forster; but there are many Richard Fosters. I wonder if there's a reverse LoC work search that could reveal this.
REPLY (Claude, 2026-12-12) - There is one, and it was asked for this record on 12-01: "What the Library of Congress's record of the work says" on the card. It failed here for a mendable reason: it asked LoC for the title up to the colon only, "Views of nature", and got four unrelated works (Humboldt and others); the subtitle "four centuries of watercolours from Winchester College" is what would find it, if LoC has the 2022 catalogue at all. In the plan to mend. From my own knowledge, unchecked: Richard Foster is Keeper of Collections at Winchester College, which supports your reading.
`

## 3. New: lists for what a library's record of the work names

Also in the chooser. The lookup of 2026-12-01 to 03 asked the Library of Congress for the works of 8,000 author
strings' records; what it found sat unread on the cards. These lists bring it out.

- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-level>: **the one to spend time on** (1,184 strings). The
  card has several candidates level at the top, and the work's record names one of them. Look for the section "What
  the Library of Congress's record of the work says". Does the one it names turn out right?
COMMENT  - The "ask the web" feature is very useful. It also reveals lots of information about the looked-up authority that would be nice to harvest into our authority store. The problem with that is that we end up being wikidata.
REPLY (Claude, 2026-12-13) - Agreed on both halves. Not built: what an answer says is not a source we can cite, and keeping it would make us a second Wikidata. What it gives that we CAN keep is the heading, which leads to a record we already hold. In the plan as an idea, not a step.
An invalid URL pattern in "Known elsewhere (URL, optional)" loses what else you have done in that form and scrolls to the top - disorienting - led to http://localhost:5200/p/pmc-2026/entity?id=https%3A%2F%2Fdata.paul-mellon-centre.ac.uk%2Fpmc-2026%2Fgroup%2Frxr6c7t6
REPLY (Claude, 2026-12-13) - Mended: the browser now checks the address before the form goes, so nothing is lost and the page does not move.
It's not obvious that "Ask about 3 more of its records" does anything other than reload the page
REPLY (Claude, 2026-12-13) - Mended: the notice after it now says how many more records were asked, and that where nothing below has changed LoC has no work of those titles naming anyone new.
When there's a similar string to be done next, you don't realise that you have left the method=works-level list by viewing it. But then, we do want the user to consider the similar strings. Needs something to indicate that they have left the list.
REPLY (Claude, 2026-12-13) - Mended: such a card now says at its head that it may not be of the list, why the desk brought you to it, and gives a link back to the list.
After disambiguating the two Sarah Browns, their separate entity pages still list the same set of records.
REPLY (Claude, 2026-12-13) - Your decisions were stored rightly (three stained-glass records to "Brown, Sarah, 1958-", the string's remaining record to the curator); the entity page ignored them. Mended: a page leaves out records decided onto another entity and shows those decided onto its own, in the box at its head and under "In the records". Both screenshots are this one fault.
Also wrong - "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-13 133614.png"
"C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-13 133338.png"
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-first>: it names the first candidate, alone at the top
  (203). Expect these to be nearly always right.
COMMENT - All I tried looked right.
REPLY (Claude, 2026-12-13) - Counted: 12 decided from this list, 12 onto the one the work names.
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-below>: it names a lower candidate (89). Who is right,
  the score or the work?
The work. For "Port, M H" I merged all 6 together.
REPLY (Claude, 2026-12-13) - Counted: 11 decided, 10 onto the one the work names (the other, "Hartley, Christopher (compiler)", went to a qualified heading).
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-absent>: it names someone not on the card (182). There
  should be an Accept beside the name in the works section.
COMMENT - There is. But consider "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-13 140134.png" - here the top candidate is almost certainly correct, too.
REPLY (Claude, 2026-12-13) - Yes: ULAN's Visscher at the top and LoC's "Visscher, Claes Jansz., 1586 or 1587-1652" are one man, and the card does not say so; accepting either leaves the entity without the other's identifier. In the plan: where the work names someone absent and a candidate at the top has the same name and dates, offer both together.
This one was in the works-absent list but her name is on the card: "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-13 140433.png"
REPLY (Claude, 2026-12-13) - The lists are worked out from the card as the last run left it; the card itself is read again under today's rules, and since that run the rule that reads a heading's sources has put her on it. So the list is behind the card until the next reconcile. In the plan.
http://localhost:5200/p/pmc-2026/review?method=works-absent&id=2708977 seems (or seemed) out of date after accepting the string on only one work
REPLY (Claude, 2026-12-13) - Not yet looked at closely: in the plan with the two above (a string decided for one record only stays in a list worked out for the whole string).
- [ ] <http://localhost:5200/p/pmc-2026/review?method=works-several>: several may be the person (45).
This looks like a mistake at LoC - "C:\Users\TomCrane\Pictures\Screenshots\Screenshot 2026-12-13 141035.png"
REPLY (Claude, 2026-12-13) - It is: LoC has two records for Adam Bowett, n95113506 (bare) and nb2003049513 ("Furniture historian"). Ticking both "together" puts both identifiers on the one entity. Worth reporting to LoC; noted in the plan with the Opus read's other duplicate (Niven).
See also the "split" of Peter Smith
REPLY (Claude, 2026-12-13) - Seen: two records each given its own Peter Smith (1926-2013 for the Welsh houses, William Peter Jackson Smith for Mansart). With the entity page mend each page now shows only its own record.
- [ ] TO JUDGE, and the reason to keep a tally: **should a rule accept the candidate the work names?** So far a person
  chose the one the works named 9 times of 9, and 11 of 11 in the first trial: too few. A few hundred decided from
  `works-level` and `works-first` would settle it. Note each case where the work's record was WRONG, with the string.
COMMENT - I have done quite a few but it's fatiguing and I begin to miss things. You could do the same as Opus, with a keen tendency to research the answer (as mentioned the "ask the web" proved useful, but you can do similar things that the AI search does, simulating a human.)
REPLY (Claude, 2026-12-13) - Counted, from the list each was decided from: works-level 31 decided, 25 onto the one the work names; works-first 12 of 12; works-below 10 of 11; works-absent 4 of 4; works-several 1 of 4. So in works-level the work's heading was NOT what you chose 6 times in 31 (Daniels, Taylor, Jones, Harrison twice, Sarah Brown): too many for a plain rule. A researched read is running as you suggest (80 strings, web searches by name and title only, nothing decided): reports/fable-works-research-20261213.md.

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

## Asked in passing, 2026-12-12: "Penguin"

The first candidate on <http://localhost:5200/p/pmc-2026/review?id=2705196> is a PERSON, LoC's "Bingham, John, 1948-", a runner whose nickname "Penguin" LoC lists as another form of his name; that form matches the string exactly (1.00), where "Penguin (Firm)" scores 0.97 for its bracket. Yes, a category mistake for a publisher. COUNTED (reports/q-penguin.sql): of the waiting cards with more than one candidate, a person stands first with a body below on 137 publisher cards and 37 corporate-author cards. Of the first 30 read, the body is plainly right on about 22 (Penguin, Methuen, Cassell, Constable, Longman, Gallimard, Robert Hale, George Bell, Spink, Sabin, Tooth, Boydell, Richard Bentley, Olympia), the person on 3 ("Mr George Jones", "Mr Dowell": auctioneers), and neither on the rest ("Home", "Spring", "Macdonald"). PROPOSED, for your word: in a field that names bodies, a body among the candidates stands before a person on the card, unless the string begins "Mr" or the like. It changes the order only and decides nothing. BUILT the same day on your word ("yes to the bodies-first order"): a body scoring 0.90 or more comes before candidates that are persons alone, where the string is read as a body's first and does not begin Mr, Mrs, Miss, Messrs, Sir, Dr, Lord or Lady. "Penguin" now opens on Penguin (Firm). Known oddity: "why it waits" still counts the candidates level at the top score, so it can say "2 candidates are level at 1.00" above a first card at 0.97.
