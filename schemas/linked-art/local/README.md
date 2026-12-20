# A local schema

`changes.json` lists every place where this toolkit's output departs from the Linked Art 1.0 JSON schemas in
`../1.0`, which are kept as published. The local schema is those files with the listed changes applied as they are
loaded (`SchemaValidation.LoadLocal`); it is not a second copy to keep in step.

Each change names the file and the JSON pointer it replaces, gives the replacement, and says why and where it was
discussed. It is meant to be read by someone who knows the model: a change here is either a fault to raise upstream or
a shape we write that the schema has not caught up with.

To check an output folder: `Align validate-output --folder <folder> [--schema local|1.0]`. To have the local schema as
files (for another validator): add `--write-schema <folder>`.

The identifier base of the local schema (`id` in `changes.json`) is a name, not an address anything is served at.
