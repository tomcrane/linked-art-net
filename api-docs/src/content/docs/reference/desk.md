---
title: The review desk
description: One string as the desk shows it, what a person does with it, and what each act answers.
sidebar:
  order: 10
---

The review desk shows one string at a time, with what bears on deciding it, and a person says what it names. The
string as the desk shows it is a **card**; each thing a person can do with it is an **act**. Both need a `reviewer`.

## The card

### `GET /v1/projects/{project}/desk`

| Query | |
| --- | --- |
| `method` | the list: `queued` (unless said: waiting for a person), `minted` (nothing found), `human` (decided by a person), or one of the desk's other lists of waiting strings: [names the project already has](#names-the-project-already-has), or [what the work's record names](#what-the-works-record-names) |
| `context` | only strings of this field |
| `after` | the next string of the list after this one's id. Past the end the list begins again, and `said` says so |
| `id` | this string's card, wherever it stands |
| `q`, `kind` | search for something else: a name, a name and a word of where it is, or a record's address. `kind`: `Person`, `Group`, `Place` or `Type` |
| `just` | the id of an entity just decided, answered as `just` where the card may be offered it |
| `look` | `true`: as today's rules read the string, deciding nothing |
| `stored` | `true`: a waiting card as it was queued. Without it a waiting card is shown as the rules read it now |
| `targets`, `survivor` | repeat `targets` to ask what [accepting those together](#when-an-act-would-merge) would do: answered as `plan` |
| `by` | the field the string's records are grouped by |
| `allRecords` | `true`: every record of the string (five hundred a group at most), where a card gives the first three of each group |

On opening a waiting card with two or more live candidates the back end asks the Library of Congress or ULAN for
those of their records it has not yet fetched, when there are six or fewer (none when there are more), four seconds at
most, once: the store keeps them. What a heading was made from is what tells namesakes apart. The card is then read
again with what was fetched, as it was being shown (under today's rules, or as queued); `autoFetched` says how many
records were fetched. It does not fetch while [in maintenance](../state/#maintenance), nor for `look`.

The answer is large. `item` is null when nothing waits in the list asked for.

```json
{
  "method": "queued",
  "queue": [{ "context": "publisher", "count": 1362 }, { "context": "place", "count": 197 }],
  "said": null,
  "item": {
    "string": { "id": 2705246, "text": "Farnham", "context": "place", "field": "place of publication" },
    "decision": { "method": "queued", "reviewer": null, "decidedAt": "2026-11-30T10:00:00Z", "notANameReason": null },
    "evidence": {
      "reading": { "text": "Farnham", "classes": ["Place"], "lifespan": null, "nationalities": null, "roles": null, "qualifier": null },
      "groups": [
        { "score": 1.0, "sources": ["tgn"], "members": [
          { "uri": "http://vocab.getty.edu/tgn/7011351", "source": "tgn", "label": "Farnham", "score": 1.0, "veto": null, "reason": "name 1.00", "setAside": null, "isStore": false } ] }
      ],
      "hidden": 0
    },
    "entity": { "id": "https://data.example.org/p/place/t2ehvwty", "label": "Farnham", "class": "place", "status": "provisional", "equivalents": [] },
    "notes": [],
    "records": { "http://vocab.getty.edu/tgn/7011351": { "uri": "http://vocab.getty.edu/tgn/7011351", "source": "tgn", "label": "Farnham", "labels": ["Farnham"], "type": "Place", "dates": null, "says": "inhabited place", "parents": "Surrey, England, United Kingdom, Europe, World", "description": null, "parentString": "Surrey, England, United Kingdom, Europe, World", "auctionHouse": false, "pulled": null } },
    "entities": {},
    "siblings": [],
    "lookedAgain": "queued", "skippedAt": null,
    "placed": { "http://vocab.getty.edu/tgn/7011351": { "lat": 51.2, "long": -0.8, "near": null, "via": null, "approximate": false } }
  },
  "records": { "count": 179, "by": "publisher", "groupFields": ["place", "class"], "groups": [], "via": null }
}
```

### More about a card's candidates

`GET /v1/projects/{project}/desk/{id}/more?uris=...&uris=...` (a reviewer)

For a reviewer who is not sure: what the store already holds about each candidate named by `uris` (twelve at most) and
the card does not show. Nothing outside is asked.

| Field | |
| --- | --- |
| `candidates[].wikidata`, `wikidataSays` | the Wikidata item that gives the candidate's identifier, and what it says of it in a line ("English sculptor (1903-1975)") |
| `candidates[].extract`, `extractFrom`, `extractUrl` | the opening of an encyclopedia article, where one was asked for before and kept |
| `candidates[].otherRecords`, `titles` | the records of OTHER names of the project already decided onto this candidate, the string's own records left out, with up to three titles and their dates |
| `candidates[].facts` | what the candidate's own source says of it, once asked: occupation, place, a fuller name |
| `candidates[].works`, `worksAsked` | the works the Library of Congress lists under the heading, once asked (`worksAsked` with none: it lists none) |
| `couldAsk` | how many of the candidates have something outside not yet asked |

`POST /v1/projects/{project}/desk/{id}/more?uris=...` gives the same answer after asking about each candidate not yet
asked about: its own source for its record in full (the Library of Congress or the Getty), the Library of Congress for
the works it lists under the heading, and Wikidata and the English Wikipedia where a Wikidata item gives its
identifier. Six candidates a call at most and up to four requests each, with the pause the works service asks for; none
while an authority file loads. What comes back is kept, so no candidate is asked about twice. `asked` says how many
were asked and `said` puts it in a sentence.

Credits: the Wikidata descriptions are from the Wikidata dump loaded as an authority file (CC0); an article's opening
is from the English Wikipedia (CC BY-SA), linked by `extractUrl`; the record and the works are from id.loc.gov, the
Library of Congress Linked Data Service.

### Names the project already has

Some waiting strings stand on a placeholder whose name is also the name of exactly one entity of the project that
carries an identifier. Their cards already offer that entity; these lists bring them together, in parts by how sure
the name is. Each is a value for `method`, and is walked like any list (`context`, `after`):

| `method` | |
| --- | --- |
| `known-dates` | the string's own dates agree with the entity's |
| `known-alone` | no dates to compare, and the card as queued had no other live candidate |
| `known-few` | one or two other candidates |
| `known-many` | more: a common name, to be told apart by its records |

A string whose dates disagree with the entity's is someone else of the name and is in none of them. A name is any
of the ways the store writes an entity's labels, and "exactly one" is among entities of the placeholder's class.

### What the work's record names

Where the Library of Congress's works have been asked about a string's records (the `ask-works` act, or
`Align lookup-works` over a whole field), a work may name someone whose heading may be the string's person: the
surname, and the first forename or initial, agree. These lists bring those strings together, in parts by where that
one stands among the candidates of the card as the last run left it:

| `method` | |
| --- | --- |
| `works-first` | the one the work names is the card's first candidate, alone at the top |
| `works-level` | it is one of several candidates level at the top: the work's record tells them apart |
| `works-below` | it is a candidate, below the first |
| `works-absent` | it is not among the card's candidates |
| `works-several` | the works name several who may be the person |
| `works-catch-all` | the work names a heading that stands for several people of one name (a source line in square brackets, "[Author of ...]"): it says someone of the name made the work, not which. Such a string is in this list and none of the others; on its card the line of `worksSay` has `catchAll` |

Only a name written "surname, forename" is judged. Nothing is decided by a list: a work's record is evidence of who
wrote that work, and two people of a name may each have written a book of one title.

### The lists on every card

Every card carries `lists` (`method`, `title`, `count`, and `kind`: `name` or `works`) and `knownDiffer`, the number
left out of the name lists. Which strings are in a list takes seconds to work out, so it is kept (two minutes for
names, ten for works): `count` and `knownDiffer` are null until a list of the kind has been opened once, and are as
of the last working out. `queue` and the cards themselves are always of what still waits: a string decided leaves
its list at once.

### The string and its candidates: `item`

| Field | |
| --- | --- |
| `string`, `decision` | the string, and its decision as it stands (`queued` and `minted` are the rules' way of saying a person is wanted) |
| `evidence.reading` | how the string was read: the name, the kinds its field allows, dates and roles it carries |
| `evidence.groups` | the candidates, best first. A group is one record, or several that say they are one thing. A member is a record of an authority file or, with `isStore`, an entity of the project. `veto`: ruled out, for the `reason` given |
| `evidence.hidden` | candidates level with the first that the card does not carry (it keeps twelve) |
| `entity` | what the string stands on now: for a waiting string usually a placeholder (`provisional`, no identifier) |
| `records` | by address, each authority record on the card: what it `says` it is, where (`parents`), what kind of place the gazetteer calls it (`placeKind`: "inhabited place", "unitary authority"), what Wikidata states of it in a phrase (`told`: "painter, printmaker; born in Nuremberg; worked in Venice"; null for a record with no such statements), and what a pull from its source added (`pulled.madeFrom`: the works its heading was made from) |
An entity among the candidates (`entities`) carries `checks` where a check lists it: `check`, `title`, `says`. The page says so on its row and does not mark its group out.

`longDead` and `aliveAtRecords` list, in a field that names who made the record, the candidates whose life ended more than 25 years before the string's first record and those alive at its records' dates. Among level candidates, where one of the second is level, the layout puts it first and the first last.
| `entities` | by address, each entity of the project among the candidates: how many strings stand on it, the commonest, where it is, whether it is a placeholder. The entity under a key may have another id: it has merged since the evidence was written |
| `siblings` | the other waiting strings under this name; the desk goes to these next |
| `lookedAgain` | set when the evidence is today's reading and not the decision's own: what the string would be decided as now |
| `placed` | by address, where a candidate is on a map; `approximate` when the coordinates are a parent's or a namesake's |

### The source records: `records`

`count` records in all, grouped by what the field `by` says: the eight largest groups and the first three records of
each (forty groups and five hundred records a group with `allRecords`). Each record has `system`, `record`, `url` where
the project's rules give one, `title`, `date`, and `naming`, the record's other fields. `reprint` says why a record may
be a reprint or a later edition, whose author may be long dead. `hints` say where a group's publisher is. `via` is the
whole heading whose records these are, when the string is a part of one.

`profile` (four records or more) is all of them at once: `read` records over the years `from` to `to` (`dated` of them carry a date), and for each other field that two records or more agree in, its commonest values (`top`: `value`, `records`), how many values it has (`distinct`) and how many records lack it (`without`). `apart` names the records dated far from the rest (outside the middle half of the dates by three times its width, and by 25 years at least), with `why`; `apartInAll` counts them. Counts only: nothing is decided by it.

### What else the desk knows

Each is empty when it does not apply.

| Field | |
| --- | --- |
| `fields`, `homePlace`, `acceptScore`, `identifierBase`, `deskKinds` | the project's fields in plain words, its home place, the score at which a rule may accept, the address its own entities begin with, the kinds of fault a record may be logged for |
| `layout` | how the card is laid out: `order` (the candidates, as indexes into `item.evidence.groups`, in the order to show them: one a source cites for this string's own records first; then, where the string is read as a body's first (a publisher, a corporate author) and is not written with a person's title, a candidate that is a body and scores 0.90 or more before the candidates that are persons alone; then by score, an auction house first on sale catalogues, and among level candidates the one in the project's home place; among level places the one at home leads even over
the rules' order, unless the rules found one place the prominent one or the string itself says where it is), `chosen` (on a decided card, the candidate it was decided as, which leads), `pins` (by candidate, the letter of its markers), `points` (the map's markers: `lat`, `lng`, `label`, `pin`, `chosen`, `approximate` when the coordinates are borrowed, `focus` when the map should open there) and `unplaced` (places with no coordinates anywhere), `bodiesLead` (true when a body was put before persons for the field's sake, so the first shown may score under the top), `leads` (why the first is first, when it is more than its score: `rules` it is what today's rules would take (the item's `wouldTake` and `wouldBy`, set when `lookedAgain` says the rules would decide it), `cited` its own source cites a record of the string, `work` a library's record of the work names it and its heading is dated or qualified, `body`) and `highlight` (false when the first is only one of several level on the name: a client should not mark it out) |
| `help` | on a waiting card: [help with it](#help-with-a-card), and what a helper last said |
| `candidateEntity` | by a candidate's address, the entity of the project that candidate is, or that holds its record now: accepting the record is saying "the same as" that entity |
| `standingOn` | by a record's address, how much of the project already stands on it. Used, which is not to say rightly |
| `longerForms` | longer forms of the string, in its field, already decided: a hint, they may be another thing of the name |
| `fullerNames`, `auctionHouses`, `saleCatalogues` | bodies found by name alone, unscored: a publisher's fuller name; for a name on sale catalogues, ULAN's auction houses of the surname |
| `nearSpellings` | names the project uses one letter away: a misspelling, perhaps |
| `mates` | waiting strings that may be this one written another way, to send as `also` |
| `hyphenJoins` | for a part of a heading: the names it would make were the mark a hyphen |
| `namesRecord` | by a candidate's address, the title of a record of this string that the candidate's own source cites: the strongest thing a card can show for a namesake |
| `worksSay`, `worksAsked`, `worksRecords` | what a source's record of the work says of who made the string's records, and how many records have been asked about. Only works that are the record's own book are given: one whose line ends at the record's main title, or goes on with the record's own subtitle or with dates. A work that goes on with anything else is another book and is left out, here and in the lists |
| `shareChoices`, `shareRecords`, `twoPeople` | for [giving each record its own](#what-is-sent): what a record may be given to, the records with their years and who was of age then, and a sentence where the dates or the sources say the string names two people |
| `recordDecisions` | the decisions single records already have |
| `logged` | what has been logged for the cataloguers from this string |
| `helperSaid` | what an AI helper said of the name when its [family](../families/) was asked about: from general knowledge, not checked |
| `onChecks` | the [checks](../checks/) whose lists the string's entity is on |
| `q`, `searched`, `kind`, `entityMatches`, `indexMatches`, `nearName`, `byInitials`, `pastedUri`, `pastedKnown` | the search: as asked, or run unasked under the string's name when the card had no candidate (`searched`); `nearName` when nothing matched every word and the results are the name's alone. A search that is a surname and initials ("Bryce, D.") also finds the people of that surname whose forenames begin so, the project's own and the indexes'; `byInitials` then says how it was read. The project's entities (`entityMatches`) include any that already holds a record among `indexMatches`, which names it in `heldBy`. In a field that names who made or issued the record, each person found says in `atRecords` what the heading's years make of the string's dated records ("alive and of age at the record of 1863", "died 1835, before the records of 1948 to 1950"), and those who could have made them come first: an order and a sentence, nothing chosen |
| `fieldNamesMakers` | whether the string's field names who made or issued the record, by the project's rules: only there does a candidate's life against the records' dates say anything |
| `just` | the entity asked about with `just`, where the card may be offered it |
| `plan`, `planRefused` | what accepting the `targets` together would do |
| `held` | by an identifier's address, what its record says it is |
| `tally` | for an open list: `decided`, how many strings people have decided from it, and `onNamed`, for a list of what a work's record names, how many of those went to someone the record names. Counted from 2026-12-12 |
| `autoFetched` | how many candidate records were [fetched on opening the card](#get-v1projectsprojectdesk) |
| `timings` | how long each stage of building the card took in the back end, in order: `stage` and `ms`. A measure to read |
| `whyItWaits`, `saidOfAll` | for a waiting string, why the rules left it for a person: a sentence to follow "Why it waits for a person:"; and what the rules say of every live candidate alike, to say once and not on each. The sentence also says when a body is shown first under candidates that score higher, when the string says where it is and no level candidate is known to be there, and when today's rules would decide the string and it waits only for the next run |
| `localKinds`, `localIsNow`, `notANameLooksLike` | for keeping a local authority: the kinds, the field's usual ones first; and the reason the string itself suggests for not being a name |

## The acts

### `POST /v1/projects/{project}/desk/{id}/{act}`

`id` is the string's. All acts are refused with `503` while the back end is
[in maintenance](../state/#maintenance), and answer in one shape.


The list `most-records` (kind `size`) is the waiting names with two records or more still undecided (a record decided for itself is not counted), those of most first: it is walked in that order, not by the strings' numbers. `unfound-most-records` is the same of the names nothing was found for (`minted`): a list of its own, since what a person does there differs (search, or keep the name as the project's own). The helper's questions are not made for it.
## What is sent

One JSON object; each act reads the fields it needs and no others. An act that needs nothing takes no body.

Any act may also carry `list`: the list of the desk the card was open in (`queued`, `works-level`, ...). It is kept on the decision the act makes, so that what people decided from each list can be counted (the card's `tally`). It changes nothing that is done.

An act may carry `context` too: the field the desk was narrowed to. `skip` uses `list` and `context` to open the card after the skipped one, found before the string goes to the back.

| Act | Does | Reads |
| --- | --- | --- |
| `accept` | the string is this record | `target` (a record's address, or an entity's id), `note`, `records`, `also` |
| `same-as` | the string is this entity of the project | `entity`, `note`, `records`, `also` |
| `accept-together` | the string is these records together: one entity with all their identifiers | `targets`, `note`, `survivor`, `confirmed`, `always`, `class`, `records`, `also` |
| `local` | keep as a local authority: the thing is real and no record is it | `label`, `class`, `url`, `note`, `records`, `also` |
| `override` | decide it, and this spelling always means this | `target`, `note` |
| `share` | give each record its own | `picks`, `local`, `note` |
| `record-undo` | take back one record's own decision | `decision` |
| `not-a-name` | the string is not a name; no entity stands for it. `reason` is `nothing-known` (the cataloguer's way of saying nothing is known: "s.n."), `convention` (a cataloguer's convention that names nobody: "printed for the author") or `record-wants-fixing` (a slip, which goes on the cataloguers' list). `always`, with the first two: the form joins `notNames` in the project's rules, and from the next reconcile the rules decide every string so written the same way | `reason`, `note`, `always`, `also` |
| `members` | the string names several things: decided as the names given, each a string of the field with this value's records; kept in the project's rules as the value's stated parts. Only in a field the rules read as a list; the card's `members` proposes the names (null where the act does not apply), `membersNow` lists them once decided | `text` (one name to a line) |
| `record-wrong` | the record is wrong: a finding for [the cataloguers](../lists/#for-the-cataloguers) | `kind`, `shouldRead`, `note` |
| `join-hyphen` | the string is half of a hyphenated name | `name` |
| `set-aside` | [set aside](../lists/#set-aside), still undecided, and out of the desk's lists and their counts until it is decided or put back (`unskip`); its card still opens by its id | `mixed`, `text`, `also` |
| `report-entity` | an entity on the card is wrong | `entity`, `text` |
| `entity-identifier-off` | one identifier of an entity on the card is another thing's: taken off the entity, with a note | `entity`, `target` |
| `ask-works` | ask a source's records of works who made the string's records | |
| `fetch` | fetch what candidate headings were made from | `uris` |
| `note` | leave a note for whoever meets the card next | `text` |
| `skip` | to the back of the desk's order; the desk goes on to the card after it in the list it was open in (`list`, `context`) | |
| `unskip` | back in its place | |
| `undo` | the decision before the last stands again. Only what was done at the desk is taken back: where a run made the string's decision (`item.decision.byRun`) it is left as it is, and `said` says there was nothing to undo | An entity the decision made goes with it, when nothing else refers to it (no other name, record, merge, note or rule) |

| Field | |
| --- | --- |
| `records` | record selectors, `rec|system|record` for one record or `by|field|value` for those whose field says so. With them the act decides **only those records**, each for itself, and not the string |
| `also` | ids of other waiting strings that are the same thing written another way: decided with it, in the one act |
| `targets` | addresses of records and ids of entities that are one thing |
| `confirmed`, `survivor` | see [merging](#when-an-act-would-merge) |
| `always` | this exact spelling means it from now on, in this field |
| `class` | `person`, `group`, `place` or `type` |
| `url` | the thing's address, kept as the new authority's identifier |
| `picks` | `[{ "record": "rec|library|b1000001", "target": "…" }]`: what each record names: an entity's id, a record's address, or `@local` for none of these (kept together on a new local authority called `local`) |
| `mixed` | `true`: it means different things in different records. Otherwise `text` is the question that would settle it |
| `decision` | a record decision's id |

```json
{ "target": "http://vocab.getty.edu/ulan/500447230", "note": "the London dealers", "also": [9920] }
```

## What is answered

```json
{
  "said": "Accepted. 1 more string decided with it. Next: \"Agnew's (London)\" in keywords, also under this name.",
  "entity": { "id": "p7c2m1xa", "label": "Thomas Agnew & Sons", "class": "group", "status": "aligned" },
  "open": 10277, "after": null, "just": "p7c2m1xa", "near": false,
  "settled": [{ "id": 811, "text": "Agnew's", "context": "publisher", "field": "publisher" }],
  "ofTheName": { "name": "Agnew", "waiting": [{ "id": 10277, "text": "Agnew's (London)", "field": "keywords", "under": true }], "more": 0 },
  "toConfirm": null
}
```

| Field | |
| --- | --- |
| `said` | what was done, in words for the person |
| `entity` | the entity the act made or chose |
| `open`, `after` | where the desk goes next. `open`: a string's card, this one again or the next of its name. Otherwise `after`: on down the list after that string. Neither: the list from its front |
| `just`, `near` | with `open` on another string: the entity just decided, to offer as "the same"; `near` when that string was only a spelling among the candidates, and may well be another thing |
| `settled` | waiting strings of the name that the rules then decided onto the entity. Each can be opened and undone |
| `ofTheName` | what of the name still waits: under the name itself (`under`, where the desk goes next) or carrying it within; twelve at most, and how many `more` |

The desk finishes a name before it leaves it: after a decision the other waiting strings under the same name come
next, then the list goes on. A string that was not waiting (a decision being corrected) comes back as its own card.

## When an act would merge

`accept-together` with two or more of the project's own entities among its `targets` would merge them, and a merge
is not undone by `undo`. Unless `confirmed` is `true`, nothing is done and the answer is

```json
{ "said": "", "open": 4411, "toConfirm": ["p7c2m1xa", "q8d3n2yb", "http://vocab.getty.edu/ulan/500447230"] }
```

Ask for the card with those `targets` to show the person what will happen (`plan`: the entities that become one,
which survives unless they choose another, the identifiers added), then send the act again with `confirmed` and the
`survivor`.

## Help with a card

An AI helper can be shown a waiting card as text and say which candidate the string names, or that it is none of
them, with its reasons. **It decides nothing**: its answer is kept, comes back on the card as `help.said`, and a
person still sends the act. There are two routes to an answer.

| | |
| --- | --- |
| `POST …/desk/{id}/ask-helper` | **spends money** on the back end's own key: one call for one card, which waits for the answer (eighty seconds at most) and returns it. An operator's. `409` when the back end has no key or the string no longer waits |
| `GET …/desk/{id}/question` | the question as text, for one card. Reads only |
| `GET …/desk/questions` | the questions of a list: `method` (`queued`, or a list of names the project already has), `context`, `after`, `limit` (10 unless said, 25 at most). Reads only |
| `POST …/desk/answers` | answers made elsewhere, taken in. An operator's |

The second route is for whoever has allowance elsewhere: an agent, another tool. A question is `system` (the
instructions, the same for every card), `user` (the card: the string, its field, the catalogue records it comes
from, the numbered candidates with what each says it is, and what a library's record of the work names: a heading
named there that is not a candidate is numbered after them and may be chosen) and `schema` (the shape of an answer). Each card is read
under today's rules as the desk shows it, which takes seconds, so `desk/questions` gives what it can in a minute:
`next` is the `after` to go on with, null at the end of the list. A string that already has an answer is passed over
unless `all=true`; `skipped` counts them.

An answer is one object:

| Field | |
| --- | --- |
| `step` | `choose` (the string names candidate `candidate`), `local` (something real that is none of them), `not-a-name`, or `unsure` |
| `candidate` | for `choose`, the candidate's number in the question; otherwise 0 |
| `recommendation`, `reasons` | a sentence, and a few reasons tied to what the card shows |
| `from_general_knowledge` | what the model recalled that the card does not show. Not checked, and said apart on the card |
| `about` | one plain sentence saying who or what the text names, as it could be printed on a public page about them ("English painter and writer on art, 1903-1992."): nothing of the card, the candidates or the choice. Only for `choose` and `local`; else empty. Kept apart from the reasons: where a person then takes the answer, the output writes it on the entity as a statement, with a source note that an AI helper suggested it and nobody checked it |
| `confidence` | `high`, `medium` or `low` |
| `to_check` | what a person should look at before acting |

`POST …/desk/answers` takes `model` (what answered, as it is to be said on the cards) and up to 200 `answers`, each
with its `stringId`, the question's `hash` and the `answer`. Each is answered `kept` or not, with `why`. An answer
is refused when the string no longer waits, when its `hash` is not that of the card as it stands, when its step is
not one of the four, or when it chooses a candidate the question did not give; the others are still taken. A later
answer for a string takes the place of an earlier one.

`hash` names a question by what may be chosen: the string and its numbered candidates. More being known of a
candidate leaves an answer standing; a candidate come or gone does not.

On the card, `help` carries `hasKey`, `mayAsk` (the person is an operator), `model`, `questionHash`, and `said`:
the answer's fields in the card's own spelling (`step`, `candidate`, `recommendation`, `reasons`, `generalKnowledge`,
`confidence`, `toCheck`), with `candidateLabel` and `uris` (what choosing the candidate would accept: record addresses,
or one entity's id), `model` (beginning `file ` when it was sent in), `by`, `at`, and `current`, false when the
card's candidates have changed since the answer was given. For a paid call it also has `inputTokens`, `outputTokens`
and `seconds`; `failed` is set, and the other fields empty, when the call came to nothing, and says why.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For` |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it; no such string, entity or act |
| `409` | the library refuses, in its own words (`detail`): nothing named to act on, an identifier held by another entity (`holder`) |
| `503` | the back end is [in maintenance](../state/#maintenance) |

`publishedElsewhere` on a card is a caution by candidate address: the candidate's heading names a country, and most of the name's records whose place of publication is known were published in another. It is said on the card and decides nothing.

`families` on a card lists the families of names (see [Families](../families/)) its name is in: `key` to open the family by, `label`, `names`, `records`, `said` (`kept`, `left`, or null when nobody has spoken of it), `by`, and where it was kept, `thing` (the thing this name was put in) and `thingNames`. A family asked for by a word and kept is included though it was not found from the strings. Null when the families were not yet counted when the card was made: they are then counted behind it, for the next card.
