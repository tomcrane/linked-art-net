# Using the alignment workbench

Written for the people who use the workbench rather than for developers.
The design behind it is [12-workbench.md](12-workbench.md); the machinery is [11-alignment-store.md](11-alignment-store.md).

## 1. What the workbench is for

A collection's records name people, organisations, places and subjects as strings of text: "Thos. Agnew & Sons
Ltd", "Dürer, Albrecht, 1471-1528", "Scottish Gallery". Publishing the collection as Linked Art means saying, for
each of those strings, which thing it names, giving that thing one identifier of our own, and recording which
entries in the big authority files (ULAN, the Library of Congress names, VIAF, Wikidata) are the same thing.

Software does most of this. It reads each string, looks it up in the authority files, and decides when the evidence
is strong enough. The workbench is where a person does the rest: judges the cases the software could not settle,
tells it things only a specialist knows (that twenty-four spellings in the sale catalogues are one firm; that a
dealer who appears in no authority file is real), and sees what the software did and why. Every decision a person
makes is kept, with their name on it, and the software never overrides it.

## 2. The words

**Project.** One collection being transformed: the Paul Mellon Centre's library is one project, Wellcome would be
another. A project has a short *dataset key* that never changes (`pmc`), an *identifier base* (the hostname and
path under which its identifiers are published, so that identifiers already in LUX stay the same), a *manifest*
(the rules below), and its own *members*. Everything a project holds is kept under its key; one project cannot see
or touch another's strings or entities.

**Members and roles.** A *reviewer* decides items and clusters variants. An *operator* can also run the software,
load indexes and change the manifest. An *owner* can also add and remove members. Some people own every project.

**Indexes.** The authority files loaded onto the machine: ULAN (artists and institutions), AAT (concepts), TGN
(places), the Library of Congress name file. They are shared by every project. Loading one is an operator's job and
takes from minutes to a couple of hours depending on the file.

**Strings.** The text as it occurs in the records, with its *context*, the field it came from (`persauthorfull`,
`corpauthor`, `publisher`, `place`, `keywords` for the PMC library), and how many records it occurs in. The same
text in two fields is two strings, because a name in the publisher field and the same name as a subject may not be
the same thing.

**Entities.** The things the project has given identifiers to. An entity has a label, other labels, dates where
known, and its *identifiers* in the authority files. It is in one of four states:

- *provisional*: minted by the software because a string needed something to point at and nothing better was found;
- *aligned*: the software matched it to one or more authority records;
- *confirmed*: a person has vouched for it, with identifiers or as a *local authority* in no external file;
- *merged*: it turned out to be the same as another entity and now points to it; anything that referred to it still
  works.

**Decisions.** What a string refers to, how that was decided, and the evidence. A string has one valid decision at
a time; a new decision replaces the old one, and *undo* brings the old one back. The *method* says how:

| method | meaning |
|---|---|
| override | a curated rule said this spelling always means this |
| vote | authority records of two or more sources agreed, or an entity already in the project with authority behind it did |
| single | one source's exact match, carried by the string itself: its dates agreed with the record's, or its qualifier ("Hammersmith, London") was borne out by the record's placement; reviewable as a set |
| exact-single | one source's exact match was the only candidate and the string had no dates to check: accepted by project policy, reviewable as a set |
| exact-name | an entity already in the project matched |
| cited | the one candidate whose own source cites a record the string stands in ("found in" that very book) |
| asserted | an identifier the source's own cataloguers wrote on the record |
| work | the one a library's record of the same book names |
| publisher-place | in a publisher's field, the only body among the candidates, whose heading names the place the records were published at; reviewable and taken back as a set |
| publisher-body | in a publisher's field, the only body among the candidates, written as a firm, ahead of people of the name (names of two words or more); reviewable and taken back as a set |
| human | a person decided it on the desk or in the variants view |
| queued | candidates exist but none was good enough: waiting for a person |
| minted | nothing was found; a provisional entity was created, kept as the project's own until someone looks |
| not-a-name | not a name at all ("s.n.", "printed for the author", a stray letter); no entity stands for it |
| by-record | the string means different things in different records, and each record has a decision of its own |
| list | the string names several things ("Dublin; New York"); each is a string of its own with its own decision, and the list has no entity |
| composite | a compound heading ("Painting--Canada") nothing holds whole; its head and subdivisions are strings of their own, and the heading is a concept entity of the project coordinated from them |
| imported | carried over from the earlier system |

