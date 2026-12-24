# 8. The archive: a second source

The library is one of the institution's three catalogues. This step adds the second, the papers of Adelaide
Wynter, to the project you have been working in. It shows what a project made from more than one source is for:
the people you have already met are met again.

You need the archive's file: [archive.ead.xml](../archive.ead.xml). It is the list a project archivist made in
2003, as an archive's system exports it, in a format called EAD.

## What an archive's list is

Open the file in a browser or a text editor and read the first screen. It is not a list of books.

- It is ONE collection, described from the top down: the collection, six series within it, files within a
  series, and for the letter books the single letters. Each of those is a description, and each has a reference:
  `WYN`, `WYN/1`, `WYN/1/3`, `WYN/1/3/1`.
- A description says what its level holds, in prose. Names are in the prose, and a few are picked out as index
  terms.
- A name is given ONCE, at the level it belongs to. The series of letter books names Gertrude Jekyll; the
  thirteen letters to her below it are titled "To Miss Jekyll" and name nobody.

## Add it

OPEN the project's front page, **Project settings**, then **The files the project is read from**. The table
shows the one source the project has, `library`. Beneath it is the form **Add a file**.

DO:

1. Choose the file. The form sees that it is an archive's and chooses "a source the project does not have yet",
   named `archive`. Leave that as it is.
2. Press **Add to the project**.

NOTICE on the build's page: 126 records are new to the project, and some dozens of names. Nothing is matched
yet, and nothing you decided is touched.

3. Press **Match the new names**.

THEN IT SHOULD BE TRUE that most of the new names were matched, a few wait at the desk, and a dozen or so were
kept as the project's own. Project settings now shows two sources.

![The project's two sources: the archive with 126 records and the library with 600](img/08-two-sources.png)

## The same people, met again

OPEN **Entities** and find Adelaide Wynter.

NOTICE that the archive's "Wynter, Adelaide, 1862-1921, garden designer" has joined the entity the library's
forms of her name made. Nobody decided that: the name and the dates were enough. The same is true of the two
Josiah Thackwrays, the firm under each of its names, and the Institute under both of its own.

![Adelaide Wynter's entity: the archive's form of her name beside the library's](img/08-wynter.png)

If you gave one of those an authority record or made two of them one in the earlier steps, the archive's name
has that decision too. Work done once is done for every source.

## What to look at closely

- **A number given with a name.** The archivist looked up Mrs. Earle and wrote the authority's number beside her
  name. The workbench takes such a number at its word. Now find "Veitch, Exeter". It has a number too. Open the
  record the number leads to and read its name. The history tells you there were two Veitch nurseries.
- **A name that matched exactly.** Find "Herapath family". An authority file has a Herapath family, and the
  workbench took it. Ask what the papers know of the Misses Herapath of Marrowfield, and whether anything says
  they are that family.
- **A name that found nothing.** Thomas Mawson, Harold Peto and Ellen Willmott are well known, and nothing was
  found for them. Look at how the archivist wrote each name, then search for them from their cards.
- **Names nobody tagged.** Search for the record `WYN/2/1` and read its description. Edwin Lutyens is an index
  term there. Harold Fenn is named in the prose and is not. The workbench reads the names a description marks,
  and no others.

## A file that is closed

Search for `WYN/6/2`. Its description says it is closed until 2054. A closed file should not be published.

OPEN **Output**, then **what each field becomes**, and choose the profile `archive`. An archive has no table of
fields. What you decide here is which descriptions are not written.

DO:

1. Under **Add a rule**, choose the field "Conditions governing access (accessrestrict)", the test "starts with",
   and the value `Closed`. Give the reason: `closed to readers`.
2. Press **Show what this would leave out**. Nothing is saved yet.

NOTICE the list: one description, `WYN/6/2`, with the words the rule held for. Had the file held items, they
would be listed too, as going with it.

![The rule tried: one description would be left out, the closed file](img/08-left-out.png)

3. Press **Save this rule**.

THEN IT SHOULD BE TRUE that the rule is listed with what it leaves out, and that the Output page says the
project's rules leave one description out. Writing the output again leaves the file out, and the report of the
writing counts it under your reason. **Remove this rule** takes it back.

## The answers

[archive-key.json](../archive-key.json) has a line for every name the file marks, under the reference of the
description that has it.

## More of a source you already have

The same form adds MORE of a catalogue the project has, when records arrive later.

- More of a source is read TOGETHER with its earlier files, as one catalogue. Where a record's number is in two
  files, the first one read stands and the others are passed over and counted. A record that was corrected and
  exported again under its old number is therefore NOT taken: adding is not replacing.
- A file joins a source only where it is of the same make: MARC with MARC, an archive's list with an archive's.
- If no new names came ("there is nothing new to match"), the new records are already linked through the
  decisions you made before they arrived.
- The page does not list the new records one by one; find one by searching for its title or number.

## The output

Write the output again (step 7). It now holds the archive too.

- Every level is a **set** that is part of the level above it: the collection, a series, a file. A single letter
  is an **object**.
- A description's prose is there as notes under the archive's own headings, and its date as a span of time.
- Adelaide Wynter is who created the collection. The names a description marks are what it is about.
- OPEN the letter `WYN/1/3/1` in the output. It points at the library's record of the book she annotated: the
  two catalogues are joined at that book.
- A letter that names nobody carries a note of the names given at the nearest level above that has any, and
  says that is where they are from. Nothing is claimed of the letter itself.
