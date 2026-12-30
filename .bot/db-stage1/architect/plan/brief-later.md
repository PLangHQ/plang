# What runs 5 to 7 must not forget

Notes for the briefs, not briefs.

**Run 5, the other actions:** `update`, `delete`, `upsert`, `query`, `execute`, `alter`, `drop`; a whole list or a form in `insert` and `update`.

- How many rows a change touched isn't answered yet.
- A `delete` that is given a list and never reads `json_each` is refused as a `select` is (117): `in (@ids)` would delete nothing and say nothing.
- All rows of a list are saved or none.
- `alter` in `Setup`: a column that is there already is a warning. SQLite's authorizer names neither the table nor the column when it is.
- Each row of an `insert … select` gets its own id.
- `set %x% = %row% as dict` and `%table% as list` are refused today, though each is one. Look at what it takes to answer the plain dict and the plain list; whoever writes `as dict` means it.

**Run 6, the build:** the app's tables in memory, the writer shown them, each step's SQL prepared, and the tables and columns in the `.pr` (its shape is settled with the architect first).

- `WordsBecomeSql` turns green here, and is measured, 20 of each in both languages.
- A changed setup step gives a warning.
- SQL is no longer held against the step's words (127), so a value the writer puts inside the SQL, or makes up there, is caught by nothing: `where status = 'active'` when the step names no status. The check that prepares the SQL looks for it. `datetime('now')` is no such value.
- The list of types says `table` has `.first`, `.last`, `.random` and `.all`, where a dot is a column. It's 124's fault for four more names, and the writer reads that list.

**Run 7, data sources:**

- The provider keeps every database it has opened for as long as the root app lives. With one for each user that must end: what isn't used is closed.
- `main` and `temp` are refused as names.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- An open answer is found by its data source, so a goal can have one on each (112).
- What the build says about data sources (62) comes here, on top of run 6.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row.

**To ask Ingi some time:** `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
