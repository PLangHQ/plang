# What runs 5 to 7 must not forget

Notes for the briefs, not briefs.

**Run 5, the other actions:** `update`, `delete`, `upsert`, `query`, `execute`, `alter`, `drop`; a whole list or a form in `insert` and `update`.

- How many rows a change touched isn't answered yet. `connection.Changed` has it since run 4.
- `ContainsInWords` looks for lowercase words only, so SQL without `lower(@part)` would pass (tester v13, v14). The builder adds a step with `contains Apple`.
- A `delete` that is given a list and never reads `json_each` is refused as a `select` is (117): `in (@ids)` would delete nothing and say nothing.
- **Two lists in one step** (codeanalyzer v10): the check from 117 is for the whole statement, so `a in (select value from json_each(@x)) and b in (@y)` passes, and `@y` finds nothing and says nothing. Each value that is a list must be read by `json_each`, in `select` too. Read in the code, not run: the test comes first.
- `create`'s warning is lost when it can't be written (`code/sqlite/this.cs`, what `WriteText` answers): the step answers that error.
- `insert or replace` deletes the row that was there, and SQLite doesn't name the delete to the list (87; security's finding 6). `upsert` comes in this run, so look at whether `insert` still needs `or replace`.
- `alter table users rename to plang_setup` isn't named by SQLite, so `alter` refuses it itself.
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
- **The provider remembers an app's database by the app alone** (`_name` in `code/Sqlite.cs`, from run 4). With a second data source the app would get the first one's database. It must be remembered by the app and the data source, and a test with two sources in one app goes red without it.
- Rows read ahead have a time limit and no byte limit (security v7, finding 5: 3 GB in 708 ms from an endless view with large values). It's low now and medium once others' data sources are read.
- `main` and `temp` are refused as names.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- An open answer is found by its data source, so a goal can have one on each (112).
- What the build says about data sources (62) comes here, on top of run 6.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row.

**To ask Ingi some time:** `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
