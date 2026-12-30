# What runs 6 and 7 must not forget

Notes for the briefs, not briefs. Run 5 has its own, `brief-run-5.md`.

**Run 6, the build:** the app's tables in memory, the writer shown them, each step's SQL prepared, and the tables and columns in the `.pr` (its shape is settled with the architect first).

- `WordsBecomeSql` turns green here, and is measured, 20 of each in both languages.
- A changed setup step gives a warning.
- SQL is no longer held against the step's words (127), so a value the writer puts inside the SQL, or makes up there, is caught by nothing: `where status = 'active'` when the step names no status. The check that prepares the SQL looks for it. `datetime('now')` is no such value.
- The list of types says `table` has `.first`, `.last`, `.random` and `.all`, where a dot is a column. It's 124's fault for four more names, and the writer reads that list.
- `insert or update` into a table with nothing unique adds a new row each time and says nothing (132). The build knows the table, so it says so.
- A list or a form with no column named: the build warns, as `call` does without `allow` (29). At run it stops since run 5.
- `update … where id in (@ids)` with a list and "it's fine if no row changes" changes nothing, ever, and says nothing. At run a list can be a column's own value, so only the build, which has the SQL prepared, can tell the two apart.
- An `update` or a `delete` whose SQL has no `where` when the step has one: the build stops it.

**Run 7, data sources:**

- The provider keeps every database it has opened for as long as the root app lives. With one for each user that must end: what isn't used is closed.
- **The provider remembers an app's database by the app alone** (`_name` in `code/Sqlite.cs`, from run 4). With a second data source the app would get the first one's database. It must be remembered by the app and the data source, and a test with two sources in one app goes red without it.
- Rows read ahead have a time limit and no byte limit (security v7, finding 5: 3 GB in 708 ms from an endless view with large values). It's low now and medium once others' data sources are read.
- `main` and `temp` are refused as names.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- An open answer is found by its data source, so a goal can have one on each (112).
- What the build says about data sources (62) comes here, on top of run 6.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2).

**To ask Ingi some time:** `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
