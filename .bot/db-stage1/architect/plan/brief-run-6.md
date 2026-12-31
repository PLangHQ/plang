# Run 6 of stage 1: the build knows the tables

The build makes the app's tables in memory, shows them to the writer, checks every step's SQL against them, and writes in the `.pr` which tables and columns a step touches. For everyone in the chain: coder, builder, codeanalyzer, security and tester. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it.

**Where it stands** (2026-12-30, 09:40): the coder's part is done, 34b71df42 and 593dd67bc, with its gate in `../../coder/v18/gate-tests.md`. The chain stopped after it because of one untracked folder in the coder's container, `scratchdb/`, and goes on from here.

- **Coder:** nothing more to build in this round. `scratchdb/` stays where it is until Ingi has said what becomes of it: you were refused leave to delete it, so don't try another way, don't open its `.data`, and never `git add -A`. Write `scratchdb/` in your clone's `.git/info/exclude`, see that `git status` is clean, and end.
- **Builder:** read `../../coder/builder-handoff.md`. The `test/.data` it says takes no key is the one in the coder's container, and you have your own, so build as you did in runs 4 and 5. If yours answers `SettingSignatureInvalid` too, leave it as it is and build in an app of your own outside the repo, as `Tools/Build/app.sh` does; if that can't be done either, ask with a `question`. Build the goals that have a db step with `--build.setting.cache=skip`, since a saved step that still fits doesn't get its `table` otherwise.

**Read first:** `start.md` beside this file, "Stage 1", above all "The build's check"; `Documentation/v0.2/build-checks.md`. The decisions are in `../summary.md`; new for this run are 141 to 152. Run 5 is read by the architect and stands.

**Not here:** data sources other than `data` and all the build says about them (run 7), columns in plang's own steps such as `%user.nmae%` (stage 2), events on tables. Build only what is here.

What is marked *(Python)* was run by the architect on SQLite 3.37.2, not on the one plang ships and not through C#. See it yourself before you build on it.

## What the developer sees

```plang
Setup
- create table users, columns: name(text), email(text, unique), phone(text)

Start
- select everything from user where the age is larger than 10, write to %grown%
- select birthday from users, write to %user%
- insert or update products, name=%name%
```

- The first step says `user`, and the build writes `users`, since it knows the tables.
- The second stops the build: `users` has no `birthday`, and the error names the columns it has.
- The third stops it too when nothing in `products` is unique: each run would add a new row.
- A goal with a db step whose `Setup` isn't built is told that, and never that its SQL is wrong.
- A changed step in `Setup` gives a warning: where the old one has run, what it did stays.

## Coder

**The build's database**

1. **It is `Setup`'s `create`, `alter` and `drop` steps as they stand now, run in order on an empty database in memory** (144). An `insert` in `Setup` is checked and never run. A step that isn't a db step isn't run either.
2. **The first db step that asks makes it.** A build with no db step makes none, and a build never opens or makes the app's own file. The provider holds it, as it holds a test's.
3. **A step of `Setup` is checked on the steps before it,** a goal's step on all of `Setup`. An answer that was refused leaves nothing behind: when the writer answers a `create` again, the first answer's table isn't there. A step before it that has no code yet is named in the error, since the table may be that one's.
4. **`Setup` is built before the goals that use it,** whatever order the files come in.
5. **A goal belongs to the nearest `Setup` up from its own folder** (143): `Setup.goal` or `setup/Setup.goal` in that folder. `test/` has 32 small apps, each in a folder of its own, and one build goes through them all. `create`, `alter` and `drop` are right in any such `Setup`, by the same rule the run has, and nowhere else, also not indented under an `if`. Both files in one folder stop the build, as they stop a start.
6. **No `Setup`, or one that isn't built:** `SetupNotBuilt`. When the build is told to build only some files, the saved `.pr` of `Setup` is used.

**The check of a step**

