# The training catalogue

The records of **The Example Library and Archive**, a made-up institution ([its history](history.md)), for learning
the alignment workbench on a catalogue that belongs to nobody. The design is [docs/20](../docs/20-training-project.md).

| File | What it is |
|---|---|
| `history.md` | The institution's invented history: the introduction a learner reads first. |
| `sources/people.tsv` | Real people of gardens and architecture: the headings an ordinary record is made of. |
| `sources/names.tsv` | Real bodies and subject headings. |
| `sources/publishers.tsv` | Real publishers, with the name an imprint gives, a town and years. |
| `lessons.json` | The planted records, written by hand: each shows one kind of decision, with the answer for every name. |
| `houses.json` | The planted HOUSES, written by hand: a publisher, firm, society or museum under every name it was written by, each name said to be the same thing, a part of it, or another thing apart, with the reason. The generator puts each name in as many records as its line says (numbered `ELA-H`). It is the key to the Families page. |
| `archive.json` | The ARCHIVE, written by hand: the papers of Adelaide Wynter as a collection, its series, files and items, with the answer for every name a description tags. |
| `photographs.json` | The PHOTOGRAPHS, written by hand: a photographer's index cards as rows, with the answer for every name in a column of names. |
| `library.marcxml` | MADE: the library's catalogue. |
| `key.json` | MADE: the answer key, a line for every name in every record. |
| `archive.ead.xml` | MADE: the archive's descriptions as EAD 2002, the file an archive's system exports. |
| `archive-key.json` | MADE: the archive's answer key, a line for every name the file tags, under the reference of its description. |
| `photographs.csv` | MADE: the photographs as the spreadsheet volunteers kept, saved as CSV with their own column names. |
| `photographs-key.json` | MADE: the photographs' answer key, a line for every name in the photographer, place and people columns, under the photograph's number. |

The made files come from the others by `Align make-training --folder training` (the same seed makes the same
files); they are kept here so that a learner needs no tool to get them. A workbench carries them too: its Help
has the guide (`guide/`) as pages at `/help/training`, with the made files as downloads, built in
from this folder, so a learner needs no copy of this repository either. Change a source or a lesson, make them again,
and commit them.

## Credit

- **The ordinary records are invented.** Every title, every imprint and every pairing of a person with a book in
  the records numbered `ELA` and five digits was made up for this project (December 2026). No such books exist,
  and nothing there says a real person wrote or published anything.
- **The planted houses** (`houses.json`): the real ones (Longman's imprints, the two horticultural societies' names, the
  architects' institutes, the Veitch nurseries, the South Kensington museums) are named as the Library of Congress
  has them where it has them; what the file says of their history (which name followed which, and when, which
  body is a part of which) is from general knowledge (Claude Fable 5.2), approximate, and there for a learner to
  CHECK, not to cite. The Thackwray firm, the Institute and the bodies of Marrowfield are invented.
- **The planted records** (`lessons.json`, numbered `ELA-L`) mix invented books with REAL ones where a lesson
  needs a book a learner can look up (Gertrude Jekyll's *Wood and garden*, Repton's *Observations*). Those titles,
  dates and imprints are from general knowledge (Claude Fable 5.2), abbreviated and misspelt on purpose where the
  lesson is a cataloguer's habit; they are not a bibliography. The institution's own people and bodies in them
  (Thackwray, Wynter, Calloway, the Institute) are invented, as [the history](history.md) says.
- **The archive** (`archive.json`): Adelaide Wynter, her papers, her clients, her pupil and every letter described
  are invented (Claude Fable 5.2, December 2026). The designers, architects, nurseries and societies she is said to
  have written to are real, and NO SUCH LETTERS EXIST: nothing there says a real person received or wrote anything.
  Their identifiers are the ones the sources below give; the places, subjects and genres are records of the Getty
  Thesaurus of Geographic Names and Art & Architecture Thesaurus (ODC-By 1.0, © J. Paul Getty Trust) and the Library
  of Congress Subject Headings, each looked up in this project's store. One identifier is WRONG on purpose (the
  Exeter nursery is given the Chelsea firm's number), as the key says.
- **The photographs** (`photographs.json`): Harold Fenn, his cards and every photograph listed are invented (Claude
  Fable 5.2, December 2026). The gardens other than those of the archive, and the people said to be shown in them, are
  real, and NO SUCH PHOTOGRAPHS EXIST: nothing there says a real person was photographed, or was anywhere on any date.
  The places are records of the Getty Thesaurus of Geographic Names (ODC-By 1.0, © J. Paul Getty Trust), each looked up
  in this project's store.
- **The people** (`sources/people.tsv`): headings and identifiers from the Library of Congress Name Authority File
  (public domain) and the Getty Union List of Artist Names (ODC-By 1.0, © J. Paul Getty Trust), as loaded into this
  project's store in 2026: those ULAN describes as architects, landscape architects or gardeners that the Library
  of Congress also holds with both dates.
- **Bodies and subjects** (`sources/names.tsv`): headings and identifiers from the Library of Congress Name
  Authority File and Subject Headings (public domain), each checked in the store.
- **Publishers** (`sources/publishers.tsv`): the heading and identifier from the Library of Congress Name Authority
  File; the form of the imprint, the town and the years are from general knowledge (Claude Fable 5.2) and are
  approximate: good enough to keep a book of 1831 from a publisher founded in 1949, not a source for either.
