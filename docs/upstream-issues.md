# Upstream findings for linked.art

Problems found on https://linked.art while making every published example reproducible. None of them is
worked around in the library: examples that cannot match the site carry a `[SiteIssue]` attribute whose
reason is reported by the tests and in `examples/coverage.md`, and the site's own JSON is validated against
the 1.0 schemas by `SiteJsonTests` (ids listed there as `KnownInvalid`). The owner files these upstream;
add the issue URL to the `SiteIssue` attribute and to this file once filed.

Existing issues already covering a finding: [#751](https://github.com/linked-art/linked.art/issues/751)
(`notation`). Searched the tracker on 2026-10-13 for the others without finding them.

Regenerate the schema evidence with `dotnet run --project tools/ExampleManifest -- validate`.

## 1. One URL, two examples

The site generates `https://linked.art/example/{id}.json` from the last code block that claimed the id, so
where two pages (or two blocks on one page) use the same id, one example's JSON is not published anywhere.

| Id | Example shown on the page | JSON actually published |
|---|---|---|
| `text/koot_nightwatch/1` | document page: textual content (`carried_by`) | document page: abstract work with `part_of` |
| `set/exhset/1` | collection page: unclassified exhibition set | exhibition page: set classified as Exhibition Collection |
| `object/spring/31` | assertion page: context-specific identifier assignment | vocab/required page: usage example with local `vocab/terms/painting` ids |

`person/rembrandt/2`, `provenance/manet_proust/1`, `provenance/payneheirs_getty/2`, `person/rembrandt/44`
also appear on two pages; `rembrandt/2` has identical content both times, the others are still to be checked
(Phase 1 step 8).

## 2. Missing example JSON redirects for ever

`https://linked.art/example/set/exset/1.json` (any id with no example) answers `301` to
`/example/set/exset/1.json.json`, which redirects to `.json.json.json`, without end. A 404 would be kinder
to crawlers. `tools/ExampleManifest fetch` follows no redirects for this reason.

## 3. Site JSON that the 1.0 schemas reject

38 of the 183 published examples fail validation against `https://linked.art/api/1.0/schema/`. The library
follows the site in every case (decision D15) and documents each property as a site-compatibility extra.

| Discrepancy | Site examples | Schema says |
|---|---|---|
| `notation` on referenced `Language` and `Currency` | object/nightwatch/1, /4, /41; text/koot_nightwatch/1; provenance/fixme/1, provenance/sharp_sale/1 | reference shapes allow no `notation` (#751) |
| `part_of` as an array | object/spring/back, object/spring/support, object/nightwatch/support (HumanMadeObject); activity/exhb/1, event/christies_24477_16/1, event/early_roman/1 (Activity, Period); object/spring/15 `changed_ownership_through[].part_of`; object/nightwatch/25 `attributed_by[].part_of`; /26 `modified_by[].part_of`; /9 `dimension[].assigned_by[].part_of` | single object |
| `classified_as` on actor and place references | activity/exha/1, activity/exhb/1, event/christies_24477/1 (`carried_out_by`, `took_place_at`); object/yiadom-boakye/1 (`assigned_by[].carried_out_by`); place/amsterdam/1 (`part_of`); provenance/unknown_faure/1 (`before`, `after`); provenance/fixme/1 (`paid_to`) | reference shapes allow only id, type, _label |
| `carried_out_by` reference must be a `Person` | activity/exha/1, activity/exhb/1, event/christies_24477/1 (Groups) | `const Person` |
| `used_specific_object` reference must be a `HumanMadeObject` | activity/exha/1, activity/exhb/1 (Set); person/rembrandt/10 `assigned_by[].used_specific_object` (LinguisticObject) | `const HumanMadeObject` |
| `before`/`after` reference must be a `Period` or `Event` | provenance/unknown_faure/1 (Activity) | |
| `part_of` of a text must be `VisualItem` or `LinguisticObject` | text/koot_nightwatch/1 (HumanMadeObject) | |
| `Name.part` items with `id` | person/rembrandt/4 | name parts carry no id |
| `Right.applies_to`, `Right.dimension`, `Right.part` | provenance/2, /3, /4, /5 | not in the `Right` definition |
| Embedded actors without `id` | provenance/2 (`transferred_title_of`, `transferred_title_to`), /4, /5 (`possessed_by`), provenance/fixme/1 (`paid_from`, `paid_to`) | `id` required on references |
| `participant` on embedded provenance parts | provenance/coffin_promise/1, provenance/nuveen_commission/1 | embedded activities have no `participant` |
| `Transfer` as a provenance part | provenance/transfer/1 | no `Transfer` definition in the 1.0 schemas |
| `current_permanent_custodian` single object | object/nightwatch/17 | array |
| `held_or_supported_by` array | object/letter/3 | single object |
| `_label` missing on a HumanMadeObject | object/nightwatch/18 | required |
| `MonetaryAmount` (with `currency`) in `Set.dimension` | set/24477_16_objects/2 | items are `Dimension` |
| `Group.members_exemplified_by` | group/14thc_italian/1 | not in the `Group` definition |
| `created_by`, `subject_to` on an embedded statement | object/nightwatch/70 | embedded LinguisticObject allows neither |
| `id` on a Name inside a TimeSpan | object/nightwatch/43 | |
| `RightAcquisition` part without `transferred_title_of` | provenance/yuag_stora/1 | required |

## 4. Schema files

- `object.json` declares the `used_for` property twice (the second definition wins in most parsers; the
  SchemaInspector keeps the first and warns).

## 5. Text

- "Rembrant's" typo and the capitalised "Painting" label noted in the original audit (`docs/01-current-state.md`).

## 6. Labels on the vocabulary pages differ from the labels in the examples

The required/recommended vocabulary tables and the usage examples beneath them disagree on a few labels;
the library's registry uses the label the examples emit and notes the table's label:

| AAT | Table | Examples |
|---|---|---|
| 300451544 | Sort Name | Sorting Name |
| 300435599 | Promise Activity | Promise |
| 300404669 | Display Name | Display Title |
| 300418049 | Statement | Brief Text |
| 300054686 | Publication Activity | Publishing |
| 300263831 | Rectangular | rectangular |
| 300404628 | Auction Lot Number | Lot Number |

## 7. Relations between organisations: asked on the Linked Art Slack, 2026-12-02

Not a fault in the site: four patterns the 1.0 schema allows and the site has no example of, asked by the owner on
Slack (with a made-up publisher's history) and answered the same day by Rob Sanderson. The issues were searched first
(`gh search issues`, open and closed): none asks these directly; the near ones are named below.

| Asked | Answer | Near issues |
|---|---|---|
| One body followed by a different body; a merger | `caused_by` between the groups' Dissolutions and Formations (the successor's Formation caused by the predecessor's Dissolution); a split is the reverse, one Dissolution causing two Formations. "It doesn't really say 'successor', just that there was a causal relationship. I could see a new relationship if this was a common pattern shared across datasets." | none found |
| A branch, subsidiary or department | "Yes, Groups can be `member_of` Groups, e.g. Dept member_of University." | #250, #662 (assumed there, not shown) |
| The same body renamed: when each name was in use | No good way in Linked Art at present. #781 will let a Name be created (so it cannot have been used before that), "but you can't destroy a Name, so you can't stop the old names". The SIG's usual answer is a custom 'end' event, which still does not say the name was in use throughout. "AAAO has phase-like structures though, which could serve as an extension until we can do Phases." | #387, #179 (both deferred), #781 (approved for 1.1) |
| "Published by X in association with Y" | "Yes, role pattern with some classifications on the sub-activities to distinguish lead from 'in association with'." | #493, #572 |

What follows for the alignment toolkit's kept relations (`FamilyRelation.Kinds`, docs/00-plan.md): `part_of` is
`member_of`; `succeeded_by`, `merged_into` and `absorbed` are `caused_by` from a Formation to a Dissolution, which
needs both events to have identifiers of their own; `renamed_to` is one Group with two Names and its dates kept in
our own data until Phases or an extension can carry them; `published_with` is the role pattern on the publishing
activity. A common "successor" relationship across datasets is the thing to raise upstream if ours proves common.

Found writing it, 2026-12-05 (not yet raised): the 1.0 JSON schema does not accept this shape as we write it. Its
`caused_by` (core.json `caused_byProp`) takes references typed `Event` or `Activity` only, so a Formation
`caused_by: [{"id": ".../dissolution", "type": "Dissolution"}]` fails validation (6 Group documents of 12,990 in
PMC's output). Either the schema's reference should admit the other event classes (Dissolution, Formation, and
presumably Birth, Death, Destruction), or the reference is meant to be typed `Event`: to ask.

The owner, 2026-12-20: keep writing the recommended shape though it breaks the published schema, and keep a more
permissive schema of our own for the case, "which also gives Rob something to look at". Done the same day:
`schemas/linked-art/local/changes.json` lists each change with its reason (this one, and a top-level Period's
`equivalent`, which event.json types as Activity only: no upstream issue found by search); `Align validate-output`
checks an output folder against either schema. Neither point has been raised upstream yet.


## 8. Terms for the levels of an archive (read 2026-12-20)

There is no agreed term for "series", "file" and the rest, and upstream knows it:

- [linked-art/linked.art#679](https://github.com/linked-art/linked.art/issues/679), "Missing vocabulary entries for
  archival hierarchies" (open, 2024-10-21): raised from the first converter of this same archive
  (digirati-co-uk/pmc-lux issue 21). "There aren't good AAT terms for the different archival levels in use": ask AAT,
  else define them somewhere like Wikidata, else define them ourselves. A comment (2025-11-12) lists Wikidata's:
  fonds Q3052382, sub-fonds Q117190471, series Q3511132, sub-series Q117190547, file unit Q59221146, item Q11723795.
  Marked blocked (2026-07-24) on discussion with the Records in Contexts people.
- [linked-art/linked.art#783](https://github.com/linked-art/linked.art/issues/783), "Further recommended vocabulary
  entries for archival collections" (open, 2026-04-29): collecting the levels in use. LUX only tells the top of an
  archive from anything below it; the Getty has specific types "but they're in a local thesaurus"; Leeds listed its
  own words on 2026-12-11 (Collection, Sub-collection, Series, Sub-series, File, Item, Piece and more). The matching
  issue on the other side is ICA-EGAD/RiC-O#154.

What the Getty does (its research collections, one collection followed from a file up, read by an agent the same
day, not a survey): a level is an `InformationObject` with `part_of` its parent, not a `Set` with `member_of` as
linked.art's archives page has it; the level is a term of a local thesaurus ("archival series", "archival file")
beside a general "archival component"; an item is a `HumanMadeObject` that says nothing of its maker or subject
itself; each record points only at its immediate parent; order among siblings is a dimension, a sequence number.

What this toolkit writes meanwhile: the two terms the archives page gives (Archival Grouping, Archival SubGrouping)
and the archive's own word for the level as a type at an address of the project's. When upstream settles the
terms, the project's own types are what gets mapped. The owner could add this archive's words to #783.
