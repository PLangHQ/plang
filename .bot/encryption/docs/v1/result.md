# docs v1: encryption

- New: `Documentation/v0.2/encryption.md`.
- Changed: `CLAUDE.md`; `Documentation/v0.2/` wire-serialization, callbacks, snapshots, sensitive, variables, architecture, app-tree, code-modules, data-internals; `Documentation/Runtime2/data-spec.md`; `docs/modules/` crypto, signing, identity; `doc/identity-and-signing.md`.

Checked by reading the code and the plan's test goals; nothing built or run.

## Release notes

- Start fresh: a signature's word `contracts` is now `contract`, and nothing reads an old signature. Two stores are moved aside, the app's (`<app>/.data/setting/data.sqlite`) and the machine's (`~/.local/share/plang/.data/root/.data/setting/data.sqlite`), and each error names its own. After that there is a new identity, permissions are asked again, a saved setting is its default, and an old `.plang` file answers `SignatureInvalid` until it is made again. The new binary changes nothing old.
- plang encrypts: a value for the app itself, for a friend or with a password (`Documentation/v0.2/encryption.md`).
- An identity's name no longer goes out, and none is taken in.
- The only identity or key in use can't be archived.
- `%x!note%` stays in the app: it is neither signed nor sent.
- Known fault: json from an api that is sent on unread can't be read back from the `.plang` file the receiver saves it in (`DataHashMismatch`; with `use encryption` the save stops with `SignedFormNotKept` and writes nothing). The sender uses the value, or signs it with a `sign` step, before sending it.
