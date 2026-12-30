# What run 8 and the events must not forget

Notes for the briefs, not a brief. Run 7 has its own, `brief-run-7.md`.

**Run 8, the build on data sources:**

- What the build says about them (62, and rows 17 to 18e in `start.md`): the 18 stubs in `BuildCheckTests`. The build's database is `Setup`'s own today, one for each `Setup` (143, 144). Now there is one for each data source too, and a goal that says none is judged against all of them.
- The notes and examples for `db.source`, `db.set` and `in data source …`, measured in English and Icelandic. The writer is shown each data source's tables, by its name (151).
- The plang tests in `test/plan/db/module/db/source/`, and the two in `setup/` that use `UserTables`. They are the 8 stale ones today.

**Left from run 6,** all in the build:

- A join with `using (…)` or `natural` is refused, and the error says to write `on` (162). In a `create view` too, since a select from it would have the same hole.
- The first read of `%goal.IsCached%` judges the goal's saved steps and opens them again (`goal/this.Item.cs`): a member found by its name, and a flag beside it, while C#'s own `IsCached` answers something else. One question, one answer (pattern 12): a member that is awaited, asks the steps itself, and needs no flag, since a step that is open already isn't opened twice.
- `Within(action)` in `goal/step/action/list/this.cs` is the action's own member (codeanalyzer, v19).
- "Is this an upsert?" is asked by `ReferenceEquals(write, _database._upsert)` in `sqlite/this.Build.cs`. The writer can say itself whether it has to find a row that is there.
- A table with a column named `plang_none` gets no check that an upsert finds its row (codeanalyzer, v19). It wants a name no program can have.
- The tester's three tests, written out in `../../tester/v19/result.md`: `SetupChanged` under `cache=skip`, an upsert by a unique expression, a column type with a line break.
- No test runs `BuildGoal/Properties.goal`, so the call to `build.table` could go from it and all stay green (tester, v19). One that runs the builder's own goal as far as its message.
- What a step touches is written to the `.pr` as json made by hand (`db/touch/this.cs`, `Written`), and nothing reads it back as what it is. When something does (events), it's a type that writes and reads itself by its tags (pattern 1).

**After run 8** stage 1 is done: the auditor, docs and the merge into runtime2.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**SQL from a file or a variable (stage 2)** isn't fixed when the build runs, so 162 doesn't hold there: the list of tables it may touch has to refuse such a join itself.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list. And how a program deletes a user's database: a user is one folder, but no step can reach `.data`, so today it's done outside the program.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
