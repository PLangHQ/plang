# v35: the codeanalyzer's round 1 on run 10

Baseline: v34's gate (`../v34/gate-tests.md`), and `AStepAddedBetween` red as the review says.

1. **Whether a setup is done is asked of the database with the data source it is of** (`database.IsReady(source)`). Pattern: one question,
   one answer; "a run never writes an object its app shares". The database keeps, weakly, each data source found done on it, by the one in
   the app's list (`source.Root`), not by the one made for a user's values, which is made again and again. A request's app has its
   maker's data sources, so it has the answer too: one lookup, no marks read, no goal looked for. An app in a folder of its own asks once.
   A lent connection is always ready.
2. **`TextNotSaid`** compares with the step's text as SQL has it: `\%` is `%`.
3. **The walk leaves `astepaddedbetween/running/` out**: what a test's run copied there isn't the repo's. The test's `.goal` stays as it is,
   and so its `.pr`.
4. **A test beside `PickListTests`' others** that the writer's message has db's notes, once, for two of its actions.

Tests first, seen red. Then `heavy ./dev.sh full` on the last code commit.
