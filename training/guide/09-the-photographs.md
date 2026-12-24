# 9. The photographs: a list nobody wrote a reader for

The third catalogue is not a catalogue at all. Harold Fenn, the chemist at Marrowfield, photographed gardens for
thirty years and kept an index card for each negative. Volunteers copied the cards into a spreadsheet, with the
column names they thought of. This step adds that spreadsheet to the project.

You need the file: [photographs.csv](../photographs.csv).

## What a spreadsheet does not say

Open the file in a spreadsheet program and read the first screen.

- Each row is one photograph. The first row names the columns: `Number`, `Title`, `Photographer`, `Date`,
  `Place`, `People shown`, `Description`, `Negative`, `Archive ref`.
- Nothing in the file says what a column IS. A library's export says "this is an author" in a way every program
  knows, and so does an archive's. Here only the column's name says so, and the volunteers chose the names.
- The names are as Fenn wrote them on his cards, for himself: "Miss Jekyll", "Mr Lutyens", "Pascoe".

So the workbench does not guess. It shows you the columns and asks.

## Add it

OPEN **Project settings**, then **The files the project is read from**, and the form **Add a file**.

DO:

1. Choose the file.
2. Under "The source system the files are of", choose "a source the project does not have yet, named:" and type
   `photographs`.
3. Press **Add to the project**.

The page **How is this file read?** opens. Nothing has been read yet.

NOTICE what the page gives you for each column: how many rows have a value, how many different values, and a few
of the values themselves. Three choices are already made, from the columns' names alone, and the page says they
are a guess.

## Say what a row is

DO: under **What is a row of this file?** choose "an image (a photograph, a print, a drawing)".

The page does not guess this, and it matters. A book is written as a text with its copies. A photograph is
written as one object: its date is when it was taken, and whoever made it is its maker. And a photograph SHOWS
things, which a column of names can then say.

## Say what each column is

DO, in the column **What it is**:

- `Number`: the record's number. `Title`: its title. `Date`: its date. Check the three guesses against the
  samples and leave them.
- `Photographer`: a person. Leave "names as spoken (forename first)": Fenn did not write "Fenn, Harold". Then say
  what the person is to the photograph: "made it".
- `Place`: a place, and "is shown in it". A house or a garden is given as a place.
- `People shown`: a person. Look at its samples: "Miss Wynter; Mrs Prowse" is two people in one cell. The page has
  seen the semicolons too ("may divide a list: ; in 7"). Choose "several, divided by ;", and "is shown in it".
- `Description`: a note.
- `Archive ref`: the number of another record in this project.
- `Negative`: leave as not read.

![What a row is, and what each column is, with samples from the file](img/09-how-read.png)

Each column of names has to say what its names are to the record, and the page will not go on until it does.
Say "made it" of the people shown and Mrs Prowse would be written as having taken her own photograph.
"Is shown in it" and "is what it is about" are different things: a portrait shows its sitter; a cartoon may be
about a man it does not show. These photographs only show.

## See what it would give, before anything is saved

DO: press **Show what this reading gives**.

![What the reading would give: the counts, the names by what they are to a record, and the numbers of other records](img/09-dry-run.png)

NOTICE:

- All 149 rows would be read, no number is missing and none is used twice. One date holds no year ("n.d.").
- 4 different people made the photographs, 25 are shown in them, and 29 places are shown.
- `Archive ref` holds one number, WYN/5/1, in twelve rows, and it IS the number of a record the project holds.
- The first twenty records are listed as they would be read, each name on a line of its own. Read down them.
  FENN/0001 has three people, as it should.

Now find FENN/0010 in the list. Its people are "H. Fenn" and "Miss Wynter and Miss Marsh". That second line is
two women read as one name: the volunteer wrote "and" where the others wrote a semicolon. No choice on this page
mends it, because the column has only one separator. It will come to the desk as a name that is nobody, and you
will deal with it there. A dry run is for seeing this BEFORE the names are in the project.

TRY: change `People shown` back to "one name in each" and show the reading again. Look at **The longest names**
at the foot of the result: whole cells with two and three people in them. Change it back.

DO: press **Read the file this way**, and on the build's page, when it has read the file, **Match the new
names**.

THEN IT SHOULD BE TRUE that Project settings shows three sources, and beside `photographs` a link **how it is
read**, which shows the choices you made and lets you change them.

## What the rules could do with a man's own shorthand

The file brought nearly sixty new names. About a third were settled by the rules, about a quarter wait at the desk, and
the rest were kept as the project's own with nothing found. That is a much smaller share than the library's, and
the reason is on the cards.

OPEN **The desk** and choose the people from the photographs.

- **"Sir Edwin Lutyens" was matched. "Mr Lutyens" is not in the file at all**: Fenn wrote him only in his
  descriptions ("Mr Lutyens's steps"), and a description is a note. The workbench reads names only from the
  columns you said hold names.
- **"Miss Jekyll"** has no forename and no dates. No authority file can say which Miss Jekyll. You can: the
  library and the archive already have her, and the photograph is of Munstead Wood. Give the card her entity.
- **"Mr Thackwray"** in 1909 and 1912. The project has two Josiah Thackwrays, and the history says the founder
  died in 1907. The date on the record decides.
- **"Mr Robinson"**, at "Gravetye, East Grinstead". A surname as common as any. The place says which.
- **"Miss Wynter and Miss Marsh"**: the cell from the dry run. It is not one person, so it cannot be given one
  entity; set it aside with a note, and tell whoever keeps the spreadsheet.

## Places by the nearest signpost

OPEN **The desk** again and choose the places.

- **"Otterleigh, nr Taunton"** found nothing, rightly: Otterleigh is the house, and no gazetteer has it. Taunton
  is how you would find it on a map, not where the photograph was taken. Keep the house as the project's own.
- **"Sapperton"** and **"Sherborne"** wait because more than one English village has the name. The people on
  those cards, and where Fenn lived, tell you which.
- **"Dorchester"** was matched to the Dorset town without asking, though Oxfordshire has one too. Open it and
  see what the rules went by. Was that safe?

## The photographs and the archive

Twelve rows have something in `Archive ref`: `WYN/5/1`. Search the project for that reference. It is a file in
Miss Wynter's papers: "Photographs by Harold Fenn". The prints she was sent and the negatives he kept
are the same photographs, in two catalogues, and only this column says so. Because you said what the column is,
the output links each of the twelve to that file.

## The output

OPEN **Output**. The page now says the photographs are written too, each as one object, and names the one
column still undecided (`Negative`). Press **Write the output**, then find FENN/0014, "Otterleigh. The garden
party".

NOTICE: it is an object, made by H. Fenn in June 1911. It shows an image, and the image shows Otterleigh, Mrs
Prowse, Miss Wynter, Col. Fane and the Misses Herapath. Nobody but Fenn made it. Now open FENN/0001 and follow
its related record into the archive.

## Check yourself

[photographs-key.json](../photographs-key.json) has a line for every name in the three columns of names, under
the photograph's number, with the answer and the reason.
