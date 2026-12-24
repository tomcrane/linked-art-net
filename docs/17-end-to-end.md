# 17. End to end: from catalogue exports to Linked Art

**What this tool is.** You have exports from a library or archive system: tens of thousands of records naming
people, organisations, places and subjects. Mostly these are plain text; some carry an authority identifier a
cataloguer once added; often it is a mixture. The tool works out which real-world thing each one means, links it to
the authority files (Getty, Library of Congress, Wikidata), lets people settle what the software cannot, and is
meant to publish the result as Linked Art. An identifier already in a record is strong evidence, not the end of the
matter: it can be wrong, and one identifier is rarely all of them, so everything is aligned as far as it can be.
Most of the work is automatic; the tool's job is to make the remainder quick for a person and to keep every
decision explainable.

**What this page is.** The whole process, start to finish, in as few words as possible, with an honest mark against
each step. It is written for someone who has done this kind of work and wants to judge how far the tool goes.

- `BUILT` works today.
- `PART` works, with the limit the line names.
- `GAP` not built yet.

Some steps are run by a person at a web page (the **workbench**); others are still commands in a terminal, and the
line says which. Scale, for reference: the first library it was built on has about 86,000 distinct strings, and one
automatic pass over them takes about three hours.

Last checked: 2026-12-08. This page is kept current as steps are built.

## 0. Once, before any project

- `BUILT` Load the authority files locally: Getty ULAN, AAT and TGN, Library of Congress names, subjects and
  genre/form terms, Wikidata, and FAST (OCLC's subject headings, used to follow a FAST number in a record to the Library of
  Congress heading it was made from; FAST data is OCLC's, under the ODC Attribution License), and MeSH (the U.S. National Library of Medicine's subject headings, for a medical
  library's subjects; 31,294 records loaded 2026-12-23, the 2027 edition; no project's rules name it as a source to search yet). Matching
  then needs no network and is repeatable. Terminal.
- `GAP` A routine for when an authority file is reissued: reload it and see which earlier decisions it affects.
- `GAP` While an authority file loads, the tool should show as down for maintenance: matching beside a load
  is slow or fails. Today the person running the load simply runs nothing else.

## 1. Work out what the export is

The first question of any project is "what do we actually have here": what format the export is in, which of its
fields name people, organisations, places and subjects, how each field is written, and whether any carry
identifiers.

- `PART` Two exports are read today (one library system's XML, one archive system's authority file). Their field
  names and habits were learned by hand and are fixed in code, so a different export means new code.
- `PART` The tool describes an export it has not been told about: recognises the format (binary MARC, MARCXML, or
  any XML of repeated records), and lists every field with how many records fill it, how many different values it
  has, how the values are written (surname first, life dates, a role in brackets), what may divide a list inside
  one value, which authority identifiers appear, and samples. It copes with the faults real exports have (a wrong
  encoding declared, stray bytes, undeclared characters) and says what it found. Terminal; tried on five files from
  two institutions. Delimited text with a row of column names (CSV, or tab-separated; UTF-8 or Windows-1252) is
  described the same way, each column a field. Not yet: JSON exports, zipped files.
- `PART` From that description, a proposal of what to gather, for a person to confirm. For MARC it is made by
  rule: which fields name people, families, bodies, meetings, publishers, places, subjects and genres; which
  subfields make the name, say a role, or carry an identifier; each shown with real values as written and as they
  would be read. Fields MARC cannot settle (uncontrolled subject words, local fields, other scripts) are listed
  for a person, and fields deliberately not read are listed with the reason. For any other export it only lists
  the fields that look as if they name something, with why. Terminal; a report file, nothing is gathered yet.
- `PART` For an export that is not MARC, the AI helper's reading of the description (two models by turns until
  they agree) is turned into a rules file: which field names a record, which fields are gathered and as what,
  how a list or a heading's subdivisions are divided, where a role is written. Everything the helper said that
  the rules do not carry (habits of punctuation, kinds of record to leave out, what was guessed) is listed for
  the person who reads and mends the file. One general reader then gathers the export by that file and by no
  code written for it. Tried on the first library's own export against the reader written for it by hand: the
  same corporate authors (all 4,734), the same persons bar 3 in 100 once the role is set aside, the same places
  bar 5 in 100 once brackets are; subject headings differ, because that library's were cleaned by hand before
  they were ever gathered. Terminal. `GAP` No workbench page to confirm on; XML only (no CSV or JSON); the
  reader does not send a name to another field by its role, leave records out by kind, or strip the brackets
  of a supplied value: a project's rules cannot say those yet.
