# coder v1: plang.js stage 1

Brief: `../../architect/plan/brief-coder.md`. Order: baseline, `js/plang`, the cdp fix and the build, tests to C#'s names, own tests for what nothing guards, the gate.

Patterns: one door (`app.type.plang.decode` / `encode`); a type per kind (each `type/item` folder reads, writes and makes itself); the value answers (`error`, `letters`, `output`); the first asker loads it (actors, types, key, database, a value).

- **Json is read by a reader of our own**, not `JSON.parse`: that rounds large numbers and forgets the characters a signature covers.
- **A type makes a value of a JavaScript value, or declines**; the first that takes it wins, so nothing switches on `typeof`.
- **The signature keeps its record's characters** and writes them again. All its layout is in `type/item/signature`.
- **Large numbers:** reading is inside the number's kinds. Writing needs an override that shows in the pinned surface: a question, see `result.md`.
