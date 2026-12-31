# What the runs still to come must not forget

Notes for the briefs, not a brief. Run 11's is `brief-run-11.md`; its docs step takes the two parts for docs from here.

**For docs, from run 7:**

- For the docs page: a key the step names has no user in it by itself, so `cache 5 minutes by "orders"` on a user's database is one answer for all of them. And 170, until it's settled.

**About the tester's time,** in every brief from run 10 on (187):

- Code is broken only where a failure would be silent and would really hurt: rows lost, wrong rows given, another user's database, a build that says all is well when it isn't. The brief names those places, and they are few. What fails loudly anyway is read, not broken.
- All of them go in one build and one run of the tests, and one that no test turns red is done again alone.
- Only a test that hangs on the clock is repeated, and only when the run wrote or changed it. Nobody runs the coder's full run again on the same commit.
- The report says how long the look took. If it goes well past ten minutes, it says why.

**About the rounds,** in every brief from run 8 on: a finding that changes no production code and hides no fault goes in the report with a pass.

**Before events:** what a step touches is written to the `.pr` as json made by hand (`db/touch/this.cs`, `Written`), and nothing reads it back as what it is. When something does, it's a type that writes and reads itself by its tags (pattern 1).

**A place for throwaway apps:** `/workspace/plang/scratch/`, which git leaves out and where a bot may delete what it made (Ingi, 2026-12-30, through `host`). It's on planghost since the same day; nobody has tried a delete there yet. **Stand outside a folder when you delete it:** Claude Code asks for a yes when the shell stands in it, and in a chain nobody is there to give one. That is what stopped the delete of `scratchdb/` in run 6 (`host`), and no rule of ours. `scratchdb/` goes the same way if it's still there: Ingi has said yes to that. `NoBuiltGoalIsRefused` calls every `.pr` outside `os/` and `test/` an error, so `scratch` goes in its list, `Apart` in `BuiltGoalWalkTests`; until that is merged, a built app there is deleted before the full test run.

**After run 11** stage 1 is done, and the architect starts the merge into runtime2.

**For docs, the page for developers** (`doc/databases.md`). Besides each "the docs say so" in `start.md` beside this file, a part with what surprises people, and first in it (Ingi, 2026-12-30: "just one of those gotchas that we need to write down for the developer"):

> **Upper and lower case.** `contains`, `starts with`, `ends with` and `like` find `Apple` and `apple` alike, but only for the English letters, a to z. In every other language, and for a letter such as `é`, `ö`, `ñ` or `Ж`, upper and lower case are two different letters to SQLite: `contains josé` doesn't find `JOSÉ`. `=` tells `Apple` from `apple` too. To find a text whatever its letters, keep a copy of it in lower case and search in that:
>
> ```plang
> - insert into users, name=%name%, search=%name.ToLower()%
> - select * from users where search contains %word.ToLower()%, write to %users%
> ```
>
> `lower(name)` in the SQL doesn't do it: that is SQLite's own, and it leaves `É` as it is.

Only what a test has shown goes on the page: row 9e in `start.md` is this example, in run 10. Two more for the page: a database is replaced, or a backup put back, with its programs stopped (`cp` over an open one isn't seen, and two programs on one folder can lose a row then; codeanalyzer v24, security 14); and `%!db.setting.open.max%`, when a server is shared.

**Events on tables:** a table keeps a row as its values alone, so a property put on a row's data is gone when the row is in a table (123). An event hands over a table of the rows that changed, and `%user!old%` is read on each. So the old rows have to be the table's to give, not something put on a row. What `after select` counts is settled in 204. The rest of this part holds only if 201 falls and plang has a temporary table of its own on a connection: a read that names no column names no database either (`select count(*) from …`), and the list takes it as the program's own (security, finding 2). The same for `pragma table_info(x)` with no database named, which answers a temporary table. What an event matches is 141's `table`: `after select` has to settle whether an `update` whose `where` reads the column counts, since `read` says both.

**SQL from a file or a variable (stage 2)** isn't fixed when the build runs, so 162 doesn't hold there: the list of tables it may touch has to refuse such a join itself.

**To ask Ingi some time:** `%row% as dict` and `%table% as list` are refused, and answering the plain one needs a change in `dict` and `list`, which are locked. `%list!count%` is an error on a plain list, where it's `.count`, and right on a table. The author of three of run 3's tests wrote it on a list.

**Without a run yet:** `--debug` asks a changed variable's list for its count, which reads a whole table (`call/Diff.cs`). The list should say its own summary. `list` is locked, so it goes to Ingi as a proposal first.

**The web server and `set data source`** (ph-architect-webserver, 2026-12-31): `before request, call LoadUser` ends before the page's goal starts, so a data source set in `LoadUser` is gone by then (61). That architect takes it to Ingi. If the answer is that the server's own step says it (`start web server, each request in data source users/%user.id%`), the db module needs a door by which another module's step puts a data source on a frame; today only `db.set` does.

**Settled since** (ph-architect-webserver, 2026-12-31): Ingi settled that each page's goal sets its own data source, so decision 61 stands and db and the web server need nothing new.