- `BUILT` A file that is neither MARC nor EAD is read as a person confirms, on a workbench page ("How is this
  file read?"): delimited text with a row of column names, or XML of another make. The page shows each field with
  its counts and samples from the file and asks what it is (the record's number, its title, its date, a person, a
  body, a place, a subject, a kind of thing, a note, the number of another record in this project; another number of
  the record, what it is made of, how it was made, where it is kept, the collection or series it belongs to,
  the language of a text, a web address of its IIIF manifest, of a IIIF image service or an image file of it, or
  of a web page about it; or not read),
  how names are written, and what divides several in one value. It asks, once, what a record of the file is (a
  text, an image, another object), and of each field of people, bodies, places or subjects what they are to a
  record (made it; shown in it; what it is about; where it was made), wherever more than one may be said: neither
  is assumed, and a reading that does not say is refused in words. A building is given as a place. Fields named as Dublin Core's elements arrive chosen, as a starting point; otherwise a little is
  guessed from the names alone and said to be a guess. The reading is tried first (records that would be read,
  rows with no number, numbers that repeat, the names of each kind and of each thing they are to a record, the
  numbers of other records with how many are a record's where the project has other sources, the first twenty
  records, the longest values; and each field of web addresses with how many values are not an address, no
  address being asked for) and nothing is read until it is confirmed. It is saved as the rules of that source alone, with contexts of the
  source's own (names of two things to a record never in one), and can be changed later, which reads the source
  again. No AI is asked. `GAP` JSON is not read; an object that is neither an image nor a text cannot say what it
  is about; a reading cannot leave records out by kind, send a name to another field by its role, or take a date's range.
- `PART` A project says what one of its own fields means, on top of the format's rules: for instance that an
  uncontrolled index field holds former owners in this catalogue, and that "Estate of ..." or "... Collection"
  round a name is a role to keep while the name within is matched. Given as a small rules file when the project
  is built. Terminal. `GAP` No workbench page for it; a couple written as one value ("Alexandra and Sidney
  Sheldon") stays one entity, to be modelled as a group and its members at the output.
- `PART` An AI model reads the description of an export and says which fields to gather and how each is
  written (what divides a list, what divides a subject from its subdivisions, where a role is given, other
  habits), which fields only look like names, which sort the records into kinds a project may leave out, and
  what it would ask the cataloguers. Tried once, on the first library's export: it found the fields the
  hand-written reader uses, and habits no mechanical count could (subject subdivisions joined by a single
  hyphen; "&" inside firm names not dividing a list). A second model checks the first and they answer by turns
  until two answers running would have the software do the same, within a limit of calls; on that export they
  agreed at the third answer, the check having removed three things the first proposed. Each answer is a paid
  call (about 77 cents in all for that export). Terminal; the answer is a report, not yet turned into rules.
- `PART` Gathering by rules instead of by code written for one export: built for MARC (binary or MARCXML),
  where a project starts from the standard's rules and nothing of any one collection. First trial: 3,904
  records of another library's publications, gathered and matched with no rules of its own and no desk work.
  Where its records already gave a Library of Congress identifier for a person or organisation (1,753 names),
  the matching, which was not shown them, chose the same one for 89 in 100, left 10 in 100 for a person, and
  chose a different one for 8 names.
  `BUILT` A record's own identifier (Library of Congress, Getty, or a FAST number, which is followed to the
  Library of Congress heading it was made from) is then taken as the cataloguer's decision for that name,
  subject or genre, unless the dates or the kind of thing are at odds, in which case a person looks. On the
  same trial that halved what waits for a person (838 pieces of text to 459, of 16,155) with nothing wrongly
  joined that we have found. `GAP` For other exports
  the two hand-written readers still do the gathering, and a person cannot yet confirm or change a proposal
  and have it become the project's rules.
- `PART` A training catalogue of a made-up library (`training/`): invented records of real people, bodies and
  subjects, made by one generator with an answer key for every name: 600 records, 65 of them planted lessons and
  houses, and a guide of eight pages (`training/guide/`) that the workbench shows in Help with the catalogue as a
  download (`/help/training`). Not yet: pictures in the guide, the archive, a second source.
- `PART` Sample exports from another library to try all this against: two small MARC sets from an art library are
  in hand (an auction catalogue set and a museum's publications), looked at and not yet read by the tool.
- `GAP` A check that an export is complete before work starts.

## 2. Create a project

- `BUILT` One command creates the project and runs every automatic step below in order, from the first
  library's exports or from a MARC file; a stopped run can be taken up from any step. Terminal.
- `PART` The project's rules (which field names people, which names places, how a list in one field is split, what
  to leave out) are held as one readable document per project. A new library starts from the first library's rules,
  not a neutral set.
- `BUILT` A project can be removed completely, so trial runs leave no clutter. Terminal.
- `PART` Setting up a project from the workbench ("New project", 2026-12-23): a person sends a MARC export (or
  chooses one waiting in their own incoming folder on the back end, for a very large file put there by other
  means), names the project, says where home is, and follows the build on a page; it stops for the families of
  names and is carried on with one button. The file is passed to the back end as it arrives, never held by the
  workbench (tried with 1.5 GB). Who may: the back end's owners, or anyone where it is set so. A file that is neither MARC nor EAD
  starts a project alone, by way of the page that asks how it is read (section 1). `GAP` For MARC and EAD the
  fields found are not shown and the rules not adjusted before the build.
- `BUILT` Several exports into one project (2026-12-23): the "New project" page takes several files, each said to
  be of a source system (`library` unless said). Files of one system are parts of one catalogue and are read
  together (a record two of them hold is read once, the first standing, and the repeats are counted on the build's
  page); files of different systems are kept apart, in one build with one stop for the families. A file is added
  to a built project from Settings ("The files the project is read from"): more of a system it has, read again
  whole with its earlier files, or a system new to it. The names it brings are added undecided, nothing decided is
  touched, and the build's page offers to match the new names. The project's files are kept in the back end's
  folder of exports and removed with the project. A file that is neither MARC nor EAD is added as a source
  of its own, one file, by way of the page that asks how it is read. `GAP` Putting a newer export in an older
  one's place is not done ("a fresh export as routine"); matching the new names does not carry the families out
  again or find the checks' lists again.
- `PART` An archive's descriptions as EAD (EAD 2002 or EAD3) are read without rules of the project's own, as MARC
  is: every description, at each level, is a record with the one it is a part of, and the people, families,
  bodies, places, subjects and genres it tags (as the material's creator, as index terms, or marked in its title
  and prose) are gathered as names of their own contexts, with any authority identifier written on them. Taken on
  "New project" and added from Settings as a source of its own. Written to the output by its levels:
  a set for each level that is part of the level above, an object for each item, the prose as notes under the
  archive's headings, a creator as who made or gathered it, the other names as what it is about, and a number it
  gives of a record of another of the project's sources as a link to that record. `GAP` Prose that tags no names
  is kept as text and not read for them; which descriptions are left out (a closed file) is set by a command,
  not from a page.

## 3. Gather the text

- `BUILT` Every name, place and subject is collected once, with the records and field it came from. A decision
  about a piece of text then applies to all its records at once.
- `BUILT` Lists and compound subject headings are split into their parts.
- `PART` A value that names several bodies in a phrase ("X in association with Y", "Published for X by Y") can be
  read as its members, so that gathering by one of them reaches the record: a rule a project turns on for a
  field, with a dry run that lists what every such value would become. "and" is never cut by rule ("Thames and
  Hudson" is one body): a cut there is proposed only where both sides are names the field already has, and is
  written down value by value. The rule is turned on from the terminal (`Align joined-names`); no workbench page
  does it yet.
- `BUILT` At the desk a person can say "it is more than one name" of a value in such a field and give the names,
  one to a line: each becomes a name of its own with the value's records, the project's rules remember it, and
  Undo takes it back.
- `PART` Identifiers already in the records are gathered with the name they belong to. Built for an archive's
  authority file where cataloguers wrote VIAF or ULAN numbers into a text field, and for MARC records (subfields
  `$0` and `$1`).
- `PART` A newer export can be collected over an older one (new text added, vanished text marked). Tried only with
  the same export twice.

## 4. Sort the recurring organisations first ("families")

The names that cause most trouble are organisations written many ways, or several organisations that look alike:
an auction house under five names over two centuries; "National Gallery" meaning London unless it says Washington.

- `BUILT` The workbench finds groups of names that share a distinctive word, from the text alone.
- `BUILT` A person says which names in a group are one organisation written several ways and which are different
  organisations, and records how they are related (renamed, succeeded by, merged into, part of, published with).
- `BUILT` An AI model can propose this sorting with its reasons, and a second model checks the first; the page shows
  where they disagree. The person decides. Each request costs a small fee.
- `BUILT` A group can be asked for by any word, and an abbreviation brought into the group of its full name.
- `BUILT` The same organisation named as the *subject* of a record is included.
- `BUILT` The automatic matching then respects all of this: names said to be different are never merged, names said
  to be the same end on one entity.
- `BUILT` On a group's page a person sees what their sorting will do to the names (which are decided, moved or
  merged) and carries it out with one button. `GAP` Separating two organisations that already share an entity is
  still a command for whoever runs the project.
- `BUILT` A rule can split one name by where the record was published (an auction house's London, New York and
  Paris branches). `GAP` Such a rule is written by hand, not made on the workbench.
- `PART` Organisations only. People and places have no equivalent step.
- `GAP` Text that names two organisations at once ("published for X by Y", "X in association with Y") is kept as one
  thing instead of two organisations and a relation.
- `BUILT` The Families page lists the sorted organisations that still wait for a first decision at the desk, each
  with links to its names there.
- `BUILT` A name waiting at the desk says which group it belongs to, whether the group was sorted, and links to it.
- `BUILT` The groups are listed by what a decision would settle (the records of their names still waiting or
  with nothing found), and a line is drawn where a group settles less than about ten desk cards would: below it
  the desk does as well. The front page says how many groups are above the line. `PART` "Ten cards" is an estimate,
  not measured.

## 5. Automatic matching

- `BUILT` Each piece of text is parsed (names, dates, qualifiers), candidates are found in the authority files and
  scored, and it is either matched, sent to a person, or given a placeholder entity so that nothing is dropped.
- `BUILT` A match needs independent sources to agree, or one exact match with supporting evidence (dates, a work
  cited in the authority record that the library holds). Every decision stores its reasons.
- `BUILT` An identifier the source record carries is followed first, then checked: the name and dates of the
  record it points to must fit (life dates more than ten years apart send it to a person), and the identifier's
  links to other authorities are followed so the entity gains those identifiers too.
- `BUILT` A date that is not an authority record's own (an undated Library of Congress heading is given the
  dates of the one Wikidata item that names it) can stop a match but cannot, alone, make the tool create a new
  entity beside that record: a person looks, and is shown where the date came from.
