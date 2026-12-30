# What run 8 and the events must not forget

Notes for the briefs, not a brief. Run 7 has its own, `brief-run-7.md`.

**Run 8, the build on data sources:**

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

- **`delete data source users/%user.id%`** (172): a new action, `db.remove`, C# and teaching, as `start.md` has it under data sources; rows 13b, 26c and 26d. It lets go of the open database the way number 1 of `brief-run-7-end.md` does. Three steps now begin with the same word or mean nearly the same, `delete … from users`, `drop table` and `delete data source`: the builder measures that each gets its own action, in English and Icelandic. The answer a test gives to the question is the test's own, never a setting that turns it off.

**From run 7** (its end is in `brief-run-7-end.md`):

- `on/cache.examples.md` says a called goal's own variable isn't seen by the key. It should say the same of a data source the goal sets itself (170), with the way that works: pass the id, or `by "read-%user.id%"`.
- For the docs page: a key the step names has no user in it by itself, so `cache 5 minutes by "orders"` on a user's database is one answer for all of them. And 170, until it's settled.

**When run 8 is started:** semgrep is in planghost's image since 2026-12-30, but security's container on this branch is older and has none (`me`). Ask `me` for a new container for security before run 8, once `host` says its memory is kept or copied out first.

**How many databases are kept open (160), measured 2026-12-30,** settled as 173 the same day. A probe in the scratchpad on planghost, SQLite 3.53.3 alone with no plang, 8 threads, load 7 to 16, two connections for each database:

| Open at once | Insert, median | Select, median | Files |
|---|---|---|---|
| 64 | 0.041 ms | 0.047 ms | 324 |
| 1,000 | 0.053 ms | 0.044 ms | 5,004 |
| 10,000 | 0.040 ms | 0.047 ms | 50,004 |

2,000 users coming at random, each request one select and one insert, two rounds:

| Kept open | Requests a second | Median |
|---|---|---|
| 64, closed one at a time (as `Trim` does, under the provider's lock) | 585, 630 | 12.9, 12.3 ms |
| 64, closed side by side | 1,557, 1,573 | 5.2, 5.2 ms |
| 1,000, closed side by side | 2,331, 2,652 | 3.9, 2.1 ms |
| 2,000, none closed | 59,565, 73,847 | 0.09, 0.09 ms |

- So how many are open costs nothing in time, only memory. What costs is a close and an open for each request, which any limit under the number of users at once brings.
- **The 209 KB for each are of a nearly empty database.** One with 4 MB in it is 150 KB in SQLite when one row was read and 2.1 MB when all were: SQLite keeps up to 2 MB of pages for each connection, and a database may have 16. So a number of databases says little about memory.
- Whoever closes one outside the lock has to keep a step that asks for it meanwhile waiting: SQLite answers "busy" to an open while the last connection is closed (seen in the probe).

**Ingi's direction, 2026-12-30** (after a first suggestion of 1,000 for all): "Could we figure out dynamically how much memory we have? … check that and set it for the first time when we kind of need that information … We can start with something, and then when it grows we can check the memory and see if we can grow further and have some max connections in the settings." Settled (173, "Let's do that"):

1. Up to 64 are open and nothing is asked.
2. From then on, each time one more is to be opened, it's asked how much of the machine's memory (or the container's) is in use, by everything on it. While a fifth or more is free, it's opened and none is closed.
3. Else the one used longest ago that nobody uses is closed for it, as now, but outside the provider's lock.
4. SQLite is told what it has now and what is free above that fifth as its own limit (`sqlite3_soft_heap_limit64`, in SQLitePCLRaw), at the same moment. It then keeps fewer pages by itself: 200 databases read whole held 414 MB without it and 113 MB with a limit of 100, and a select, an insert and a whole read were as fast.
5. A setting under `%!db.setting%` for the most that may be open; not set, memory alone decides. Its name is one word or a dot path, never two glued; the brief says which.

Replaced the same day: a quarter of the machine's memory for databases, the number doubling. Ingi: "Quarter, I'm not sure. I feel like it's low … we can see it's 16 gigabytes, but how much is being used? Isn't that the question?" The fifth is the architect's.

To check when it's built: `GC.GetGCMemoryInfo()` is of the last collection and all zeros before the first, by .NET's docs, and its `TotalAvailableMemoryBytes` is the collector's own limit where one is set (a part of a container's memory). With no answer it stays at 64. The bench gets a row through plang's own door: more users than are kept.

**For run 8's brief, about the rounds:** in run 7's end the codeanalyzer failed three rounds in a row, the last (v26) for one test that stays green without the line it names, while the production code passed. Security and the tester hadn't had their turn, with one round left. A finding that changes no production code and hides no fault goes in the report with a pass, and the coder takes it with what the next reviewer finds.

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

**After run 8** stage 1 is done: the auditor, docs and the merge into runtime2.

**For docs, the db module's page for developers** (`os/system/modules/db/start.md`, which isn't there yet). Besides each "the docs say so" in `start.md` beside this file, a part with what surprises people, and first in it (Ingi, 2026-12-30: "just one of those gotchas that we need to write down for the developer"):

> **Upper and lower case.** `contains`, `starts with`, `ends with` and `like` find `Apple` and `apple` alike, but only for the English letters, a to z. In every other language, and for a letter such as `é`, `ö`, `ñ` or `Ж`, upper and lower case are two different letters to SQLite: `contains josé` doesn't find `JOSÉ`. `=` tells `Apple` from `apple` too. To find a text whatever its letters, keep a copy of it in lower case and search in that:
>
> ```plang
> - insert into users, name=%name%, search=%name.ToLower()%
> - select * from users where search contains %word.ToLower()%, write to %users%
> ```
>
> `lower(name)` in the SQL doesn't do it: that is SQLite's own, and it leaves `É` as it is.

Only what a test has shown goes on the page: row 9e in `start.md` is this example, in run 8.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**SQL from a file or a variable (stage 2)** isn't fixed when the build runs, so 162 doesn't hold there: the list of tables it may touch has to refuse such a join itself.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
