---
title: Checks
description: Tests run over a project's own entities, each listing what it finds doubtful for a person to decide.
sidebar:
  order: 8
---

A **check** is a test run over the project's own entities that lists what it finds doubtful. Nothing on a list is
changed until a person says so: each row is decided by one of the acts below, or on [the entity](../entity/) itself.
There are nine, each known by a word, and a tenth list that is not a fault found but something to read:

| Check | Lists |
| --- | --- |
| `duplicates` | pairs of entities that may be one thing: two that hold identifiers which their sources say are one, or two of one label, whether they hold an identifier or are the project's own (one a string was decided as; not one a waiting string stands on) |
| `places` | places an import aligned to a namesake of the place meant; left out of the answer for a project that took no identifiers from an import |
| `notnames` | entities every one of whose strings is no name ("s.n.", "S.l.", a stray letter) |
| `namesakes` | people with an identifier born too late for the first record that names them |
| `dead` | people the rules stood a maker's name on who, a source says, had died before the date of a record the name is in, where the Library of Congress has another person of the name alive then: most are right (a reprint, letters), each for a look |
| `abroad` | places the rules matched outside the project's home place on a name written with no qualifier, where the gazetteer has a place of that name at home: not all wrong, each for a look |
| `cited` | strings on one record of a name, where another record of that name cites the string's book |
| `thin` | places with no gazetteer's or Wikidata's identifier, whose name the gazetteer has |
| `joined` | identifiers a person was given by a name alone, which the rules would no longer join; left out of the answer for a project where it lists nothing and no row of it was ever answered |
| `work` | names joined, by a rule or by a person, to the heading a library's record of the name's own book names: to read, and to take back where wrong |

Reading and deciding both need a `reviewer`. A project the person has no role in is answered `404`.

:::note
On [an entity](../entity/), `onChecks` names the `places` check by the word `away`.
:::

## Count the checks

### `GET /v1/projects/{project}/checks`

```json
{
  "countedAt": "2026-12-11T14:02:11Z",
  "homePlace": "United Kingdom",
  "checks": [
    { "check": "duplicates", "title": "Entities that may be one thing", "waiting": 147,
      "parts": { "probably-one": 61, "to-look-at": 52, "different-kinds": 20, "places-apart": 14 } },
    { "check": "places", "title": "Places the import aligned to a namesake", "waiting": 2, "parts": { "noted": 2 } },
    { "check": "notnames", "title": "Entities that are not names", "waiting": 0, "parts": { "records": 0 } },
    { "check": "namesakes", "title": "People aligned to a namesake", "waiting": 31, "parts": { "none-born-in-time": 12 } },
    { "check": "dead", "title": "Authors who had died before the book", "waiting": 127, "parts": { "records": 232, "first": 6 } },
    { "check": "abroad", "title": "Places matched outside the home country", "waiting": 38, "parts": { "one-at-home": 17 } },
    { "check": "cited", "title": "Authors whose book another record cites", "waiting": 418, "parts": {} },
    { "check": "thin", "title": "Places that say too little", "waiting": 99, "parts": { "one-to-give": 40 } }
  ]
}
```

`waiting` is how many rows the check holds; `parts` counts some of them by name (for `places`, `noted` is how many
were left with a note; for `notnames`, `records` is how many records the entities stand in; for `abroad`,
`one-at-home` is how many have exactly one place of the name at home; for `dead`, `records` is how many records
wait in its rows and `first` how many rows stand in the first part of its order). Where `homePlace` is null the project's rules
name no home place, and `abroad` counts nothing.

The counts come from the lists **as kept**: made at the first asking (some seconds for a large project), served as
they stand afterwards, made again behind the answer once two minutes old, and dropped when something is decided
here or a job of the project ends (a build, a matching: what was counted while it ran is not what the project holds after). `countedAt` says when. A check's own list, below, is always made afresh.

## The lists

Each answers an object with `items`.

### `GET /v1/projects/{project}/checks/duplicates`