- `PART` A waiting name can be decided as the one a library's record of its own book names, record by record, when
  the name agrees by a forename in full, the title is distinctive and the heading is cited or dated. What it decides
  is listed among the checks to be read, and each can be taken back. Off unless the project's rules name fields for
  it; that library is sometimes wrong (about one in forty in a read sample), and the setting is not yet on a
  workbench page.
- `PART` Two rules for a publisher that waits with exactly one body among its candidates: the body is taken where
  its heading names the place the records were published at (in a read sample of 40, none plainly wrong), or where
  it is written as a firm and stands beside people of the name, for names of two words or more (4 wrong and 5 that
  could not be told in 40, read before the limit of two words). A command lists what they would decide and changes
  nothing; applied, each decision carries its reason and the whole set can be taken back. `GAP` They are run by a
  command over names already waiting, not yet in the first matching of a new project nor from a workbench page.
- `GAP` A report of the source's own identifiers that turned out wrong or out of date, to send back to the
  cataloguers.
- `BUILT` A whole run can be previewed without changing anything, taken back, or re-judged later when the rules
  improve.
- `PART` Run from the terminal. `GAP` Running it from the workbench with progress and history (section 11:
  the long steps are becoming jobs of a back end, which a page can then ask for and follow).

## 6. A person settles the rest (the workbench "desk")

