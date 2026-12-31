# For the test designer: events on tables

Branch `db-stage1`. Stage 1 of the database module is built and merged. Nothing of the events is built, so each test here is red before the code.

**Read first:** "Events on tables" in `start.md` beside this file, with its table of tests, and `brief-events.md`, points 2 and 4. The decisions are in `../summary.md` (70 to 87, 201 to 206), and its table "Replaced" says what no longer holds. How events work today is in `Documentation/v0.2/events.md`.

**Write:**

- **In plang:** rows E1 to E5, E9 (outside a transaction only), E10 to E12 and E17, in `test/plan/db/module/on/event/`, in words as a developer writes them, one behaviour in each, with a line for each in `test/plan/db/start.goal`. The `.pr` files are the builder's and are never written by hand.
- **In C#:** the rows that say C#, E13 to E23 with E14b, E14c and E16b, in `PLang.Tests/Modules/App/Modules/db/`, with the helpers that are there (`Program`, `Opened`, `Built`).

**Leave:** E6 to E8 and the part of E9 that is inside a transaction. They come with stage 3.

**The path of a table isn't settled:** `%!db.table["users"].column["phone"].on.update%` waits for Ingi (202). So the C# tests bind through one helper that is handed the data source, the table, the column and the moment, and the path is written in that one place. The plang tests are in words and don't show it.

**Good to know:**

- E18 is about memory and says "don't grow": test what the actor keeps, not bytes.
- E13 is the one Ingi cares about most. A bound on bytes stands between the two states it tells apart, never "measured plus a few percent".
- What SQLite itself does is tested already (`PreupdateTests`). Don't test it again: go through a step.
- A row that can't be tested as it's written, or two that collide: say so in your report, and go on with the others.

**When it's done:** commit and push, and send the architect (`ph-architect-db-stage1`) the hash, how many rows have a test, and which don't.
