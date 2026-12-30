# What run 9 and the events must not forget

Notes for the briefs, not a brief. Run 8 has its own, `brief-run-8.md`: row ids, how many databases are open, and `db.remove` in C#.

**Run 9, the build on data sources (175):**

- What the build says about them (62, and rows 17 to 18e in `start.md`): the 18 stubs in `BuildCheckTests`. The build's database is `Setup`'s own today, one for each `Setup` (143, 144). Now there is one for each data source too, and a goal that says none is judged against all of them.
- The notes and examples for `db.source`, `db.set` and `in data source …`, measured in English and Icelandic. The writer is shown each data source's tables, by its name (151).
- The plang tests in `test/plan/db/module/db/source/`, and the two in `setup/` that use `UserTables`. They are the 8 stale ones today.

- **`like '%apple%'` stops the build** (164). In a db step's own words, a variable in quotes right after `like`, whether it is set or not. The error gives the three ways: `like '\%apple\%'`, `contains apple`, `contains %apple%`. Today the builder can't write the word there, since `Cover` refuses an answer without the step's variable, and at run the step stops with `VariableNotFound`, or searches for whatever the variable holds (read in the code, not run). A variable in quotes anywhere else (`name='%name%'`) is the variable, as now.
- **`starts with`, `ends with`, and `does not contain`, `does not start with`, `does not end with`** (166), beside `contains` in the notes of `select`, and wherever a `where` is taught (`update`, `delete`, `execute`). SQL that answers as `if` does (`StartsWith`, `EndsWith` and `Negated` in `data/Operator.cs`), run in Python on names with a `%`, an empty value, a value longer than the name and a row with no name:
  - starts with: `instr(lower(name), lower(@part)) = 1`
  - ends with: `substr(lower(name), length(name) - length(@part) + 1) = lower(@part)`
  - does not: `(…) is not true` around any of the three. With `not (…)` a row with no name would be left out, and in `if` it's one that doesn't.
  - Letters outside a to z keep their case here, as in `contains`, though `if` takes them as the same. It stays so (167): no function of plang's for it.
- Plang tests for these and for `like`, built by the builder (rows 9b to 9e in `start.md`). The builder measures them in English and Icelandic, and that the writer keeps `like` where the step says it.

- **The words for `db.remove`** (172, built in run 8), and row 13b. Three steps now begin with the same word or mean nearly the same, `delete … from users`, `drop table` and `delete data source`: the builder measures that each gets its own action, in English and Icelandic. The answer a test gives to the question is the test's own (`set input channel as Answer`), never a setting that turns it off.

**From run 7** (its end is in `brief-run-7-end.md`):

- `on/cache.examples.md` says a called goal's own variable isn't seen by the key. It should say the same of a data source the goal sets itself (170), with the way that works: pass the id, or `by "read-%user.id%"`.
- For the docs page: a key the step names has no user in it by itself, so `cache 5 minutes by "orders"` on a user's database is one answer for all of them. And 170, until it's settled.

**About the rounds,** in every brief from run 8 on: a finding that changes no production code and hides no fault goes in the report with a pass.

**Left from run 6,** all in the build:

- A join with `using (…)` or `natural` is refused, and the error says to write `on` (162). In a `create view` too, since a select from it would have the same hole.
- The first read of `%goal.IsCached%` judges the goal's saved steps and opens them again (`goal/this.Item.cs`): a member found by its name, and a flag beside it, while C#'s own `IsCached` answers something else. One question, one answer (pattern 12): a member that is awaited, asks the steps itself, and needs no flag, since a step that is open already isn't opened twice.
- `Within(action)` in `goal/step/action/list/this.cs` is the action's own member (codeanalyzer, v19).
- "Is this an upsert?" is asked by `ReferenceEquals(write, _database._upsert)` in `sqlite/this.Build.cs`. The writer can say itself whether it has to find a row that is there.
- A table with a column named `plang_none` gets no check that an upsert finds its row (codeanalyzer, v19). It wants a name no program can have.
- The tester's three tests, written out in `../../tester/v19/result.md`: `SetupChanged` under `cache=skip`, an upsert by a unique expression, a column type with a line break.
- No test runs `BuildGoal/Properties.goal`, so the call to `build.table` could go from it and all stay green (tester, v19). One that runs the builder's own goal as far as its message.
- What a step touches is written to the `.pr` as json made by hand (`db/touch/this.cs`, `Written`), and nothing reads it back as what it is. When something does (events), it's a type that writes and reads itself by its tags (pattern 1).

**A place for throwaway apps:** `/workspace/plang/scratch/`, which git leaves out and where a bot may delete what it made (Ingi, 2026-12-30, through `host`). It's on planghost since the same day; nobody has tried a delete there yet. **Stand outside a folder when you delete it:** Claude Code asks for a yes when the shell stands in it, and in a chain nobody is there to give one. That is what stopped the delete of `scratchdb/` in run 6 (`host`), and no rule of ours. `scratchdb/` goes the same way if it's still there: Ingi has said yes to that. `NoBuiltGoalIsRefused` calls every `.pr` outside `os/` and `test/` an error, so `scratch` goes in its list, `Apart` in `BuiltGoalWalkTests`; until that is merged, a built app there is deleted before the full test run.

**After run 9** stage 1 is done: the auditor, docs and the merge into runtime2.

**For docs, the db module's page for developers** (`os/system/modules/db/start.md`, which isn't there yet). Besides each "the docs say so" in `start.md` beside this file, a part with what surprises people, and first in it (Ingi, 2026-12-30: "just one of those gotchas that we need to write down for the developer"):

> **Upper and lower case.** `contains`, `starts with`, `ends with` and `like` find `Apple` and `apple` alike, but only for the English letters, a to z. In every other language, and for a letter such as `é`, `ö`, `ñ` or `Ж`, upper and lower case are two different letters to SQLite: `contains josé` doesn't find `JOSÉ`. `=` tells `Apple` from `apple` too. To find a text whatever its letters, keep a copy of it in lower case and search in that:
>
> ```plang
> - insert into users, name=%name%, search=%name.ToLower()%
> - select * from users where search contains %word.ToLower()%, write to %users%
> ```
>
> `lower(name)` in the SQL doesn't do it: that is SQLite's own, and it leaves `É` as it is.

Only what a test has shown goes on the page: row 9e in `start.md` is this example, in run 9. Two more for the page: a database is replaced, or a backup put back, with its programs stopped (`cp` over an open one isn't seen, and two programs on one folder can lose a row then; codeanalyzer v24, security 14); and `%!db.setting.open.max%`, when a server is shared.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**SQL from a file or a variable (stage 2)** isn't fixed when the build runs, so 162 doesn't hold there: the list of tables it may touch has to refuse such a join itself.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