- `BUILT` One piece of text at a time: its records, the candidates, and why each was or was not taken. The person
  says "same as this", "a real thing no authority knows", "set aside", or "always this, in this field".
- `BUILT` Pages for entities and their spellings, merging duplicates, searching, entering something by hand, and
  checks that list likely mistakes (duplicates, places, authors whose cited works the library holds, identifiers
  joined to a person by a name alone).
- `BUILT` A check of places the rules matched outside the project's home country on a bare name, where a place of
  that name is at home ("Boston" given to Massachusetts in a British library's catalogue). Some are right and some
  are not: each row is confirmed, or said to be the one at home, in one press, or left with a note where the
  records do not say which (kept below the list, and put back from there). It lists nothing until the
  project says where home is: at the build (`--home`), or on the workbench's Settings page.
- `BUILT` A check of authors who had died before the book: a person the rules matched, on a name in a field that
  says who made the item, who had died before the item's date by a source's own word, where the Library of
  Congress has another person of the name alive and adult then. About eight rows in nine are right (a reprint,
  letters, a catalogue of an artist's work), which the page says first; nothing is chosen for the reader. By
  record: each is confirmed, given to the other person, or left with a note where the records do not say which,
  and each answer can be taken back. `GAP` The rule itself (never match past a death date where a living namesake
  fits) is for the next round of matching.
- `BUILT` Where a place that says too little has several gazetteer places of its name, the one that Wikidata joins
  to an identifier the entity already has is offered, with why; each offered place with coordinates has a link to a
  map.
- `BUILT` A list, among the checks, of every name joined to the heading that a library's record of its own book
  names, whether a rule or a person joined it, saying which rest on that library's word alone, with a take-back on
  each row: the place to catch the few where the library named the wrong person. `BUILT` One narrow question of each
  ("does this work fit the heading's other works?") can be taken out as a file for an AI helper of the user's own and
  the answers brought back: each is shown on its row, what is said not to fit is listed first, nothing is changed.
  `GAP` The same asked by the back end's own helper at a press.
- `BUILT` Several people can work on one project with different roles; every decision records who made it.
- `BUILT` The desk can be walked in order of records: the waiting names in two records or more, those of most
  records first, so that a decision settles the most.
- `BUILT` Where a name's records divide by date (a publisher's initials that mean one body to a year and its successor
  after), the records before or from a year are ticked together and decided as one.
- `BUILT` The desk's card (settled 2026-12-20 after comparison runs with a simulated tired user): each candidate with
  the records it would be joined to and what its heading was made from; a candidate is put first only where its own
  sources name a book of these records, and the card says so, or says that the order means nothing. What a library's
  record of the work names is shown as a claim, never as the card's choice. In a test on 50 unseen names a tired user
  still decided about one card in eight wrongly, mostly where the right person was not among the candidates.
- `BUILT` The card's search, for a name that is none of the candidates: what the project already has comes first
  and is marked as such (also where only an authority's record gives the name searched, as a society's initials);
  a surname and initials finds the people of that surname whose forenames begin so; and each person found says
  what their years make of the records' dates, those who could have made the records first. It orders and says;
  it chooses nothing. `GAP` A card whose name is a surname and initials is not searched this way unasked.
- `BUILT` A name can be said to be no name at all, with which of three it is: nothing is known ("s.n."), a
  cataloguer's convention that names nobody ("printed for the author"), or a slip in the record, which goes to the
  cataloguers. The first two can be added to the project's own list, which the rules read at the next matching.
- `BUILT` A name set aside with a question leaves the desk's lists and counts until it is answered, and is counted
  apart on the front page; one skipped with no reason comes round again.
- `PART` An AI helper can be asked about a single card (by the back end, or by a file of answers sent in); it
  decides nothing. Its button is not yet placed on the card for everyone, and asking in batches is not built.
- `PART` A view of progress on the project's front page: every name as matched by the rules, decided by people, nothing
  found, or waiting; records fully identified; the ways in to the open work (families, the desk, the checks) with what
  waits at each; who decided how much, by day. Not yet: progress over time, or what one person's work changed in the output.

## 7. Keep what people decided

- `BUILT` Human decisions can be exported from one project and replayed into another or into a rebuilt one. A carried
  decision with no identifier never replaces an entity of the same name that has identifiers: it is listed instead.
- `BUILT` Entities keep the web addresses already published for them in an earlier output.
- `BUILT` The sorting of organisations (step 4) carries to another project of the same library.

## 8. Produce Linked Art

- `BUILT` A library that writes valid Linked Art for every class in the model, and parsers for dates and names.
- **The rule for the output:** nothing in a source record is lost by accident, and what the tool has learned
  is added (identifiers, relations, facts from the authorities, decisions made at the desk). What is left out
  is left out by a person's decision, seen and counted, and may differ by what the output is for: shelving and
  accession details may be wanted in a full output and not in one made for discovery.
- `PART` A project's **output profile**: a table with a row for every field of the export (and every code
  inside a coded field, such as a note type), saying what the field becomes in the Linked Art, whether on the
  work or on the copy, or that it is left out and why; and which records are left out whole. It is drafted
  from the export when the project is built (2026-12-23), and a person fills it in. It is kept in the store
  with the project's other rules. The workbench page "What each field becomes" shows it as a table, the
  undecided rows first, each with a choice: a title, a note or number of a named kind, a matched name, or
  left out with the reason; or where it is kept, the collection or series it belongs to, its language, what it
  is made of, how it was made, a web address of its picture or page. Rows that need a table of kinds of thing or
  a second field are shown there and are still changed in the profile's file, put in and taken out by a command (terminal). For a MARC export the rows are tags and their subfields, and what MARC
  itself settles is filled in at the draft (title, publication, notes, and the fields the matching reads as
  names), leaving a library's own fields for a person. A field whose values are of several kinds (a class
  mark, a size, a housekeeping word) has a row for each kind. Two fields can be written as one (a series and
  its number). For a source read as a person confirmed (delimited text, other XML) the draft has what the reading
  settles: the number, title and date, each field of names as its matched names, a note as a note, and a place
  for each kind of name by what the person said its names are to a record; so its records are written without
  the table being opened, at addresses of the source's own, and whenever the project's output is written. A
  record that is an image is written as one object (number, title, notes; its date and makers on its production,
  with where it was made) that shows a visual work, which represents who and what is shown and is about what it
  is about; another object the same with no visual work. A field that holds the number of another record of the
  project (a library's record, a description of an archive, a row of another file) is written as a link between
  the two documents; a number no record has is kept as a note and counted. What else the reading said is written
  where linked.art's examples put it: another number as an identifier called what its field is called; of an
  image or another object, what it is made of, the technique of its production, its current location (a place
  written beside it), the set it is a member of; of a text, its language, the series it is part of, a copy at the
  place it is kept; and a web page about it, a IIIF manifest, an image file or a IIIF image service, said of the
  object (of a text, of each copy), a value that is no web address being kept as a note. No address is asked for. The Output page says of each such
  source that it is written too, and counts its undecided fields by its name.
- `PART` Turning each source record into Linked Art by that profile: the export is read again and each record
  written as a work and a copy for each place it is kept, one file each. A copy that is read online is a
  digital object with the address it is read at; a series is a text of its own that its works are parts of;
  pages and size are said of the copy. Every name in it is replaced by the
  entity it was decided to be, which carries the authority identifiers. Each run counts what it did not
  place: fields nobody has decided, codes missing from a table, names with no entity. Started from the
  workbench's Output page ("Write the output", 2026-12-23: a new folder named by date and time, the job's
  progress shown, then the folder), where the build left the export in the back end's folder of exports;
  or from a terminal. A copy is
  placed in the room it is kept in, from a table of the library's places in the profile. Works for an XML
  export and for MARC; tried on two collections. A role that is not a part in making the work is written
  where it belongs: a printer or binder on each copy's production, a former owner or donor as a provenance
  statement on each copy, a bookseller as a part of the publishing, a person written to as a subject. Not yet
  written: a sale as an event with its sellers and date.
