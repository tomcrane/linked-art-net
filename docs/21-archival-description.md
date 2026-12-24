# Names recognised in archival description

To design with the owner. Nothing here is built. Moved out of the plan on 2026-12-22; the text is as it stood there.

- **Names recognised in bare archival description** (the owner, 2026-12-22: "entity recognition in bare archival
description will be really important. And eventually, entity recognition in OCR/HTR text"). An archive's
description is mostly prose: in pmc's archive no node has a subject heading and under a third of the lowest
levels carry a name, yet the scope notes are full of people, bodies and places. TO DESIGN, with him, before any
building: where recognition runs (here, as a kind of collecting, so that what it finds comes to the desk like any
other string and is aligned by the same rules); how a recognised name is kept apart from a catalogued one (it
is a reading of prose, with its place in the text and who or what read it; false authority is the risk:
[help without false authority]); what the output says of it; and the error rate over a read sample before
anything is offered. Full text from OCR or handwriting recognition is the same question at a much larger size
and worse quality, later.
HIS VIEW (2026-12-22): unlike AI reading every MARC record, this is reasonable to do with "informed AI
processes, especially if it can be offloaded to users' own subscriptions", because there is not as much text,
and AI "can build a reasonable linked art representation of what an entity is actually doing in the archive"
(the ROLE, not only the name: who wrote, who received, who is written about). SIZE, from pmc's output: 9,103
archive nodes, 6.7 million characters of description (one access statement repeated on every node to leave
out), so of the order of two million tokens to read once: tens of dollars at the helpers' prices, an ESTIMATE
of mine, not a measured run. TO SETTLE in the design: a node is read with its ancestors' titles and the
project's own people as candidates; "the user's own subscription" means either their own key in the back end
(as the helpers work today) or THEIR OWN AGENT driving the back end's API (read a node, post a reading), which
wants the API to carry it and the terms of such use checked, not assumed.
A THIRD WAY, his (2026-12-22), and the one to design first: the mechanism the bench already has for reading an
export, "download a prompt to run", grown up: "download a zip file that Claude will turn into a project", worked
over perhaps several sessions on the user's own subscription, "and then they upload the eventual results". For a
more specialist user. He wants to try it himself on Wellcome within a few sessions of his own subscription.
WHAT THE PACKAGE WOULD HOLD (my sketch, to discuss): the instructions; the nodes in numbered batches, each with
its ancestors' titles; the project's own people, bodies and places as candidates; the form an answer takes
(the name as written, where in the text, what it is doing there, which candidate if any, how sure); a checker
the user's session runs on its own output; and a ledger of batches done, so a session picks up where the last
stopped. WHAT COMES BACK is a file of readings, uploaded like any other source: checked, shown as a dry run with
a readable list, taken back whole if wrong, and coming to the desk as readings of prose, not as catalogued
names. FIRST MEASURE before promising anything: one whole archive of about 9,000 nodes, counted in sessions and
in errors over a read sample.

WHAT THE READING COULD SAY, BEYOND NAMES (the owner, 2026-12-24; for the longer term, nothing to build now). If a
frontier model reads an archive's description to find the people, bodies and places in it, "that process can
also track what is actually being said and generate more linked data". Some is already in the Linked Art model:
provenance that can be drawn out of the text, and some "influenced by". There is "potentially more rich
information", "particularly in webs of correspondence, in the development of ideas, and more", for an
application that reads the output; he does not know whether ontologies exist for it, nor how much Linked Art
covers. His example: IIIF's longstanding flagship case is bringing together both sides of a correspondence held
in different archives; IIIF gives the visual means "once you have worked out the boundaries", and this reading
could work out much more, "especially if it's also reading the letters". Prior art he names: Mapping the
Republic of Letters (republicofletters.net), which had neither modern models nor a Linked Art model to meet.
TO FIND OUT before any design (mine, from memory, each to be checked): what Linked Art can already say of a
letter (a text made by one person; an addressee has no pattern of its own that I know of), of an event several
people took part in, and of one thing influencing another; what the wider CIDOC CRM family adds (an extension
for argument and belief; one for social relations); what the letters community exchanges (the TEI's
correspondence description and its interchange format; Early Modern Letters Online); and how a statement drawn
from prose says WHO OR WHAT READ IT and from which words, so that it never passes for a cataloguer's
(help without false authority). Reading EAD for names this way is also deferred by his word of the same day:
the bench first learns to read EAD's own fields.
