# For the test designer: stage 1 of the database module

Ingi, 2026-12-29: "Test designer can start."

Nothing of the module is built, so each test is red before the code. Branch `db-stage1`.

**Read first:** `start.md` beside this file: "What the developer sees", "Stage 1" and "Tests, stage 1". The decisions are in `../summary.md`, and its table "Replaced" says what no longer holds.

**Write:**

- The plang rows, 1 to 16d, in `test/plan/db/`, each at the path of what it tests, in words as a developer writes them, with the index `test/plan/db/start.goal`. The `.pr` files are the builder's and are never written by hand.
- The C# rows, 17 to 35j.
- Two parts first, since the rest stands on them: row 19b (one connection from the pool, used for `create`, then `select`, then `attach`; nobody has run SQLite's authorizer from C# yet), and the `table` type (rows 12b to 12e and 35b). `PLang.Tests/Data/App/LazyDeserialize/OneBoundaryTests/TableTypeTests.cs` holds the old rule for a table, which decisions 75 and 76 replace.

**Leave:** the events on tables (E1 to E23), and rows 36 and up. They belong to later stages.

**Good to know:**

- Nothing starts `Setup` today (decision 48), so the plang rows can't go green before the coder has built that.
- Three rows ask for something that doesn't come by itself today: 17d (a goal called on another actor, and one called in parallel), 17g (a goal that goes on later) and 35g (what is left at a goal's end). Write them as the plan says, and tell the architect what you see.
- A row that can't be tested as it's written, or two that collide: tell the architect, and go on with the others.

**When it's done:** commit, push, and send the architect (`ph-architect-db-stage1`) the hash, how many rows have a test, and which don't.