- `PART` Writing the entities themselves (people, organisations, places, subjects): one Linked Art document
  each, with every name it was found under, its dates, and every identifier decided for it. A place also
  carries its coordinates, its kind and the place it lies within, from the Getty's place names. A subdivided
  subject heading ("Arts, Modern--20th century--Scotland") points at each of its parts, each an entity in its
  own right, so a query for the place or the period reaches the heading. An entity still waiting for a
  person's decision says so in a short note, with how many candidates were found, so that no identifier is
  not read as nothing known; the note can be switched off for a run. A run writes every entity of the
  project, or only those its records name (for an output made for discovery). Terminal. Not yet in the
  documents: who or what made each decision, and anything learned at the desk beyond the match itself.
  (The relations of an organisation whose name is decided record by record are said on the entity most of
  its records were given.)
- `PART` The shape of a project's addresses is a setting in its rules: the usual one puts the kind of thing
  in the address (`person/...`, `group/...`), which misleads when an entity later turns out to be of another
  kind; a project can choose a shape with no kind in it (`entity/...`). It is read when an entity is first
  given its address, so it is a choice for a project's start; entities a project already has are not
  re-addressed. Set in the rules file (terminal); no page for it. Tried on a small collection: every entity
  under one path.
- `BUILT` **Looking through what was written**, in the workbench (the page "Output", 2026-12-21): the project's
  written outputs; one of them by kind, by label, and from the sets at its top; each document as a reading
  (names, statements with their sources, what it leads to) or as its JSON with every address a link (one of
  the project's to its page here, any other out); what it is in, as a trail to the top; and WHAT POINTS AT IT,
  in groups and in order (a set's members, the records about a person, the firm that followed a firm). The back
  end answers from an index of the links between a folder's documents, made when the output is written
  (`Align index-output` for a folder written in a terminal). Links that lead to no document are counted.
  A place's document opens on a map, and "Pull in what this links to" lists everything a document points at,
  one step out, each said in a few lines (from the output, or from the authority files the workbench holds).
  The first form of this was a program of its own in a terminal (`tools/Browse`), which still runs.
- `GAP` Subject headings read more closely: what each part is to the heading (topic, place, period, form of
  the work), a place written as "Scotland--Shetland" as one place within another, and headings the rules
  divide badly given to the AI helper beside the Library of Congress's own breakdown of its headings.
- `PART` Writing the relations between organisations that a person kept on the Families page. A branch is
  written as a member of the larger body; a body that followed another has its founding caused by the
  other's end; a joint venture's founding points at its partners. Every kept relation is also said in words
  in a note on the organisation, with its date and who said it (a person, or the AI helper unchecked), because
  Linked Art has no shape for a takeover or a merger into an existing body and no place for the date of a
  change of name. Only where both ends are entities of the project is the link itself written. Co-publishing
  belongs on the records and is not written yet.
- `PART` A run to look and a run to keep. Any run can be made just to see what comes out, of a part or of
  the whole. A whole run can be **kept as a version**: a file with a mark for every document. Two kept
  versions are compared: what was added, what is gone (and, from the store, which of those were merged into
  another), what changed, and which entities gained their first identifier. Terminal. Not yet: a change log
  in a form a harvester follows, and showing what changed inside a document.
- `PART` What is said of an entity in plain words, fit to print as it stands on a public page, with its source kept
  beside it as a note on the statement and not inside it: what the archive's own authority file says of a person
  ("English painter"), and how bodies followed one another. Not worded as alignment work. What an authority the
  entity is identified with says (a biography in Wikidata, a picture) is NOT copied: the document links there and a
  page fetches it when it draws. Both AI helpers are now asked for such a sentence apart from their reasons (the
  desk's about who a name is, the families' about each connection); it is written out only where a person took the
  answer, marked as a helper's and unchecked. No stored answer has one yet.
- `BUILT` Where a catalogue used a book's ISBN as its record number, the output says it is an ISBN too: only where
  the number passes the ISBN check digit, and only where the project's profile says the catalogue did so. Each run
  counts those written, those already stated, and those that fail the check.
- `PART` Descriptions a project does not publish (a draft, one not open, a class of records) are left out of the
  archive's output by rules kept with the project, with whatever sits under them, counted by reason at every run. For an archive read as EAD they are set on the archive's page of "What each field becomes": a rule is tried first (how many it leaves out, how many more beneath those, the list), then saved, and removed to take it back; the counts are the writer's own code. For the first archive system they are set from a terminal (`Align archive-leave-out`) and only listed on the page.
- `PART` An archive's descriptions as Linked Art (one archive system so far; written with the records when the
  output job is given the archive's export, or alone from a terminal): every level above an item
  is a set, an item is an object, each a member of the level above. Names decided in the tool are what a level is
  about. An item whose own description is scant carries a note of the names given at the nearest level above; it
  claims nothing itself. An address in a description that looks one of the project's library records up by its
  number becomes a link between the two documents; any other address is a web page about it. Each has a value
  that sorts it among its fellows. The run says what it placed, left out, and could not place. Not yet: pictures,
  the collection's creator, the archive as one set of all its collections.
- `BUILT` Checking the output against Linked Art's own schemas: every document of an output folder, with a count
  by type and the kinds of failure. Terminal. It can be checked against the schemas as published, or against a
  **local schema**: the published one with a short list of changes of our own, each with its reason
  (`schemas/linked-art/local/changes.json`), for shapes the tool writes that the published schema refuses. Two so
  far: one organisation following another (the successor's founding caused by the other's end), and a period said
  to be the same as a period in an authority file.

## 9. Publish and use

- `GAP` Serving the output at stable web addresses.
- `GAP` Use of the output. It is fully aligned Linked Art in its own right, for an institution's own projects
  and discovery tools as much as for anyone else's: loaded into a query engine for SPARQL, or harvested by an
  aggregator such as LUX. What one consumer wants (a packaging, a few adjustments) is a delivery setting on top
  of the same output, not a different output.
- `GAP` The kind of question the work is for ("everything sold by one auction house, under all its names, over two
  centuries") cannot yet be asked of the output.

## 10. Keep it going

- `GAP` The routine for a newer export: gather, match only what is new, settle the remainder, write only what
  changed. The parts exist; they have not been run together as one act.
- `PART` The workbench is deployed on one server for one library. No second library has been set up.

## 11. Other programs: the back end and its API

The tool is being split into two programs: a **back end** that holds the database and does the long work, and
front ends that call it. The workbench is to be one front end, small enough for a cheap server; anything it can
do, another application will be able to do through the same API. The API has its own documentation site
(`api-docs/`), changed in the same commit as what it describes.

- `BUILT` The back end as a program of its own, with an API under `/v1`: what it is doing now, the projects a
  person may see, and JOBS. A job is long work asked for, taken in turn by one runner, and followed by the lines
  it says; it can be listed and stopped, and is kept in the database, so it survives a restart. A calling
  application has a key of its own and says which person it acts for; what that person may do is their role in
  the project, checked by the back end.
- `PART` Kinds of job: loading an authority file (section 0), reading an export into a project (section 3),
  matching a project's names (section 5), building a whole project in one act (collect, the families, the
  matching, the checks: it stops after the collect for a person when nothing has yet been said of the families),
  and writing its output (section 8), with a version kept when asked. Not yet a job: one library's own formats
  of export.
- `BUILT` Projects through the API: making one (from no rules, the MARC rules, or the first library's), its
  figures and what waits for a person, its rules read and saved, its members and their roles, its runs, and what
  people have lately changed. To a person with no part in a project it is not there at all.
- `BUILT` A project's entities through the API: listed a page at a time, narrowed by status and class, counted,
  and found by name; and one search of its strings, entities and records together.
- `BUILT` One entity through the API: everything known of it in one answer (its strings and the records they were
  seen in, its identifiers in their sets, what waits under its name, the checks it is on, what its sources said,
  its history), a search of the authority files by name, and each thing a person may do to it by hand (label,
  class, a name set aside, identifiers added and removed, confirm, note, strings taken off or decided as it,
  merge, pull from the sources, a report dealt with).
- `BUILT` Someone named in a role ("Constable, John (artist)") is written as a maker of the work or as what the
  work is about: by the output profile's table of roles, and by a rule the profile can turn on for a role, that
  one whom the record's own subject headings also name is its subject. Each run counts what the rule decided.
  `GAP` the exception for one entity is a line of the profile file; no page sets it or turns the rule on.
- `BUILT` An entity's page has one dated link to its document in the newest written output, and says when the
  entity has changed since that writing.
- `BUILT` An entity's page shows what its identifiers link to at one step (occupation, where born and died, what
  it is part of, and so on), read from the Wikidata statements the workbench already holds; a value that is an
  entity of the project links to it. A place can be opened on a map. Both show a wrong identifier sooner.
- `BUILT` The families of names through the API: the families listed, one read whole (its names thing by thing,
  what was said, the relations, the AI helper's answer and whether two models agree), what a person says of it
  kept in the project's rules, and the AI helper asked. The helper is now asked by the back end, with a key of the
  back end's own.
- `BUILT` The checks through the API: how much each holds, each check's list, the screen that decides
  one place string by string, and everything a person does to a row.
- `BUILT` The other lists through the API: what the desk set aside, the spellings of one thing and the act that
  says several strings are one, what people decided by hand beside what the rules alone would do now, the findings
  for the cataloguers (marked, taken to send, a joined name taken back), and the overrides as a file.
- `BUILT` Help with a waiting card from an AI helper, which decides nothing: its answer (which candidate, or none,
  with reasons, and what it recalled apart from what the card shows) is kept and shown on the card, and marks the
  candidate it points to. Two routes: a paid call for one card (an operator's), or a list's questions taken away as
  a file and the answers brought back. `GAP`: not yet measured against cards a person has decided; no spending
  ceiling; no "do this for me"; no teaching manner.
- `BUILT` Lists of the desk for what a library's record of the work names: the waiting strings for which a work of
  theirs names someone who may be the person, in five parts by where that one stands on the card (the first
  candidate; one of several level at the top; lower; not on the card; several). `Align works-report` counts them.
  `GAP`: no rule accepts on this evidence (too few decided cases to judge by); only the Library of Congress is asked,
  and only for the fields someone has run the lookup over.
- `BUILT` Lists of the desk for names the project already has: the waiting strings whose name is also that of exactly
  one entity with an identifier, in four parts by how sure the name is (dates agree; no other candidate; one or two
  others; several). Those whose dates disagree are left out. `GAP`: a name written in the other order ("Brian
  Sewell" for "Sewell, Brian") is not met.
- `BUILT` The review desk through the API: the card (one string with its records, its candidates and everything the
  desk knows that bears on deciding it) is made by the back end, and every act on a string (accept, same as,
  together, local authority, each record its own, not a name, the ways out, skip, undo) is done by it, which says
  what was done and where the desk goes next.
- `BUILT` Comparing and merging through the API: several entities side by side with what tells them apart (where a
  place lies, what stands on each, what each identifier is), one suggested to keep, and the two answers: merged
  into one, with identifiers left out where they describe something else, or noted as two things.
- `BUILT` What runs beside what, kept by the back end: an authority load runs alone; the jobs of one project run
  one at a time unless they only read; jobs of different projects run together, up to a set number. A job is never
  refused for this: it waits.
- `BUILT` Progress and estimates for every job: which step it is in and which of how many; the step's count and
  rate, read from what the step already reports; when the step and the job are expected to end, from that rate
  where the step has a total and from how long the last jobs like it took. Where nothing supports an estimate
  (a first load of a file), none is given. How long each step took is kept.
- `BUILT` Following a job from the terminal (`Align job ask ... --follow`).
- `BUILT` The API describes itself (OpenAPI), and a test fails when the copy kept with the documentation falls
  behind the code.
- `PART` The documentation site: concepts, guides and reference written for everything above, and built into
  pages to read on one's own machine. Not yet published anywhere.
- `PART` "In maintenance" while an authority file loads: the back end says so, with what is loading and since when,
  and everything asked for meanwhile waits. Every workbench page shows it. A change to an entity by hand is
  refused meanwhile, in words. A merge is refused likewise. What is said of a family, and what is decided at a check, likewise, and every act at the review desk.
  A terminal command run directly beside a load is not seen by the back end: there the rule is still kept by hand.
- `BUILT` The workbench calling the back end for everything it shows and does. Moved: the list of projects and making one, a project's overview
  (figures, queue, rules, recent changes, runs), its members, its entities, its search, an entity's own
  page with everything it does, comparing and merging, the families, the checks, the other lists (set aside, variants, by hand, for the cataloguers), and the review desk. The back end must be
  running; when it is not, every page says so.
- `BUILT` Two programs: the workbench is a front end only, with no database, none of the matching code and no key
  to a model. It needs the back end's address and a key, and can run on a small server apart from the data. How to
  set the two up is written in the API documentation ("Run the back end"). `GAP`: it has not yet been run on two
  machines; both have only been run on one.
- `PART` Fetching the written output through the API: one document at a time, with what points at it (the "Output" requests); not yet a whole output as a file to take away.

## Where it stands

**Strong today:** everything between "the text is gathered" and "every piece of text has a decision with its
reasons", including the organisation families, the automatic matching, and the pages people use to settle the rest.

**The largest gaps:**

1. Sections 8 and 9. The output is written for two collections, and kept in versions; it is not yet served,
   and nothing uses it.
2. Starting a second library at a web page: reading an unfamiliar export and the rules for MARC are built, but
   only as terminal commands.
3. Running the terminal steps from the workbench (section 11 is the way there).
4. The routine for a newer export.
