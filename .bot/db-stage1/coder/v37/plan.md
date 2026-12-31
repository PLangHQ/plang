# v37: run 12, by `architect/plan/brief-run-12.md`

1. **A data source's name counts as said only as whole words** (193): where the name is judged, in the step's check. Names alone; other texts
   as they were. Tests first, seen red.
2. **`create index on users, email` in a plang test:** `setup/AnIndexIsUsed`. Without the index every select still answers right and only gets
   slower, so the test asks SQLite how it would find the row (`explain query plan`): by the index, or by reading the table.
3. The gate on the last code commit.