7. **Each step's SQL is prepared under its action's own list, never run,** apart from 1. So what the run refuses, the build refuses: a `drop` under `select`, `attach`, two statements, a variable in `Sql`. The actions share one check, written once, and only the provider knows how it's done: `IDatabase` gets one member more, which answers what the statement touches, an error, or that it can't say.
8. **The error goes back to the writer** with the columns of the tables the SQL named; when a table isn't there, with the names of the tables that are.
9. **A name in double quotes that nothing has is an error, in the build and in the run** (149). `select "nmae" from users` is prepared today and answers the text `nmae` in every row *(Python)*. SQLite has a setting for it (`SQLITE_DBCONFIG_DQS_DML` and `_DDL`, off), set where the other three are, in `connection/handle/this.cs`.
10. **A key in `Value` or `Field` that the SQL has no `@name` for stops the step, and so does an `@name` that has no value** (147), when they are written out in the step. `@id` in an `insert` is plang's to give. This is what catches a `delete … where id=%id%` whose `where` the writer dropped. A `%dict%` given whole may hold more than the SQL uses.
11. **`in (@ids)` with one name in it is refused** (148), and the error says how a list is read. To SQLite it is the same as `= @ids`, so it can't tell them apart, and this is the one refusal that looks at the SQL's text.
12. **`upsert` needs an `update` too** (146), in the build and in the run: `insert or replace` and `do nothing` under `upsert` are refused, and the error says how it's written.
13. **`upsert` where nothing the SQL names is unique stops the build** (150), unless the step gives the row's `id`. A unique index counts when the SQL names all its columns.

**Warnings,** each through `Warn` on the action, never a stop:

14. A list or a form with no column named. It's a warning since a refused writer would make the columns up.
15. A text written inside the SQL that the step's words don't have (`status = 'active'`). A warning since the words can be in another language. None for a text with no letter in it, nor for one a date function takes (`datetime('now')`).
16. A column of a table the step touches, named in the step's words as a whole word, that the SQL doesn't name. None when it reads every column.
17. A step of `Setup` that was built before and is now changed or gone. A moved one is no change.
18. A provider that can't say which columns a statement touches. One that can't say what a statement does refuses the step.

**What the `.pr` says** (141, 142)

19. It lies in the `Sql` property's own `properties`, which the `.pr` reads and writes today and the llm never sees:

```json
{"name": "Sql", "type": {"name": "text"}, "value": "select name from users where phone = @phone",
 "properties": {"table": {"users": {"read": ["name", "phone"]}}}}
```

| SQL | `table` |
|---|---|
| `select * from users` | `{"users": {"read": ["*"]}}` |
| `select count(*) from users` | `{"users": {"read": []}}` |
| `select u.name, o.product from users u join orders o on o.user = u.id` | `{"users": {"read": ["name", "id"]}, "orders": {"read": ["product", "user"]}}` |
| `update users set name = @name where id = @id` | `{"users": {"update": ["name"], "read": ["id"]}}` |
| `insert into users(id, name) values (@id, @name)` | `{"users": {"insert": ["id", "name"]}}` |
| `delete from users where id = @id`, and `orders` goes with it | `{"users": {"delete": ["*"], "read": ["id"]}, "orders": {"delete": ["*"], "read": ["user"]}}` |

20. **The four words are `read`, `insert`, `update` and `delete`,** each a list of columns. `["*"]` is every column, and an empty list is none. A statement that reads every column a table has says `["*"]`, whether it wrote a star or named them all. What it writes along with it through a foreign key, a view or a trigger is named too. The order inside doesn't matter to anyone; keep it the same from build to build.
21. SQLite's authorizer says all of it apart from an insert's columns, where it names only the table. One way that reads no SQL: on the database in memory, rename one column at a time inside a savepoint and prepare again; where it fails, the SQL named that column *(Python: right with a trigger, a view and an index on the table too, some 0.3 ms a column)*. An `insert` that names no column at all says `["*"]`. Take a better way if you have one.
22. `create`, `alter` and `drop` say nothing there.
23. Nothing an answer says can end up there. The formal text has no way to write it, and a test holds that.

**Steps that are built already**

24. **A saved step is judged when its goal's turn comes, not when the goals are listed** (145). Today `build.goals` opens them all again before anything is built (`module/build/code/Default.cs`, `Merge`), so a table that this build's `Setup` drops would still be there. A goal whose steps all hold isn't built, as now.
25. A saved step whose SQL no longer fits is built again, and so is one that now touches something else than its `.pr` says. A star says the same whatever columns come.
26. Outside a build the check answers nothing: `plang --test` asks the same judgement when it looks for stale tests (`test/list/this.cs`), and there is no build there.

**What the writer is shown** (151)

