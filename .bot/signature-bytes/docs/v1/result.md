# docs v1: signature-bytes, the first piece

A `variable` from outside is never read. Docs: `doc/variables.md`, `Documentation/v0.2/wire-serialization.md`, a line in the release notes (`Documentation/v0.2/encryption.md`, "Moving an app made before this"). Read from the code and its C# tests; nothing built or run.

## Release note

- A `variable` value that came from outside (a message, a `.plang` file, a stored value, a saved run) is never read: the step that uses it stops with `CreateItemDeclined`, and a value holding one can't be sent on, saved or stored. A stranger could otherwise name a variable of the reader's.
