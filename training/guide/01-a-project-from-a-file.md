# 1. A project from a file

A project begins with an export of a catalogue: here, the file `library.marcxml`, 600 records. Nothing you do
changes the file.

## Open

Projects, then **New project**. (If there is no such link, whoever runs your workbench has not let people start
projects: ask them.)

![The New project page, filled in](img/01-new-project.jpg)

## Do

- **Its name, for people**: The Example Library and Archive.
- **A short key**: lower-case letters, digits and hyphens, and it never changes. Use `training-` and your own
  name, so that two learners do not collide: `training-ada`.
- **Where home is**: begin to type `United Kingdom` and choose it from the list. Home is the country most of the
  collection's places are in. It matters in step 5: a book printed in "Richmond" by an English library's reader
  is more likely Richmond in Surrey or Yorkshire than Richmond in Virginia. A name the list does not have is
  refused: the list is the gazetteer's own.
- **The files**: choose `library.marcxml` from your computer, and leave its source system as `library`. (If
  whoever runs the workbench has put the file with the back end for you, the page offers it by name in a list
  above the file chooser: tick it there.) The page takes several files, for a catalogue exported in parts or a
  project with more than one source; this one has a single file.
- The folded line "The address its entities will be published under, and a description" can be left alone.
- Press **Start the project**.

## Notice

The page that follows is **The build**. It reads the export and then STOPS, on purpose, before any name is
matched: "The export is read. The families of names come next." It tells you how many records were read (600)
and how many distinct names were found in them (about 720).

It stops because what you say about families of names is read by the matching that follows. That is step 2.

![The build, stopped for the families](img/01-build-stopped.png)

## Then true

- The project is in your list of projects, and you can open it.
- No name has been matched yet. The front page's figures are empty or waiting.

## If it goes wrong

- "The key is taken": someone has a project of that key. Choose another.
- A refusal of the file: it must be MARC, binary or MARCXML, with at least one readable record.
- To begin again from nothing, ask whoever runs the workbench to remove the project. There is no button for
  that yet.
