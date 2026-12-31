# What run 10 and the events must not forget

Notes for the briefs, not a brief. Run 9 has its own, `brief-run-9.md`: what the build knows of data sources, in C#, and what runs 6 and 8 left.

**Run 10, the words and the plang tests (182),** with the builder:

- The notes and examples for `db.source`, `db.set` and `in data source …`, measured in English and Icelandic. The writer is shown each data source's tables, by its name (151, run 9). Measure too that the writer writes `in data source` only where the step says it, and takes the tables of the one its goal has set.
- The plang tests in `test/plan/db/module/db/source/`, and the two in `setup/` that use `UserTables`. They are the 8 stale ones today.

- **`starts with`, `ends with`, and `does not contain`, `does not start with`, `does not end with`** (166), beside `contains` in the notes of `select`, and wherever a `where` is taught (`update`, `delete`, `execute`). SQL that answers as `if` does (`StartsWith`, `EndsWith` and `Negated` in `data/Operator.cs`), run in Python on names with a `%`, an empty value, a value longer than the name and a row with no name:
  - starts with: `instr(lower(name), lower(@part)) = 1`
  - ends with: `substr(lower(name), length(name) - length(@part) + 1) = lower(@part)`
  - does not: `(…) is not true` around any of the three. With `not (…)` a row with no name would be left out, and in `if` it's one that doesn't.
  - Letters outside a to z keep their case here, as in `contains`, though `if` takes them as the same. It stays so (167): no function of plang's for it.
- Plang tests for these and for `like`, built by the builder (rows 9b to 9e in `start.md`). The builder measures them in English and Icelandic, and that the writer keeps `like` where the step says it.

- **The words for `db.remove`** (172, built in run 8), and row 13b. Three steps now begin with the same word or mean nearly the same, `delete … from users`, `drop table` and `delete data source`: the builder measures that each gets its own action, in English and Icelandic. The answer a test gives to the question is the test's own (`set input channel as Answer`), never a setting that turns it off.

**From run 9, C# for the coder:**

- **Whether a goal is cached is one awaited member** (183, Ingi has said yes; it was point 23 of `brief-run-9.md`). Plang and C# ask the same one: it opens the saved steps that no longer hold, then answers. `public bool IsCached` in `goal/this.cs` and the read by name in `goal/this.Item.cs` both go, and the surface golden is pinned again, naming decision 183. The step `if %goal.IsCached%, return %goal.Cache%` stays as it is, and so does `IsCached` on a step and on the step list.
- The build takes a setup goal named with `..` that the run refuses (security v16, finding 19). It goes with the next but one: what the run refuses in a `create data source`, the build refuses.
- `SetupChanged` says to write the change as a new step. For a `create data source` that was changed that is wrong advice, since a second one for the same data source is refused (coder v32): it needs words of its own.
- A build takes `create data source other, path .data/.db/data/data.sqlite`, and the start then stops with `PermissionDenied` (security v15, finding 18). The build asks what the run asks of a path, without opening anything: a place in an app's store, a path that is no file, a value too long for a folder.
- Not taken (security v15, finding 17): a new row whose id is another's by chance is dropped without a word under `insert or ignore`, or where the upsert's `where` is false. One in two million for each millisecond two programs share, and only for a step that itself says to ignore or has such a `where`.
- **A request app allocates more than earlier on the branch:** sub 2,244 to 2,253 KB at 95f9c3f1a, 2,295 now; root 3,746 at 24be3a3cb, 3,775 now (codeanalyzer v31). It came after those commits and by 810b25ad1. Find the commit and the part: it goes, or its reason is a decision. Before the merge.

**From run 7** (its end is in `brief-run-7-end.md`):

- `on/cache.examples.md` says a called goal's own variable isn't seen by the key. It should say the same of a data source the goal sets itself (170), with the way that works: pass the id, or `by "read-%user.id%"`.
- For the docs page: a key the step names has no user in it by itself, so `cache 5 minutes by "orders"` on a user's database is one answer for all of them. And 170, until it's settled.

**About the tester's time,** in every brief from run 10 on (184). Run 9's first look took 85 minutes: 74 breaks one at a time, each with a build (14 s) and all 926 db tests (47 s, on a busy machine; 29 s on a quieter one).

- The breaks are made in groups of about five, one build and one run of the db tests for each group. Those in a group lie in different parts of the code, and before the run the tester writes down which test each should turn red.
- A break counts as caught when the test written down for it is red. One that stays green, or where it isn't clear whose red it is, is done again alone, with `./dev.sh test <Class>` for the class that guards it, and with all the db tests only when that class stays green.
- Only tests that hang on the clock are repeated, and only those the run wrote or changed.
- The report says how long the look took and how many builds it made. Past 30 minutes the tester stops, and says which points are left.

**About the rounds,** in every brief from run 8 on: a finding that changes no production code and hides no fault goes in the report with a pass.

**From run 8:** the words for an upsert stay as they are, with no column named after `on conflict` (132): that a new id never changes another's row is the provider's to see to (177).

**Before events:** what a step touches is written to the `.pr` as json made by hand (`db/touch/this.cs`, `Written`), and nothing reads it back as what it is. When something does, it's a type that writes and reads itself by its tags (pattern 1).

**A place for throwaway apps:** `/workspace/plang/scratch/`, which git leaves out and where a bot may delete what it made (Ingi, 2026-12-30, through `host`). It's on planghost since the same day; nobody has tried a delete there yet. **Stand outside a folder when you delete it:** Claude Code asks for a yes when the shell stands in it, and in a chain nobody is there to give one. That is what stopped the delete of `scratchdb/` in run 6 (`host`), and no rule of ours. `scratchdb/` goes the same way if it's still there: Ingi has said yes to that. `NoBuiltGoalIsRefused` calls every `.pr` outside `os/` and `test/` an error, so `scratch` goes in its list, `Apart` in `BuiltGoalWalkTests`; until that is merged, a built app there is deleted before the full test run.

**After run 10** stage 1 is done: the auditor, docs and the merge into runtime2.

**For docs, the db module's page for developers** (`os/system/modules/db/start.md`, which isn't there yet). Besides each "the docs say so" in `start.md` beside this file, a part with what surprises people, and first in it (Ingi, 2026-12-30: "just one of those gotchas that we need to write down for the developer"):

> **Upper and lower case.** `contains`, `starts with`, `ends with` and `like` find `Apple` and `apple` alike, but only for the English letters, a to z. In every other language, and for a letter such as `é`, `ö`, `ñ` or `Ж`, upper and lower case are two different letters to SQLite: `contains josé` doesn't find `JOSÉ`. `=` tells `Apple` from `apple` too. To find a text whatever its letters, keep a copy of it in lower case and search in that:
>
> ```plang
> - insert into users, name=%name%, search=%name.ToLower()%
> - select * from users where search contains %word.ToLower()%, write to %users%
> ```
>
> `lower(name)` in the SQL doesn't do it: that is SQLite's own, and it leaves `É` as it is.

Only what a test has shown goes on the page: row 9e in `start.md` is this example, in run 10. Two more for the page: a database is replaced, or a backup put back, with its programs stopped (`cp` over an open one isn't seen, and two programs on one folder can lose a row then; codeanalyzer v24, security 14); and `%!db.setting.open.max%`, when a server is shared.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. And before plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**SQL from a file or a variable (stage 2)** isn't fixed when the build runs, so 162 doesn't hold there: the list of tables it may touch has to refuse such a join itself.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.
