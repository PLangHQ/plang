# coder, plang-js

**Version:** v2

**What this is:** stage 1 of plang.js, the browser side of plang 2. It reads, holds, writes and signs a Data in plang's own format, so a page and plang can speak the same values. Nothing is seen on a page yet; that is stage 2.

**What was done (v1):**
- `js/plang/`: strict TypeScript in the folders of the runtime's `app`, no library: `app`, its actors, context, `data`, the types, plang's format, the user's identity and key, the store.
- `plang.js.targets`: compiles it to `<OutDir>/js/plang` with TypeScript's native compiler, pinned by version and hash. No Node, no npm.
- `cdp`: DevTools' messages are born with a context. The number kinds `long` and `decimal` read a number written as text. `dev.sh`: a change in `js/plang` runs the Wire suite.
- Tests: `PLang.Tests/Wire/js/plang/`.

**What the reviewer flagged, and what changed (v2):** a null property became a dict; a slow database gave the user a new key; `Store.add` overwrote in memory; a deleted source left its built `.js`; smaller ones in `Null`, `Error`, names and `cdp`. All fixed. Details: `v2/result.md`.

**Decided (architect, 2026-12-30):** a database that doesn't answer fails the signing (`StoreUnavailable`); it stays. Writing a large number as text is moved to stage 3.

**Reviews:** codeanalyzer and security pass. Neither sent anything back to build.

**Next:** the tester, then the auditor (blocked until the tester has run). The bench's `build` part is still owed. Four tests stay skipped until the signature branch.

**Code example:** a property is a whole record, not a dict's entry.

```ts
// before: {"value":null} was taken for a dict with one key
list.#property.set(name.toLowerCase(), Entry.read(reader, name));
// after: the data reader reads it; a bare null is not there
if (!reader.null()) list.#property.set(name.toLowerCase(), property.read(reader, name));
```