Two entities, each with identifiers, whose authority records say they are one (`linked`) or that bear one label
(`sameLabel`). Each side has `id`, `label`, `class`, `records` and, where there is something to tell it by, `about`.

`part` sorts the pair by what the row itself shows: `probably-one` (their records say so and their names agree),
`to-look-at`, `different-kinds` (a body and its building, a place and a person of its name) or `places-apart`
(places of one name in different places).

A pair is decided by [comparing the two](../comparison/), then merging them or noting them as two things.

### `GET /v1/projects/{project}/checks/places`

A place whose name has no qualifier, whose Wikidata identifier came from an import, where a place of exactly that
name stands in the project's **home place** (`homePlace`, from its rules; with none the list is empty).

| Field | |
| --- | --- |
| `part` | `likely` (wrong: a string names the place at home, or that place is at least as written about), `look`, `unknown` (the item is not in the local index), `elsewhere` (a bare name on a place labelled as somewhere else) or `same-record` (the same place under another record) |
| `id`, `label`, `status`, `strings` | the entity, and how many strings stand on it |
| `name` | the bare name the row is about |
| `written` | its strings, as the records write them |
| `reason` | what a string itself, or a note left here, says of it |
| `item`, `itemSays`, `itemWrittenAbout` | the import's Wikidata item, what it says it is, and how many Wikipedia editions write about it |
| `homeUri`, `homeChain` | the place compared with it, and the places that is in, narrowest first |
| `homeCounted`, `homeWrittenAbout` | how much is written of that place, where known |
| `homeDoubt` | said when every string of the entity places it, and none in a place of the name at home |

### `GET /v1/projects/{project}/checks/notnames`

