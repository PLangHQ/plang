# What run 7 must not forget

Notes for the brief, not a brief. Run 6 has its own, `brief-run-6.md`.

**Run 7, data sources:**

- A `delete`'s trigger that deletes from another table is let through, since it's the same verb as the statement's own (the reviewers, run 5). It can only come with a file somebody else made, and those come in here.
- The provider keeps every database it has opened for as long as the root app lives. With one for each user that must end: what isn't used is closed.
- **The provider remembers an app's database by the app alone** (`_name` in `code/Sqlite.cs`, from run 4). With a second data source the app would get the first one's database. It must be remembered by the app and the data source, and a test with two sources in one app goes red without it.
- Rows read ahead have a time limit and no byte limit (security v7, finding 5: 3 GB in 708 ms from an endless view with large values). It's low now and medium once others' data sources are read.
- `main` and `temp` are refused as names.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- An open answer is found by its data source, so a goal can have one on each (112).
- What the build says about data sources (62) comes here, on top of run 6.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