27. When a db action is listed for a step of the goal, the writer's message has the tables with their columns and types, beside the line for `*.schema.json` files (`BuildGoal/Properties.goal`, `llm/templates/properties.template`). Views too; plang's own table never. A goal of `Setup` is shown the tables as its saved or finished steps have them. With no db action listed nothing is asked and the message is as it is today, to the letter.
28. It comes through a new action of the builder's own, `build.table`, given the goal. What it answers and what 8 names come from the same place in the provider. The decider is offered every module, `build` too, so give the action a description that says it's the builder's own, as the others have, and no examples: then the decider's first message doesn't change. Run the decider fixtures and say if a pin moved.
29. The list of types says a `table` has `.first`, `.last`, `.random` and `.all`. A dot is a column there, so they go, as `.count` did (124).

**Left from run 5's reviews**

30. A `drop` of a table that points to itself has no test for its warning: one case in `SetupChangeTests`.
31. These have none either: a number, a time, bytes and a row inside a list that is bound as json, and `SqlTooLong`.

**Fast** (97)

- A run pays nothing for this. The `.pr` is a little longer, and `Properties` is cloned with one entry in it for each run of a step: say what that costs, and make it nothing if it shows.
- A build with no db step costs what it did. With 30 tables and 100 db steps the check is some milliseconds beside the llm's seconds; say how many.

**Tests.** These turn green: in `BuildCheckTests` `AColumnNoTableHas_…`, `ASetupThatIsNotBuiltYet_…`, `ASavedStep_WhoseColumnIsDropped_…`, `BothMainSetupFiles_…`, the six `ThePr_Of…`, `WhatTheLlmSaysIsTouched_…`, `AWholeList_WithNoColumnNamed_Warns` and `AColumnTheTableLacks_…`; in `SqlAllowListTests` `SqlThatReachesPastTheDatabase_IsRefusedByTheBuild` and `AnAnswerTheActionCannotHold_…`; in `SetupRunTests` `AChangedSetupStep_…`; in `ProviderTests` the last two. The rest of `BuildCheckTests` is run 7's.

New ones: each of 3, 5, 9 to 18, 24 and 25, seen red first. In particular a `create` answered twice where the first answer was refused; two small apps under one folder with a table of the same name and other columns; a `delete` whose `where` was dropped; a foreign key added in `Setup`, after which a saved `delete` touches one table more; and that a whole build leaves no file and never opens the app's own database.

**Teaching:** `upsert`, `select`, `update` and `delete` say that the tables are shown and that a name is taken from there: `user` is `users` when that is the table. A column nothing fits is never made up. Read the whole message as it's sent before a sentence is added.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

- `select/WordsBecomeSql` is built and green.
- **Measure what it is for:** 20 of its kind in English and 20 in Icelandic, uncached, in a throwaway goal: a table's name in the singular, a comparison in words, a column under another word. How many were right at the first answer, how many after the retry, and how many stopped though they shouldn't.
- Every goal in `test/` with a db step is built again, so its `.pr` says what it touches. Read a few of each kind against 19's table.
- `insert/ListAndForm` gets a step and an assert each for `insert %products% … write to %ids%` and `insert %form% … write to %id%` (tester, v17).
- Say how often 14 to 16 warned on steps that were right. More than a few in a hundred is too many: say which, and propose what goes.
- If a step builds wrong, read the whole prompt first. A `.pr` is never edited by hand.

## Codeanalyzer

- An `insert` step, a `select` by id and a list of 10,000 against your last rows: the `.pr`'s new part must not show in them. A root app's birth may grow by one action's cost (139).
- What the check costs in a build, with 30 tables and 100 db steps, and what a build with none costs.
- Where the check lies: written once, and `module/build` and `goal` ask no action whether it's a db action.
- No new "is it a dict, a list, a table?" (105), and nothing new on a locked type.

## Security

- A downloaded app is built by whoever takes it: a `create` that runs in the build's database and never ends (`create table … as with recursive …`), fills the memory, or reaches a file.
- The names of tables and columns go into the message to the llm. They come from the app's own `Setup`, which is sent there anyway. Is there a way for somebody else's to get in?
- 9 in the run: a file that has a view or an index with such a name in it.
- What the build's errors and warnings say of a value in the step, a secret among them.

## Tester

Break each numbered point in turn and see a test go red. In particular: a refused `create` that leaves its table; a goal checked on another small app's `Setup`; a dropped `where`; a saved step after a column is gone; `["*"]` against a named list; a build that opens the app's own file.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