An entity with no identifier, every one of whose strings is no name. `strings` are its strings (`id`, `text`);
`records` how many records they are in; `waiting` how many of them wait at the desk; `reason` the one the strings
suggest: `nothing-known` (the cataloguer's "s.n.", "S.l.", "[publisher not identified]") or `record-wants-fixing`
(a stray letter or number).

### `GET /v1/projects/{project}/checks/namesakes`

`yearsBefore` is the fewest years a person is born before the first record that names them. Each item is a person
(`id`, `label`), the year of that first record (`firstYear`), their `strings`, and their `identifiers`: `uri`,
`source`, `label`, `born` (where its source says), `tooLate`, and `kept`: whether the check would keep it (where
none was born in time, none is kept: the whole cluster is another person's).

### `GET /v1/projects/{project}/checks/dead`

Authors who had died before the book. A row is a person entity on which a **rule** (not a person, and not the
record's own identifier) stood a string of a field the project's rules mark as naming who made or issued a record,
where:

- one of the entity's identifiers states a death (both edges of it, within about two years; a heading that ends
  with another year is believed before its source's date field), and a record the string is in has a first year
  later than that death;
- the Library of Congress has another person, not on the entity, with a stated birth, who bears the string's own
  name (the name as written, less its brackets and dates; where it is written forename first, the name of the
  entity's own Library of Congress heading), and who was alive and adult at that record: born 15 to 95 years before
  it, and not stated dead before it;
- the record has no decision of its own for the string.

**Most rows are right**: a reprint, a facsimile, a volume of letters or a catalogue of an artist's work is rightly
given to someone who has died. `rightInNine` (8) is how many rows of nine were right when the check was read on a
catalogue of 300,000 records (40 rows read, 4 or 5 of them a living writer given to an earlier namesake). The check
says of no row that it is wrong, and nothing in a row is chosen for the reader.

```json
{
  "rightInNine": 8,
  "items": [
    { "id": "h3k8w2pq", "label": "Weaver, Thomas, 1773-1843", "died": 1843, "diedBy": "Weaver, Thomas, 1773-1843", "diedSource": "loc",
      "records": [
        { "key": "4411|library|b20931", "string": 4411, "text": "Weaver, Thomas (author)", "year": 2018,
          "record": { "system": "library", "record": "b20931", "title": "From Soane to the strip", "date": "2018", "field": "person", "naming": [] },
          "aliveThen": ["http://id.loc.gov/authorities/names/n2001012345"] }
      ],
      "waiting": 1,
      "namesakes": [ { "uri": "http://id.loc.gov/authorities/names/n2001012345", "label": "Weaver, Thomas, 1950-", "born": 1950, "died": null, "heldBy": null, "heldByLabel": null } ],
      "namesakesInAll": 1, "byRecord": false, "order": "unnamed" }
  ],
  "left": []
}
```

| Field | |
| --- | --- |
| `died`, `diedBy`, `diedSource` | the year of death, the heading that states it and that heading's source |
| `records` | the first twelve records later than the death, earliest first, each as a card gives a string's records, with its `year`, its `key` for an answer, and `aliveThen`: which of `namesakes` were alive and adult at it |
| `waiting` | how many such records there are in all |
| `namesakes`, `namesakesInAll` | the first eight other people of the name, earliest born first, and how many there are; `heldBy` is the project's entity that already holds that person's record |
| `byRecord` | a record of the person was decided alone before: "right" for every record is then recorded record by record too |
| `order` | why the row stands where it does, by what it shows: `role` (a record's title does not name the person, and the string gives a role a dead person seldom has: editor, introduction, foreword, preface, contributor, curator, compiler, interview, essay), `unnamed` (a title does not name the person), `named` (every title names the person), `dated` (every string of the row itself carries the year of death). In that order; within each, the fewest namesakes first, then by label |

`left` are the people answered for the whole row: `id`, `label`, `died`, `answer` (`right` or `cannot-tell`) and
`said`, the note. `dead/look-again` puts one back. Empty where the project's rules mark no field as naming makers
or agents.

### `GET /v1/projects/{project}/checks/abroad`

Places the rules matched outside the home country. A row is a place entity that is aligned and not confirmed, holds
a gazetteer's (TGN's) record whose chain of wider places does not name the project's home place, and stands on at
least one string written with no qualifier (no comma, parenthesis or bracket) that a rule and not a person decided,
where the gazetteer has a place of the same name whose chain does name the home place. Some rows are right (a book
published abroad names a place abroad) and some are not; the check lists both for a person to say. `homePlace` is
the project's; where it is null, `items` is empty.

One name may be one place in one record and another in the next, so the check is decided by record. Each item
carries the records its unqualified, rule-decided strings stand in, less any record that already has a decision of
its own. A string all of whose records have their own decisions no longer lists its place: a place leaves the list
when it is confirmed, mended, or has no such record waiting.

| Of an item | |
| --- | --- |
| `id`, `label` | the entity |
| `strings[]` | each string on it: `id`, `text`, `records` (how many records it is in), `bare` (written with no qualifier) |
| `matched`, `matchedLabel`, `matchedIn` | the gazetteer's record it holds, its name, and the places that is in, narrowest first |
| `homes[]` | up to thirty places at home that the gazetteer knows by the name, whether as its first name or among its others ("Kingston upon Thames" for "Kingston"); the most written about first, then those of exactly the name: `uri`, `label`, `in` (its chain), `writtenAbout` (Wikipedias, 0 when not known), and `heldBy`, `heldByLabel` when an entity of the project already holds that record |
| `homesInAll` | how many places of the name are at home in all |
| `records[]` | up to twelve of the records that wait: `key` (names the record in a decision), `string` and `text` (the string it is under), and `record`, the record as the desk card gives it: `system`, `systemName`, `record`, `url` (the record's own page, where the project has one), `title`, `date`, `field`, and `naming[]`, the record's naming fields (`name`, `values`), the string's own field first |
| `waiting` | how many records wait in all |
| `byRecord` | a record of the place has been decided alone already: every further decision of this place is by record |

Beside `items` the answer has `left`: the places a person said could not be told (`abroad/cannot-tell`, below). They
are off the list and not counted, and stay as they were matched: `id`, `label`, `matchedLabel`, `matchedIn`, and
`said`, the note that left them. `abroad/look-again` puts one back.

Where a decision by record moves some records of a place to the place at home, the name becomes two entities of one
label. The two are noted as two things then and there, each naming the other, as the
[comparison](../comparison/) would note them, so the `duplicates` check does not list the pair.

### `GET /v1/projects/{project}/checks/joined`

Where one source has a single record of a name and another source's record carries the dates the string gives, the
rules join the two as one person. This check lists the joins they would no longer make: the lone record's own dates
are at odds with the string's (it was at work before the person was twelve, or its description gives another birth),
or its source gives it only a span of years it may have lived in and the string is written with a role that is not a
maker's ("(author)"). Each item is the person (`id`, `label`), the string the join was made for (`string`, `text`),
the identifier (`uri`, `source`, `uriLabel`) with what its record says of its person (`says`) and `why` it would not
be joined now, and the dated record it was joined to (`datedUri`, `datedSource`, `datedLabel`, `datedSays`).

### `GET /v1/projects/{project}/checks/cited`

A list made by the `find-cited` command, as it stood when that last ran. `skip` and `limit` (50 unless said, 200
at most) page through it; `total` is how many strings there are.

Each item is a string (`string`, `text`), a book it is in (`title`), how many `records`, the entity it was decided
as (`entity`, `entityLabel`), and `cites`: the records of the same name whose source cites the book (`uri`, `label`,
`citation`). `entityHasSource` false means the entity has no record of that source, and may be the person, lacking
only the record. `linked` means one of its identifiers and the citing record are linked in their sources: the same
person.

### `GET /v1/projects/{project}/checks/work`

What stands on a library's record of a name's own book, the latest first: what the rule for the one a work's record
names decided, and what a person decided at the desk as an entity that holds the heading such a record names. The rule decides a
waiting name only where a library's record of its own book names one person of the name, the name agrees by a
forename in full, the title is one a namesake would not share, and the heading either cites a title of the name's
records or gives dates that fit. It goes by that library's cataloguing, which is sometimes wrong about which person
of a name wrote a book: this list is where a person reads what it did. A project runs the rule only where its
manifest's `byWorkRecord` names fields.

`skip` and `limit` (50 unless said, 200 at most) page through it; `total` is how many names, `records` how many
records between them. `alone` is how many of the names rest on the library's word alone (the heading's own sources
cite none of the titles), `byPerson` how many a person decided. With `alone=true` only the names that rest on the
library's word alone are listed and counted in `total`, and `onlyAlone` is true.

Each item is a name (`string`, `text`, `field`), the entity it was decided as (`entity`, `entityLabel`), the heading
the work's record names (`heading`, `headingLabel`), and `condition`: `cited` (the heading's own sources cite a
title of the name's records), `dated` (by the rule: the heading is dated, and the dates fit the records) or `alone`
(by a person: the heading's sources cite none of the titles). `by` is who decided it at the desk, and is absent where
the rule did: such a name is taken back with the desk's own `undo`, not with `work/take-back`. `whole` says the name
itself was decided; where false only `records` of its records were, and the rest wait at the desk. `titles` are up
to three of the records' titles, `at` when it was decided.

The names a helper said do not fit their heading are listed first, then those it could not tell, then the rest, the
latest decided first. `asked` is how many of the names listed a helper has been asked about, `doesNotFit` how many
it said do not fit. An item's `fit`, where there is one and the row has not changed since it was asked, gives the
helper's `fit` (`fits`, `does not fit`, `cannot tell`), `why`, `confidence`, `model`, `by` and `at`. It is a flag
for a person to read: nothing is decided or changed by it.

### `GET /v1/projects/{project}/checks/work/questions`

The fit questions of that list, for a helper elsewhere (an agent or a model of the user's own): one narrow question
of each name, whether the work fits the heading the name was joined to, going by what the heading was made from, the
other works listed under it and its dates. The answer comes back in the shape the desk's questions use: `system`
(the instructions), `schema` (the shape of an answer) and `questions`, each with `stringId`, `text`, `field`, `hash`
and `user` (the card as text). `alone=true` asks only of the names on the library's word alone. In the list's order
from `skip`, up to `limit` (50 unless said, 200 at most); a name already answered whose row has not changed is
passed over unless `all`, and counted in `skipped`; `next` is the `skip` to go on from. Reads only.

### `POST /v1/projects/{project}/checks/work/answers`

Takes fit answers made elsewhere: `{ "model", "answers": [{ "stringId", "hash", "answer" }] }`, between 1 and 200,
each `answer` the object the `schema` describes. An answer is kept, in place of any before it, when its name is
still in the list and its `hash` is that of the row as it stands; otherwise it is refused with `why`, and the others
are still taken. The reply is `{ "kept", "answers": [{ "stringId", "kept", "why" }] }`. For a project's operator.
Nothing is decided or changed by an answer.

In the count of the checks its `waiting` is how many names stand by the rule, and its part `whole` how many of them
were decided whole. It is nothing waiting to be mended, and a page that totals the checks should leave it out.

### `GET /v1/projects/{project}/checks/thin`

| Field | |
| --- | --- |
| `part` | `one` (one record to give), `doubt` (one, in the home place, and not where the entity's own label says it is), `held` (the record is on another entity: the two may be one place) or `several` |
| `id`, `label`, `strings`, `sources` | the entity, how many strings stand on it, and where its identifiers come from |
| `name` | its name without its qualifier |
| `search` | what to search the indexes by: the name and, where the entity's label says where the place is, that, with an abbreviation written out ("Cambridge Massachusetts" for "Cambridge, Mass") |
| `offer` | the record to give in one press: `uri`, `label`, `chain` (the places it is in), and `lat` and `long` where the gazetteer gives coordinates |
| `joinedBy`, `joinedBySource`, `joinedThrough` | where the gazetteer has several of the name and nothing else settles on one: an identifier the entity already holds (`joinedBy`, of `joinedBySource`, as `loc`) that a Wikidata item (`joinedThrough`) names together with exactly one of those places. That place is then the `offer`, the row's `part` is `one`, and these say why. Null where the items name none of the places, or more than one: nothing changes then. It is the check's offer, for a person to give; no rule matches by it |
| `holder` | the project's entity that already holds the offered record |
| `named`, `atHome` | how many records of the name the gazetteer has, and how many of them in the home place |
| `asSaid` | how many of them are where the entity's own label says the place is (every word of its qualifier in the record's chain of wider places, a state's or province's abbreviation read as written out). These come first; where there is exactly one, it is the `offer` |
| `choices` | for `several`: the likeliest four, those where the label says first, each with its `kind` of place and how much is written of it, where known, and `lat` and `long` where the gazetteer gives coordinates |

## What there is to decide of a place

### `GET /v1/projects/{project}/checks/places/decision?id=…`

Everything a person needs to decide one entity of the `places` check, string by string. `404` when the entity is
not on the list.

| Query | |
| --- | --- |
| `id` | the entity |
| `find` | optional: search the project's places, for one known by another name. Answered in `found` |
| `ifind` | optional: search the authority files, for a place the project does not have. Answered in `records` |

| Field | |
| --- | --- |
| `id`, `label`, `homePlace` | the entity and the project's home place |
| `item` | the import's Wikidata item: `uri`, `says`, and `lat`, `long` where known |
| `pulled` | said when the item was not in the local index: it was fetched from Wikidata and kept, or why it could not be |
| `homes[]` | the places of the name in the home place: `uri`, `name`, `chain`, `kind`, `lat`, `long`, `kmFromItem`; `holds` (the entity is this place by the gazetteer identifier it holds), `onEntity` (this identifier is on the entity), `holder` (the project's other entity that has it) |
| `agreeing` | the place at home the item itself names: the entity is then probably right |
| `meant` | set when the item is one place of the name and the entity, by its identifier or its strings, another |
| `preselect` | the place to have chosen for the person, where there is exactly one such |
| `odd` | a string that is neither where the item is nor in the place the item names |
| `rival` | a better-known place of the same name elsewhere, which the bare label would be taken for |
| `suggestedLabel` | a label with a qualifier: the Library of Congress heading the entity holds |
| `strings[]` | its strings: `id`, `text`, `field`, `records`, and `shown`, some of the records: `id`, `title`, `date`, `element` (where in the record the string came from) and `fields[]` (`name`, `values`), the record's fields that name things |
| `others[]`, `found[]` | the project's other places of the name, and those `find` found: `id`, `label`, `status`, `sources`, `placement`, `strings` |
| `records[]` | what `ifind` found: `uri`, `source`, `label`, `type`, `chain`, `says` |
| `identifiers[]` | the entity's identifiers: `uri`, `source`, `method`, and `imported` (an import gave it, so it probably describes the same wrong place) |
| `swap` | offered where the entity may be the right place with only its Wikidata item another record: `itemSays`, Wikidata's places of the name (`items`) and the gazetteer's (`gazetteer`) |

:::note
This reading may call out: an item missing from the local index is fetched from Wikidata, once. Not while the back
end is [in maintenance](../state/#maintenance).
:::

## What a person decides

Every act answers `200` with what was done, in a sentence for a person:

```json
{ "said": "\"Glencoe\" confirmed as it is. Nothing is left to decide for it.", "entity": { "id": "k2x9wq4h", "label": "Glencoe", "class": "place", "status": "confirmed" }, "stillListed": false }
```

`entity` is the entity it was done to, where it is still there; `stillListed` whether the row is still on its list.
The kept lists are dropped, so the next [count](#count-the-checks) is made afresh. Each is refused with `503` while
the back end is [in maintenance](../state/#maintenance).

| Address, after `/v1/projects/{project}/checks/` | Body | |
| --- | --- | --- |
| `places/decide` | see below | decide a place string by string |
| `places/swap-item` | `{ "id", "item", "gazetteer": [] }` | the entity is the place, and only its Wikidata item is another record: replace the item |
| `places/note` | `{ "id", "text" }` | not decided: the row stays, with a note on the entity |
| `notnames/decide` | `{ "id", "reason" }` | every string decided as not a name (`nothing-known` or `record-wants-fixing`), and the entity removed |
| `namesakes/mend` | `{ "id", "keep": [] }` | the identifiers named are kept and the rest removed; with none kept, the strings are decided again without the entity |
| `namesakes/string` | `{ "id", "string" }` | the entity is right, and this one string is another person of the name: taken off and decided again |
| `namesakes/right` | `{ "id", "why" }` | the source's date is what is wrong: off the list, with a note |
| `abroad/right` | `{ "id", "why", "records": [], "except": [] }` | the place abroad is the one meant. `records` are the keys of the records it is said of, or `except` the keys of those it is not said of (not both); neither, and it is said of every record that waits. Of every record, where `byRecord` is false: the entity is confirmed, with a note, and leaves the list. Otherwise each record is decided for itself onto the entity it already stands on, as the desk decides one record alone, which records that a person looked at it; the rest wait, and the answer's `stillListed` says whether any does |
| `abroad/home` | `{ "id", "home", "records": [], "except": [] }` | the place is the one at home: `home` is one of the row's `homes[].uri`; `records` and `except` as for `abroad/right`. Of every record, where `byRecord` is false: every identifier the entity holds is removed, and it is merged into the project's entity that holds that record or, where none does, given it; its strings stay. Otherwise each record is decided for itself onto the place at home (the project's entity that holds that record, made if there is none); the rest stay on the place abroad |
| `joined/remove` | `{ "id", "uris": [] }` | the identifier is another person's of the name: taken off the entity, whose strings and other identifiers stay |
| `joined/right` | `{ "id", "why" }` | the two records are one person's: off the list, with a note |
| `cited/move` | `{ "moves": [{ "string", "uri" }] }` | each string decided as the record that cites its book |
| `cited/give` | `{ "id", "uri" }` | the entity is the person and lacks only the record: the record is added to it |
| `cited/stays` | `{ "string" }` | the string is right where it is: off the list, and not brought back |
| `work/take-back` | `{ "string" }` | what the rule decided of the name is taken back: it waits at the desk as it did before, with a note of who took it back. `409` when nothing of it stands by the rule |
| `dead/right` | `{ "id", "why", "records": [], "except": [] }` | the person who had died is the one meant. `records` and `except` as for `abroad/right`. Of every record that waits, where `byRecord` is false: a note on the entity says so (with `why`, where given), nothing else changes, and the person leaves the list for its `left`. Otherwise each record named is decided for itself onto the entity it already stands on, and the rest wait |
| `dead/other` | `{ "id", "person", "records": [], "except": [] }` | another person of the name is the one meant: `person` is one of the row's `namesakes[].uri`, alive and adult at every record named (`409` otherwise, naming the record's year). Each record is decided for itself onto the project's entity for that person, made with that identifier where the project has none. The entity the records stood on is not changed; the two are noted as two things, each naming the other |
| `dead/cannot-tell` | `{ "id", "why" }` | the records do not say which person is meant: the entity stays as it is, a note says so, and the person leaves the list for its `left` |
| `dead/look-again` | `{ "id" }` | a person answered for the whole row (`right` or `cannot-tell`) is listed again, with a note. `409` when it was not so answered. A record decided for itself is taken back as at the desk, on its string's card |
| `abroad/cannot-tell` | `{ "id", "why" }` | nothing in the records says which place is meant: the entity stays as it is matched, a note says so (with `why`, where given), and the place leaves the list for the list's `left`. `409` when the place is not on the list |
| `abroad/look-again` | `{ "id" }` | a place left so is listed again, with a note. `409` when it was not left |
| `thin/give` | `{ "give": [{ "id", "uri" }] }` | each place given the gazetteer's record named |
| `thin/none` | `{ "id" }` | no gazetteer record is this place: off the list, with a note |

Where several are done in one act (`cited/move`, `thin/give` with more than one), what could not be done is said in
`said` and the rest still is. One alone is refused as itself: `409`, with `holder` naming the entity that already
holds a record.

### `POST /v1/projects/{project}/checks/places/decide`

```json
{
  "id": "k2x9wq4h",
  "go": [4411, 4412],
  "place": "http://vocab.getty.edu/tgn/7010376",
  "records": [],
  "remove": ["http://www.wikidata.org/entity/Q1234"],
  "label": "Glencoe",
  "give": null
}
```

| Field | |
| --- | --- |
| `go` | the strings that are another place. The entity's other strings stay |
| `place` | where they go: an identifier's address, or `entity:` and the id of an entity of the project |
| `records` | instead of `place`: records of the authority files that are all the one place (one place often stands in several files). One the project already holds comes first; the entity that takes the strings is given the rest |
| `remove` | when every string goes: the identifiers to take off the entity |
| `label` | for the strings that stay: what the entity is called |
| `give` | an identifier to give the entity, when it is right and lacks the gazetteer's |

Every string stays: the entity is kept and confirmed under the label. Every string goes: the entity is merged into
the project's entity for the other place, or given that place's identifier. Some of each: those that go are decided
onto the other place, and the entity is confirmed for the rest.

## Statuses

| Status | When |
| --- | --- |
| `400` | no `X-Acting-For`; no `id` |
| `401` | no known client key |
| `404` | no such project, or the person has no role in it; no such entity; the entity is not on the list |
| `409` | the library refuses, in its own words (`detail`); a record held by another entity (`holder`) |
| `503` | decided while the back end is [in maintenance](../state/#maintenance) |