The pages show these short names beside plain words ("vote: two or more sources agreed"), or with the words when
the pointer rests on the name. A build names its steps the same way: "matching the names against the authority
files (step 4 of 13, "reconcile")".

**The queue.** The queued strings. Each already points at a provisional entity so that publishing is never blocked;
a person's decision on the desk replaces it.

**Overrides.** "This exact spelling always means this entity, in any field." They win over everything else. The
desk's *Always* button and the variants view write them. They can be exported as a file, which is how the curated
knowledge leaves the workbench and comes back.

**Runs.** Each time the software works through strings, loads an index or checks the data, that is a run, with a
report and the option to undo it.

## 3. The desk

Review in the menu, or Start on the project page. The desk shows one string at a time and moves to the next after
each action. The fold at the top, "What am I supposed to do here?", says the same as this section in a breath; Help in
the bar opens this guide.

At the top: the string as written, how often it occurs and in which field, and how the software read it: the name
part, the dates, roles and nationality it recognised; and "Currently", the entity the string points at today, which
for a queued string is a provisional placeholder minted from the string itself, waiting for your decision. Under
"In the records": up to three catalogue records the string was seen in, each with its title, date and record id, the
field the string came from, and the record's other naming fields, so that a corporate author can be told from the
sale catalogue it heads and a keyword from the books it describes. Below: the candidates, best first. Each card is
one authority record, or a group of records from different files that say they are the same thing, with its score,
the files that agree, the record's own label, dates and description, a link to the record, and the reasons the
software gave, such as "dates agree" or "a placeholder awaiting review: carries nothing". Greyed cards were ruled
out, and the reason says why; a greyed row keeps a quiet **accept anyway** for when you know better (a catalogue's
birth year two out from the authorities'), recorded as yours. A project entity on a card is named with where it is
when that is known ("Birmingham (Ala.)"), so two of one name can be told apart. When a record on a card has since
been given to one of the project's entities (an identifier added by hand, say), the row says "now held by" with a
Same as, without "Look again". On a card that is one of the project's own entities, the name is the link to the
entity's page, opened in another tab so the desk stays where it is, and the URI beneath it opens the URI, as every
record's does. The entity under "Currently" and the project's entities among the search results link the same way.

Actions:

- Each box is a group: one authority record, or several records the software says are the same thing, with the
  project's own entities among them when they hold those records. The group's button is its action; a row of a group
  of several has only a quiet **just this one**, for the rare case where one record is the answer and the rest are
  not.
- **Accept**: the string is this record. An entity is created for it, or reused if one already has that identifier.
  **Accept these as one**: the string is this group, one entity with all its identifiers. **Same as X** on a group:
  the string is the project's entity that holds the group's records, which gets any it does not hold yet.
- **Always**: the same, and this exact spelling will mean this from now on in any field. Use it for a spelling that
  recurs.
- **Same as this**: the string is an entity the project already has.
- A card opened by its link after it has been decided says so in a green notice at its head: who or what decided
  it, when, and onto which entity, with a link on to the queue. It names the place or person in full and gives the reason. Below it the
  candidate that was chosen comes first, marked "decided as this", and the others are folded away; any action on the
  card decides it afresh.
- When the candidates are places, a map above them shows each one that has coordinates, lettered. The same letter is
  at the head of that candidate's card. Point at a card and its marker lights up and names itself; point at a marker
  and its card is outlined; press a marker to go to its card. Each place record also says where it is on its own
  row ("Telford and Wrekin, England, United Kingdom").
- When a card has no candidates at all, the desk runs the search for you under the string's name and shows the
  results under **Something else**. The rules look only among the kinds of thing the field allows (a person or a
  body for a publisher); the search looks at everything, so a house that published its own guidebook is found as the
  place the project already has.
- **Something else**: search the project's entities and the indexes for anything not among the candidates. The string's own provisional entity, the one under "Currently", is left out of the results: it is not something else.
  What the project already has comes first, under "In this project already" ("Same as" puts the string on it),
  then the indexes ("Accept"). A record of an index that one of the project's entities already holds says so, and
  that entity is in the first list: a society found by its initials, which only its authority record gives, is the
  project's own. A search that is a surname and initials ("Bryce, D.") also finds the people of that surname whose
  forenames begin so, and says it was read that way; an initial fits many people, and the records say which. In a
  field that names who made or issued the record, each person found says what their years make of the records'
  dates ("alive at the record of 1863, aged 43"; "born 1836: 16 at the record of 1852, 49 at that of 1885. Young for it", with the way to decide by record, where the person was under eighteen at a record, dead before one, or the records are thirty years apart; "died 1835, before the records of 1948 to 1950"), and those who
  could have made the records come first. That is an order and a sentence: nothing is chosen for you, and a later
  edition is by a dead author.
- **Keep as local authority**: none of the candidates is right and the thing is real. Give it the label it should be
  published under (the box begins with the name and the dates the heading gives), what kind of thing it is (the field's usual kinds first; a publisher may be a house), and, if
  useful, a note, and a URL it is known at (paste the address of the source's page as your browser shows it:
  Wikidata's "https://www.wikidata.org/wiki/Q2216536" is read as the identifier it stands for) (an archive's agent page, a VIAF cluster), which is
  kept as its identifier. The software stops asking about it.
- **Accept the ticked together**: when two or more groups are the same thing (an auction house in ULAN and the same
  house as a person in the Library of Congress), tick "together" on each and accept them as one. One entity is made
  with all their identifiers. When two or more of the project's own entities are among the ticked, the desk first
  shows what will happen (which survives, which merge into it with their strings and identifiers, which identifiers
  are added) and asks; a merge is permanent, and Undo takes back the string's decision only.
- When the store has changed since the evidence was written (an entity here has since merged into another), a line
  above the candidates says so, the merged entity's row says what it is now part of, and a row that stands for an
  entity a row above already stands for says so; **Look again** shows the string as today's rules see it.
- A row that is one of the project's own entities says what it is (person, group, place; placeholder, aligned,
  confirmed), what put it in its group ("holding ulan's 500301722"; "a placeholder for 'Chris Beetles' in
  persauthorfull"), how many strings it stands for and in which fields, and the records it was seen in, so it can be
  judged without opening its page. When two of the project's entities hold records of one group, the authorities say
  they are one thing and the store has two: the group says so and offers to merge them and accept the string onto
  the survivor, through the same confirm step. The entities it means are boxed together under the sentence, and the
  merge button is at the foot of the box. When the two hold different records of the same source (two Wikidata
  items, two Library of Congress headings), the box says "Look before merging" and names them: that source is
  saying they are two things.
- A placeholder's page says so first. A placeholder is an entity the software made to stand in for a string nobody
  has decided; it belongs to the run that made it, and a label, class or identifier changed on it by hand, or a
  merge, is lost when the rules are next run. Decide its string at the desk instead (the page links to it): "Same as"
  an entity the project has, a record accepted, or "Keep as local authority". Those decisions are kept.
- An entity's page begins with what the entity stands for: its strings, the field each is in and the records each
  was seen in. An entity is whatever its strings mean. The label and the identifiers are there to describe that; when
  an identifier describes something else (a parliamentary constituency, on an entity that stands for a place of
  publication), remove the identifier, and do not relabel the entity to match it.
- On an entity's page, identifiers that cite one another (a Wikidata item, the VIAF and Library of Congress numbers
  it gives, a LUX record that names them) are boxed together under what they are, and "Remove all" takes a whole set
  off the entity. Two boxes that describe different things mean the entity is aligned to two things: remove the
  set that is not what the entity's strings mean. A VIAF number says which record gives it, since VIAF's own page
  rarely says what it is.
- Wherever the desk names an identifier an entity holds ("wikidata's Q3403624"), it is a link to the record, followed
  in brackets by what the record is when the store knows: its label and description. Two entities of one name whose
  identifiers describe different things (a town and a parliamentary constituency of the same name) are not
  duplicates in the authorities' eyes, whatever the project meant by them; read the brackets before a merge.
- **Also waiting under this name**, above the records: the other queued strings of the same name, in any field, each
  a link. After an action the desk goes to those first, and says so in the message, before it moves on down the
  list, so a name is finished before the desk leaves it. The entity page lists the same under "Waiting at the desk
  under this name".
- **Skip for now** sends it to the back of the desk: it comes round again after everything else, in this session or
  the next; on a skipped string the button reads **Unskip**, which puts it back in its place. **Add note** leaves a message for another reviewer. **Undo last decision**
  puts the previous decision back.
- After an action, the message at the top of the next item names the entity it made or chose, with a link, so you
  can add an identifier or a note there before going on. The entity page takes an identifier as a URI, or searches
  the local indexes for it, each result with "Add as identifier" (a Wikidata record the desk's search turned up,
  say).
- **Look again** (beside the decision date) shows what today's rules would offer for the string, without deciding
  anything. A decision shows the evidence stored with it, so a string decided before the rules changed, or by hand,
  may show more now. The actions act on what you see.

The dropdown at the top switches from the strings waiting for a person (the queue) to those nothing was found for
(minted, kept as the project's own), which can be reviewed the same way, and to those a person already decided.

**Not a name.** Under "None of these" a string can be said to be no name at all, with which of three it is: the
cataloguer's way of saying nothing is known ("s.n."), a cataloguer's convention that names nobody ("printed for the
author", "privately printed"), or a slip in the record ("S", "21"), which goes on the cataloguers' list. For the
first two a tick adds the form to the project's own list (`notNames` in its rules): from the next reconcile the
rules decide every string so written the same way. The form is taken off again in the project's settings.

**Set aside and skipped.** "Skip for now" sends a card to the back of the desk; it comes round again. A card set
aside with a question, or as different things in different records, waits for an answer and not for the next person
at the desk: it leaves the desk's lists and their counts, the front page counts it apart ("Set aside, until a
question is answered"), and the Set aside page is where it is found. Its card opens from there, to decide it or to
put it back in its place.

## 4. Entities and variants

**Entities** lists the project's entities with a search box and filters by state and class. An entity's page shows
its labels, dates, identifiers with the authority record behind each, the catalogue records its strings were seen
in ("In the records", as on the desk, the most frequent strings first, eight records at most), the strings that
resolve to it, and notes. A
reviewer can rename it, change its class (person, group, place, type, period, event: an identifier added by hand can
say what the field could not; the change is noted on the entity, and the identifier keeps its path), add an identifier
(a URI from ULAN, LoC, VIAF, Wikidata, AAT, TGN or LUX), remove one, confirm it, merge it into another entity found by
search, add a note, or *reopen* chosen strings, which takes them away from the entity so the software reconsiders them
next time. On a placeholder the class card says to prefer merging into the entity of the right class, or deciding its
waiting string there at the desk, over changing the class. When the two entities of a merge differ in class, the merge
row on the entity page and the confirm step on the desk offer the merged entity's class; the survivor's stands unless
chosen.

Every change made by hand is written as a note on the entity, with before and after: a label or class changed, an
identifier added or removed, a confirmation, a cluster, a merge (on both entities), strings reopened. The entity page's
"History and notes" shows them, newest first, with the decisions a person made on the entity's strings; the project
home's "Recent changes" shows the latest across the project, each with a link to the entity or the string.

An identifier another entity of the project already holds is refused, with the holder named, and the page lists that
entity under Merge so that, if they are one thing, this entity merges into it in one click rather than becoming its
twin; the same holds for a URL on "Keep as local authority" and for identifiers given with a cluster.

**From the sources.** Below the identifiers, the page can show what the aligned sources say about the entity: Wikidata's
description and aliases, the opening of its English Wikipedia article, its picture from Wikimedia Commons with the
author and licence Commons asks to be shown; ULAN's biography, dates and nationality; the Library of Congress's
variants and the sources its heading was "found in"; LUX's names, statements and what LUX holds it the same as.
Nothing is fetched to show the page: press "Pull in from the sources" (or "pull" on one card) and the answers are
kept on the records and shown from then on, dated, with "refresh" to ask again. Every fact is the source's own; a LUX
record that carries one of the project's own identifiers is marked as our earlier export reflected back, not a second
witness. On the desk, "show pictures" in the line above the string puts the pulled thumbnails and descriptions on the
cards whose records have them; it is off by default, since most cards have none.

A page opened before signing in bounces to the sign-in page and comes back to it after.

**The tray.** When the same thing turns out to be several entities found on several pages (the Ackermanns: a firm, a
placeholder, a misspelling), collect them: "Add to tray" at the top of an entity's page, at the end of a row in the
entities list or the search, or beside a project entity on a desk card. Collecting changes nothing. The tray is a bar at the foot of the window, kept in
your browser for this project; "Merge these" opens the merge page, which shows the collected entities side by side,
suggests the survivor (the one with most strings, then the firmer status, then more identifiers), lets you choose
another, the label after the merge and, when they differ, the class, and merges the rest into it with one button.
Every merge is written on both entities' histories, and the losers' ids keep resolving to the survivor.

**The map.** An entity any of whose records places it (TGN's coordinates, or Wikidata's or LUX's after a pull) shows
where it is on a small map at the top of its page. On the desk, when any candidate for a place name is placed, one
map above the cards shows them all, a marker each with its label and where TGN puts it, the best group's markers
larger: the St Iveses apart, so the right one can be picked. A record TGN gives no coordinates (castles and buildings,
about one record in 160) stands at its TGN parent as a hollow marker, "near Windsor"; a Library of Congress or project
candidate, which never carries coordinates, stands at TGN's record of the same name in the same state when there is
one, hollow and labelled so; and a place with none anywhere
is named under the map, so a missing marker is never read as a missing candidate. The tiles are OpenStreetMap's;
hover a marker for its label when there are too many to show at once.

An identifier added by hand is in force at once for the next reconcile, for "Look again" and for the searches, and a
queued string's card says "now held by" on the record's row. On an entity's page, a string still queued links to its
desk page from the decided column, and the title's count includes it.

Merging a placeholder into another entity settles its strings: each string that was queued or minted on the
placeholder is decided onto the survivor as your decision, with the merge as the reason, and leaves the queue; Undo on
such a string puts the earlier decision back. So going from an entity's page to search for its variants and merge
them in is as good as deciding each at the desk.

A compound subject heading ("Ackermann & Son, Arthur (London)--History") is a concept of the project coordinated from
its parts, each a string of its own with its own decision. The entities list tags such an entity *compound*, and its
page lists the parts with what each resolved to; the heading holds no identifier itself.

**Variants** is for the knowledge only a specialist has. Type a string or a word. The workbench picks its most
distinctive word ("agnew" from "Thos. Agnew & Sons Ltd") and lists every string containing it, grouped by what each
resolves to now. Tick the ones that are one thing, choose the entity they belong to or type a label for a new local
authority, tick any identifiers found by the inline index search or type one, and press Cluster. Each ticked
spelling gets an override, any provisional entities they pointed at fold into the chosen one, and the labels come
across. Clustering is how the pmc-lux file of 128 spellings and 32 firms gets its next hundred entries.

**Export overrides** on the project page writes the project's overrides in that file's shape: the spellings and
the identifiers they map to, and for each identifier the entity's label and its authority ids. The file imports
back into the store, so it can be edited outside, versioned, or handed to another system.

## 5. The manifest

The manifest is the project's reading rules, shown and edited on the project page as JSON. The parts that matter:

- `contexts`: for each field a string can come from, the kinds of thing it may name (person, group, place, type,
  material, language, period, event) in order of preference, and the agent-string *profile* that reads it. The
  profile knows the field's conventions: how dates, roles and honorifics are written. A field not listed may name
  anything and is read as a whole. The PMC library's rules are one button away for a project that uses that catalogue.
- `acceptScore` and `reviewScore`: a candidate group at or above the first may be accepted outright; one between
  the two goes to the queue; below the second, nothing was found.
- `minIndependentSources`: how many authority files must agree for acceptance without a person (two).
- `byWorkRecord`: the fields (none unless named) in which a waiting name may be decided as the one a library's
  record of its own book names. The build then decides such names and lists them on the Checks page ("Names
  decided by a work's record"), where each can be taken back. It trusts another library's cataloguing: read the list.
- `acceptSingleSourceWithDates`: whether one file alone is enough when the name is exact and the dates agree on
  both sides. On by default; a cautious project turns it off.
- `acceptUniqueExactSingleSource`: whether an undated string's one exact match in one file is accepted when it is the
  only candidate there is. On by default, since the alternative is a queue too long to work; such decisions carry the
  method `exact-single` and the project page offers them for review as a set.
- `sources`: which indexes to consult, in order.
- `homePlace`: where the project's places mostly are ("United Kingdom"), so a county name several countries share
  resolves to the one here.
- `trades`: the trades of the catalogue as an authority record's biography names them ("auction", "dealer",
  "bookseller" for a sale-catalogue library). A name with an honorific, "Mr Farebrother", that one tied record bears
  whole as a name is accepted when the record is a body or a person of one of these trades; a person of no listed
  trade is shown on the desk and left to the reviewer. Empty, no person is accepted by it.

Above the editor, *In effect now* says what the project is being read with: no manifest (anything goes), the PMC
library rules as the toolkit currently defines them, or the project's own rules and how they differ from those. The
library rules are built into the toolkit and change as it grows; *Replace with the PMC library rules* copies the
current version over the saved manifest, and the command line does the same with `manifest --use-default`; a manifest
saved either way is in force at the workbench's next request, with no restart. A context
may also set `qualified` (place names with their container, "Hammersmith, London"), `parts` (a list or a compound
heading made of strings of their own), `home` (the vocabulary whose one exact term decides: another vocabulary's one
exact term of the same class becomes an equivalent, several are set aside), `parseDatedOnly` (the agent
profile only for strings carrying dates) and `collections` (the vocabulary's own collections the strings belong to, in
order of preference: LCSH's `Subdivisions` for a heading's subdivisions, `LCSHAuthorizedHeadings` for its heads).

An example for a project whose records come from a library catalogue:

```json
{
  "contexts": {
    "persauthorfull": { "classes": ["person"], "agentProfile": "default" },
    "corpauthor": { "classes": ["group", "person"], "agentProfile": "default" },
    "place": { "classes": ["place"] }
  },
  "acceptScore": 0.9,
  "reviewScore": 0.6,
  "minIndependentSources": 2,
  "acceptSingleSourceWithDates": true,
  "sources": ["ulan", "loc"]
}
```

## 6. For operators: running things

Until the jobs pages arrive, the runs are commands in a terminal on the machine that holds the store, with the
store's connection string in the `LINKEDART_PG` environment variable:

| command | what it does |
|---|---|
| `tools/Align load-getty <folder> --vocab ulan` | loads a Getty vocabulary from its downloaded files (also `aat`, `tgn`) |
| `tools/Align load-loc <file.nt.gz>` | loads the Library of Congress name file |
| `tools/Align load-loc <file.nt.gz> --vocab genreforms` | loads the Library of Congress Genre/Form Terms (what a thing is: "Exhibition catalogs"), from the MADS/RDF N-Triples file of [id.loc.gov's downloads](https://id.loc.gov/download/) (Library of Congress; `--vocab subjects` for the subject headings). Reached by a record's own identifier, not searched by name |
| `tools/Align build-project --dataset <key> --base <address> --marc <export.mrc> [--rules <rules.json>]` | builds a project from a MARC export by MARC's own rules; `--rules` adds what this project says of its own records: contexts of its own and the fields read into them, for instance `{"contexts": {"owner": {"classes": ["Person", "Group"], "agentProfile": "default", "label": "former owner"}}, "readings": [{"from": "653", "context": "owner", "subfields": "a", "each": true, "around": ["Estate of *", "* Collection"]}]}`: a phrase in `around` is kept as a role and the name at its star is what is matched |
| `tools/Align rules-from-advice --file <export.xml> --advice <advice.json> [--out <rules.json>]` | turns the AI helper's answer for an export (from `advise-export`) into a rules file for a person to read and mend; asks no one, builds nothing; prints what the answer said that the rules do not carry |
| `tools/Align build-project --dataset <key> --base <address> --export <export.xml> --rules <rules.json>` | builds a project from an XML export that is not MARC, by that rules file alone (`collect-export` is its gathering step) |
| `tools/Align collect-export --dataset <key> --file <descriptions.xml> --system archive --create` | reads an archive's descriptions as EAD (EAD 2002 or EAD3) into a project as a source of its own, by what is known of EAD and no rules file: every description a record, the names it tags its names. From the workbench the same file is taken on the New project page, or added in Settings under "The files the project is read from" |
| `tools/Align load-fast <folder>` | loads FAST from its MARCXML authority files (all the files of the folder in one run). This tool contains information from [FAST (Faceted Application of Subject Terminology) Data](https://www.oclc.org/research/areas/data-science/fast/download.html) which is made available by OCLC Online Computer Library Center, Inc. under the [ODC Attribution License](https://www.oclc.org/research/areas/data-science/fast/odcby.html). |
| `tools/Align reconcile --limit 500` | works through up to 500 undecided strings: override, store, indexes, then accept, queue or mint; `--verbose` shows each string as it is decided, `--candidates` the candidates too |
| `tools/Align decisions --run <id>` | shows what a run decided, by field and method, with samples and evidence |
| `tools/Align undo-run --run <id>` | takes a run back entirely |
| `tools/Align merge-duplicates [--class Place] [--apply]` | lists the project's entities that share a label and class and what would merge; `--apply` merges them |
| `tools/Align shadow --sample 2000` | re-judges earlier decisions from scratch and reports where the software now agrees or disagrees, without changing anything |
| `tools/Align audit` | checks every entity against ULAN: missing ids, label and date mismatches, conflicting links, and ULAN's own errors |
| `tools/Align export-overrides` | the project's overrides out, in the pmc-lux file's shape (there is no importing such a file: from 2026-12-02 a project learns what its recurring names are on the Families page, with the helper's aid, and `overrides-retire` drops the 2024 table's rows a kept family covers) |
| `tools/Align reindex-labels` | recomputes lookup keys after the matching rules change |

A reconcile report reads: *considered 500: overridden 7, matched in store 23, accepted 0, queued 88, minted 382*.
Overridden and matched were answered by the project's own knowledge; accepted by the authority files; queued is the
desk's work; minted is what no file knows.

For an operator, `settle-merged` on the command line lists the strings whose queued or minted decision points at an
entity that is no longer a placeholder (merged in before merges settled strings), and `--apply` decides them.

Worked examples of common situations at the desk, each with pictures and what to do, are in
[the worked scenarios](16-workbench-scenarios.md).

### The files a project is read from

A project is started on the "New project" page and given further files in its settings ("The files the project is
read from"). Three makes of file are taken:

- **MARC**, binary or MARCXML: read by MARC's own rules. Several files may be one source system, read together.
- **An archive's descriptions as EAD** (EAD 2002 or EAD3): read by what is known of EAD, as a source of its own.
- **A file that is neither**: delimited text with a first row that names its columns (a spreadsheet saved as CSV,
  or tab-separated), or XML of another make. Such a file says nothing of what its fields are, so it is taken alone,
  as a source of its own, and the page **"How is this file read?"** comes next. It shows each column with how many
  rows fill it, how many different values it has and a few of them, and asks what each is: not read, the record's
  number, its title, its date, a person, a body, a place, a subject, a kind of thing, a note, or the number of
  another record in this project. For people and bodies it asks whether names are written surname first, and for
  any names what divides several in one value. Above the table it asks **what a row is**: a text (a book, a
  document, a letter), an image (a photograph, a print, a drawing) or another object; and beside each column of
  people, bodies, places or subjects, **what they are to a row**: made it, shown in it, what it is about, or (a
  place) where it was made. What is offered depends on what a row is, and a choice is asked only where more than
  one thing may be said. For an image, shown and about are two things: a portrait shows its sitter, and a
  cartoon may be about someone it does not show. A building is given as a place. Neither question has an answer
  filled in: the page says what is missing until each is answered. A column of other records' numbers gathers no
  names: when the output is written, each number that is a record's (of the library, of the archive, of another
  file) becomes a link between the two records, and one that is no record's is kept as a note.
  The list of what a column can be has four headings. Under **The record itself**, beside the number, the title
  and the date: another number of the record (an accession number, an old number), written beside its own and
  called what the column is called; any number of columns may be one. Under **Names, gathered and matched**: what
  it is made of and how it was made, for an image or another object; "oil on canvas" is one material unless you
  say what divides several. Under **Kept as written**: where it is kept (a place, a room, a box), the collection
  or series it belongs to, and the language of a text. Under **On the web**: a web address of a IIIF manifest of
  it, of a IIIF image service of it, of an image file of it, or of a web page about it; any number of columns,
  and a value may hold several. What is said only of some rows (a language of a text; a material of a thing) is
  offered only for those.
  Where the columns are named as Dublin Core's elements are, the choices arrive filled in as a starting point;
  otherwise a title, a date and a number may be guessed from the columns' names, and the page says it is a guess.
  **"Show what this reading gives"** tries the choices and saves nothing: the rows that would be read, those with
  no number, the numbers that repeat (the first stands), the names of each kind under what they are to a row, the
  numbers of other records (with how many of them are a record of this project's other sources, and the first that
  are not), each column of web addresses (how many values it holds, and those that are not an address on the
  web; no address is asked for, and such a value is kept as a note), the first twenty records as read,
  and the ten longest values of each column of names (where several names were taken for one, it shows there).
  **"Read the file this way"** then saves the reading as the source's own rules and reads the file. The names are
  gathered undecided and matched as any others, and the source's records are written to the output from the
  reading, without the table of fields having to be opened: a text as a work with its copy; an image as one
  object, made when and by whom the row says, that shows what is in the picture and is about what it is about.
  The Output page says, before a writing, that such a source is written too and how many of its fields are
  undecided.

A source read this way has a link "how it is read" beside it in the settings: the same page, with the choices it
is read by. Changing them reads the source again. Decisions already made on names the new reading no longer
yields stay recorded, but those names are no longer in the source's records.

## 7. What is not there yet

Running the commands above from the workbench with progress and history; a project wizard that chooses the source
adapter and collects strings from a dump; reading the dates and agent strings of the examples site's trainer on the
same desk; reports of what the audit finds about the authority files themselves, for sending to Getty or the
Library of Congress; pictures of coverage over time.
