---
title: load-authority
description: One authority file loaded into the store. It runs alone, with the back end in maintenance.
sidebar:
  order: 2
---

Loads one authority file into the store, from a download kept on the back end's machine. It replaces what was loaded
of that source before. Matching then needs no network, and is repeatable.

| | |
| --- | --- |
| Nature | `loads`: **it runs alone**, and the back end is [in maintenance](../../state/#maintenance) while it does |
| Role | an owner of the back end (it is a job of no one project) |
| Of a project | no |
| Steps | `load` |

It waits for every running job to end before it begins, and nothing else begins until it has ended: see
[what runs beside what](../../../concepts/jobs/#what-runs-beside-what). The largest files (the Library of Congress
names, Wikidata) take hours, so ask for one when the back end can be spared.

## Arguments

| Name | Type | | |
| --- | --- | --- | --- |
| `source` | string | needed | which authority file: one of the sources below |
| `file` | string | needed | the download to read, by its name below the back end's folder of authority files |
| `version` | string | | what to record as the version loaded: its date of issue, usually |
| `languages` | string | | for a Getty vocabulary: keep only labels in these languages (and those with none), as a list with commas (`en,fr`); every language when left out |
| `sitelinks` | string | | for Wikidata: the file of sitelinks to count for each item, by its name below the same folder |

## Sources

| `source` | What | `file` is |
| --- | --- | --- |
| `ulan` | the Getty Union List of Artist Names | an N-Triples file (`.nt`, `.nt.gz`), or the folder a Getty zip was unpacked to |
| `aat` | the Getty Art & Architecture Thesaurus | the same |
| `tgn` | the Getty Thesaurus of Geographic Names | the same |
| `loc-names` | the Library of Congress names | the MADS/RDF N-Triples download |
| `loc-subjects` | the Library of Congress subject headings | the same |
| `loc-genreforms` | the Library of Congress genre/form terms | the same |
| `fast` | FAST, OCLC's subject headings | the folder of its MARCXML files, or one of them |
| `mesh` | MeSH, the National Library of Medicine's subject headings | its N-Triples file, `mesh.nt.gz` |
| `wikidata` | Wikidata | the "truthy" N-Triples dump |

The files are each publisher's own downloads, under each publisher's terms; FAST is OCLC's, under the ODC Attribution
License; MeSH is the U.S. National Library of Medicine's, free of charge, its terms asking that NLM be acknowledged as
the source and that the MeSH version held be stated (the load keeps the edition's year on every record). Of MeSH the
descriptors and qualifiers are loaded, each with its entry terms; the supplementary records (chemicals, organisms) are
counted and left out. Nothing is fetched by the job: whoever runs the back end puts the download in the folder first.

## Result

```json
{ "source": "ulan", "records": 293841, "triplesRead": 41250113, "triplesUsed": 5120344, "seconds": 412 }
```

| Field | |
| --- | --- |
| `source` | as asked |
| `records` | authority records now in the store for the source |
| `triplesRead`, `triplesUsed` | for the N-Triples sources: statements read, and those the load had a use for |
| `recordsRead`, `withLibraryOfCongressLink` | for FAST: records read, and how many name a Library of Congress heading |
| `leftOut`, `edition` | for MeSH: supplementary records not loaded, and the edition's year |
| `itemsSeen`, `sitelinkRows` | for Wikidata: items seen in the dump, and rows of the sitelinks file read |
| `seconds` | how long it took |

(The figures in the example are made up to show the shape.)

## It fails when

- `source` is not one of the sources;
- `file` (or `sitelinks`) is not there, or is not a name below the folder of authority files;
- `languages` is given for a source that is not a Getty vocabulary, or `sitelinks` for one that is not Wikidata;
- the back end has not been told where authority files are kept.

## If it is stopped or interrupted

A load stopped part-way leaves the source as it was before or part-written, depending on how far it had got: ask for
it again. Until it has run to its end, treat that source as not loaded.
