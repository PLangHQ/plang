# db-stage1, coder: v48 (the guard costs nothing where nobody guards)

**What this is.** The guard of v47 worked out for each row that goes whether it is replaced, also where no event is before an update.

**What was done.** The hook's table works it out once, and only when it guards an update. A statement keeps its tables itself, and the schema asks SQLite one
question for a table, not four. What is stopped and what goes through is the same.

```csharp
// before: the answer was made for every row, asked for or not
case raw.SQLITE_DELETE when table.Guard(IsReplaced(table, database)) is { } moment:
// now: the table asks, when an event is before an update of it
case raw.SQLITE_DELETE when table.Guard(database) is { } guarded:
```

**Next.** Codeanalyzer and security, then the tester (point 10) and docs.

**To know.** `v48/result.md`. The gate: `v48/gate-tests.md`.

# db-stage1, coder: v47 (a before update event can't be gone past)

**What this is.** Security found that `insert or replace` rewrites a row past a `before update` event, and that `set rowid = 9` changes the id past one on
the column `id`.

**What was done.** The hook that SQLite tells of each row stops one that makes room for another, on a table with a `before update` on it or on a column.
`rowid` is the column it stands for.

```
- before name in users is updated, call CheckName
- execute "insert or replace into users(id, name) values (1, 'Bjorn')"   stopped: UpdateGuarded, write insert or update
- execute "insert or replace into users(id, name) values (2, 'Carl')"    a new row: goes through
```

**Not done.** Security's 25 (a text of invalid UTF-8 changed to another): more than a few lines, the reason is in `v47/result.md`.

**Next.** Codeanalyzer and security look at this, then the tester (point 10) and docs.

**To know.** `v47/result.md`. The gate: `v47/gate-tests.md`.

# db-stage1, coder: v46 (a variable the answer drops is refused again)

**What this is.** v45 made the build count the variables written inside a path. It counted too much: a variable the step writes on its own and inside a
path could be dropped from the answer with no word.

**What was done.** `Cover` (`PLang/app/goal/step/this.Validate.cs`) doesn't count one inside a path that the step writes itself. The walk is the
variable's own now, `variable.Inside`.

```
- set %seen[%i%]% = %i%
variable.set(Name=%seen[%i%]%, Value=true)   built in v45, refused now: %i% is in the step but not in your answer
variable.set(Name=%seen[%i%]%, Value=%i%)    builds
```

**Next.** Codeanalyzer again, then security.

**To know.** `v46/result.md`. The gate: `v46/gate-tests.md`.

# db-stage1, coder: v45 (a variable inside a path is one the answer says)

**What this is.** The build checks that an answer has the variables the step names. It didn't look inside a path, so an event on the data source each user
has could not be built from words.

**What was done.** `Cover` (`PLang/app/goal/step/this.Validate.cs`) reads the variables written inside a path too, in the step and in the answer.

```
- after insert into items in data source users/%user.id%, call Changed
%!db.source["users/%user.id%"].table["items"].on.insert%   was refused, builds now
%!db.source["users/%name%"].table["items"].on.insert%      refused: %name% isn't in the step
```

**Next.** Codeanalyzer again, then security. The builder can measure the per-user step from words.

**To know.** `v45/result.md`. The gate: `v45/gate-tests.md`.

# db-stage1, coder: v44 (a build refuses only what can never bind)

**What this is.** Since the events on tables, a build refused `after insert into %name%`: a variable isn't set at build, and any error on the way refused the step.

**What was done.** What a name is asked of says whether it can ever be there (`on/IRefusing.cs`): the tables, columns and data sources know it at build.
Any other hop that reaches nothing is a warning, and so is one with a variable in it.

```
%!db.table["itmes"].on.insert%   refused: There is no table itmes in ...
%!db.table[%name%].on.insert%    built, with the warning EventUnreached
```

**Next.** Codeanalyzer again, then security.

**To know.** `v44/result.md`. The gate: `v44/gate-tests.md`.

# db-stage1, coder: v43 (events on tables, after the review)

**What this is.** Codeanalyzer failed v42 on five points in the events on tables, and asked where 1.3 KB for each open database came from.

**What was done.**

- **A saved event** on a table of one data source comes back on that one. It came back on every one, so a goal got another database's rows.
- **A table and a column** refuse the moments no row comes to (`on.start`), at build and at run.
- **An event on a goal that is built later** is a warning again, so a first build goes through.
- **A table changed by another program** between the look and the run has its two tests.
- **One member** (`IsOn`) asks whether an event is bound.
- **An open database** holds 17.4 KB, from 18.1. The rest of the growth has its reason in `v43/result.md`.

```csharp
// before: kept by its name alone, and read back as the table of every data source
internal Source? Source { get; }
// now: the name Setup writes, kept with a saved event
[Store] public Source? Source { get; }
```

**Next.** Codeanalyzer again, then security (finding 1 is in its area).

**To know.** `v43/result.md`. The gate: `v43/gate-tests.md`.

# db-stage1, coder: v42 (`%!db.source%` is the data sources)

**What this is.** An event can be on a table in one data source. For that `%!db.source%` had to be the data sources, and not the action that makes one (208).

```plang
- after insert into users in data source shop, call InShop users=%!data%
```

```
%!db.source["shop"].table["users"].on.insert%   the event's path
%!db["source"].on.start%                        an event on the action, by brackets
```

**What was done.** The door in `module/this.cs` looks for the module's node before its actions, and `db/source/list/this.cs` is the item it finds.
Nothing else in the core. A moment on the data sources, or on one of them, is refused at build and at run, with what to write instead.

**Next.** The builder: the teaching of `on.event`, and the 14 plang tests, which have no `.pr` yet (`builder-handoff.md`). Then the review.

**To know.** `v42/result.md`. The gate: `v42/gate-tests.md`.

# db-stage1, coder: v41 (events on tables)

**What this is.** A goal can run when a step inserts, updates, deletes or selects rows of a table, or changes or reads a column. It gets the rows, as they are and
as they were. The plan is `../architect/plan/brief-events.md`.

```plang
- after phone in users is updated, call PhoneChanged users=%!data%

PhoneChanged
- write out "%users.name%: %users!old.phone% is now %users.phone%"
```

**What was done** (c9a4a33c1, cffba38cd).

- **The path:** `%!db.table["users"].column["phone"].on.update%`. `db/table/` has the nodes, found by the one door in `module/this.cs` (202).
- **The events of a step:** `db/event/this.cs`. It is made only when somebody listens (209), and is what a database is handed; null when nobody does.
- **The rows:** `db/code/sqlite/hook/`, SQLite's preupdate hook, set only around a statement that something listens to.
- **As they were:** `!old` on `table` and on its rows (`type/table/`, internal members only).
- **At build:** an error on the way of an event's path refuses the step, and names the tables or columns there are.

**What is not done.** `%!db.source["shop"].table[…]%` came in v42 (208). The builder has the teaching of `on.event` and the 14 plang
tests, which have no `.pr` yet (`builder-handoff.md`).

**To know.** What it costs, and what may surprise: `v41/result.md`. The gate: `v41/gate-tests.md`.

# db-stage1, coder: v40 (events on tables: stopped on a question)

**What this is.** The run that builds events on tables (`../architect/plan/brief-events.md`): `after phone in users is updated, call PhoneChanged`.

**What was done.** Only reading, one throwaway test, and the plan (`v40/plan.md`). No production code and no test is changed.

**The verdict is `question`** (`v40/verdict.json`). 202's door is for a name that is none of a module's actions, and `source` is an action of db. So
`%!db.table["users"]%` can be given a path by it, and `%!db.source["shop"].table["users"]%` can't. The brief says to stop when it takes more than that door.

```
%!db.source%             -> the action "create data source"
%!db.source["shop"]%     -> nothing: the action is asked for "shop"
```

**Next.** An answer on A, B or C in `v40/plan.md` (A is proposed: brackets on an action ask the module's node of the same name), and then the plan there is
built from its first point. What is easy to get wrong is in the brief, and what SQLite does is in v39, below.

# db-stage1, coder: v39 (what SQLite's preupdate hook does; stage 1 is below)

**What this is.** Events on tables are to be built on `sqlite3_preupdate_hook` (201). SQLite's pages don't say all it does, so a test shows it first
(`../architect/plan/brief-events.md`, point 1). Nothing else of the events is built: that waits for Ingi's answer on 202.

**What was done.** `PreupdateTests` and its connection `Told` in `PLang.Tests/Modules/App/Modules/db/` (c383938e9), 47 cases, green. Each row and the costs: `v39/result.md`.
runtime2 is merged in (b85d8be8e). No full run was made, as the task said.

**The verdict is `question`** (`v39/verdict.json`). Two rows don't hold: a `delete` with no `where` prepared before the hook tells of nothing, and the values
(a computed column that isn't stored has none; a whole number in a `real` column is an integer in an insert, and as an added column's default).

**Next.** The architect and Ingi decide on the computed column; then points 2 on.

```csharp
db.Run("update t set n=8");   // half real as (n/2.0) virtual
// a select gives: 1 4.0 8 'a'
// the hook tells: 1 <25> 7 'a' => 1 <25> 8 'a'
```

# db-stage1, coder: v38 (run 12 and its end: a transaction stops the build, and a data source's name stands by itself)

Code: b0b0e4f66, 4c7b3531e, and ad015e068 for the run's end. The gate: `v38/gate-tests.md`. Stage 1 as a whole is below, for somebody new to it, and
run 11 after that. Runs 1 to 10 are in this file's history and in `v1` to `v35`. The plan is `../architect/plan/start.md`, the decisions are in
`../architect/summary.md` (1 to 198).

# Run 12

## What the developer sees

| The step | The llm answers | Now |
|---|---|---|
| `begin transaction` | SQL that begins one | the build stops: `There are no transactions yet: each step is saved by itself. Take the transaction out of the step.` A run says the same |
| `select price from sale in the database` | `Source="data"` | the build refuses the answer: `your answer writes "data", which the step doesn't` |
| `select price from sale, in data source shop/main` | `Source="shop"` | the same, with `"shop"` |
| `insert into log, line=%data%` | `Source="data"` | the same, with `"data"` |
| `select price from sale, in data source shop` | `Source="shop"` | built, as before |

## What was done at the run's end

1. **SQL that begins or ends a transaction or a savepoint is refused as what plang doesn't have yet** (198), under every action. The act says
   itself why it's refused (`Refusal` in `allow/act/this.cs`), so the build and the run say the same. The key stays `SqlRefused`. In an app with no
   `Setup` the build still says first that `Setup` is missing. That the llm writes such SQL for a step in any language is the builder's teaching.
2. **A `/` or a `%` beside a data source's name makes it a piece of another one** (193).

The 16 new test cases were red first.

## What was done before that

1. **A data source's name counts as said only as whole words** (193), in the step's check (`goal/step/this.Validate.cs`), and only for a name. A
   letter, a digit or `_` beside it, in any language, makes it a piece of another word. A comma, a quote, a full stop, a space or the end of the
   step may stand there.
2. **`create index on users, email` has a plang test,** `test/plan/db/module/db/setup/AnIndexIsUsed`, built by the builder. Without the index every
   select still answers right and only gets slower, so it asks SQLite how it would find the row: by the index, or by reading the whole table.
3. **Not in the brief: a test of runtime2's that this branch made red.** `ALateSuccess_IsCached_WhenTheDeadlineIsOutermost` worked for 300 ms under a
   deadline of 100 ms, and on a busy machine the deadline came too late. The suite with the db tests in it was red three times of three, though
   not in run 11's gate; run once without them, under the same load, it was green. Its work now ends when the deadline has passed. I take it
   for the size of the suite, which is not proven: no db class alone brings it out, and by reading the db code holds no thread for long.

```csharp
// before: a piece of any word would do
Text.Contains(name, OrdinalIgnoreCase)
// now
Regex.IsMatch(Text, $@"(?<![\w/%]){Regex.Escape(name)}(?![\w/%])", …)
```

## For the architect: found, and not taken

- **A name in the middle of a variable still counts as said:** `%order.data.total%` lets `Source="data"` through, since a full stop may stand beside
  a name. By reading the rule; not tried.
- A step in a language written with no spaces is left as it is, as the brief says.

New names: `Names`, a local function in `Cover`; `Refusal` on an act, internal to the db module. No locked surface is touched. Smells looked for in
the diff: fork, second answer, stray helper, creative name.

## Next

The builder: `builder-handoff.md`.

# Stage 1 as a whole, for somebody new to it

A plang program has a database, SQLite, with nothing to install or to set up.

```plang
Setup
- create table products, columns: name(text, not null), price(number)
- create data source users/%user.id%, setup goal UserTables

UserTables
- create table orders, columns: product(text, not null)

Start
- insert into products, name="Mouse", price=10
- set data source users/%user.id%
- insert into orders, product="Mouse", write to %id%
- select * from products in data source data, write to %products%
- write out %products.name%
```

- **What is set up, once.** `Setup` runs at the app's start, each step once in the app's whole life. A data source's setup goal (`UserTables`)
  runs on each of its databases when that one is first written to, and a step added later runs when that database is next used. What a
  step changed in a database is saved together with the mark that it ran.
- **Which database a step is on:** the one it says; else the nearest `set data source` on the call stack; else `data`, which is `Setup`'s.
- **The llm writes the SQL, and it isn't trusted.** A variable in the SQL is refused: a value is a parameter. Each action has a list of what its
  SQL may do, and SQLite says what a statement does, so SQL that deletes is refused under `select`. The build makes the tables in memory,
  tries each statement on them, and writes the tables and columns it touches into the `.pr`.
- **plang makes a row's id** before the insert. **A select answers a `table`**, whose rows are read when they're asked for, or one row.
- **`delete data source` asks a person first,** and no step can answer for them.

## Where it is

| Under `PLang/app/module/db/` | |
|---|---|
| `select.cs`, `insert.cs`, … | the actions: `query`, `select`, `insert`, `upsert`, `update`, `delete`, `execute`, `create`, `alter`, `drop`; and for data sources `source` (create), `set`, `remove` (delete) |
| `source/` | a data source: its name (`name/`), the app's list of them (`list/`), which one a step is on (`set/`) |
| `code/IDatabase.cs` | what a database answers. `code/Sqlite.cs` is the only one so far |
| `code/sqlite/this.cs`, `list/` | one database, its setup and its connections; the ones that are open |
| `code/sqlite/allow/` | what the SQL of each action may do |
| `code/sqlite/statement/` | one statement: values in, rows out |
| `code/sqlite/medium/` | where a database is: a file, memory, a build's memory |
| `code/sqlite/mark/`, `id/`, `folder/` | which setup steps have run; a row's id; the folder, which only its owner can open |
| `touch/`, `schema/`, `*.Build.cs` | what the build knows and refuses |

Outside it: `type/table/` with its `row` and `column`; `goal/setup/` (`Setup` at the start); `goal/step/this.Validate.cs` (what a step doesn't say).
Tests: `PLang.Tests/Modules/App/Modules/db/` and `test/plan/db/`. What the llm is taught: `os/system/modules/db/`. Speed: part `db` of
`Tools/Bench/run.sh`.

**Not in it:** events on tables, SQL from a file (stage 2), transactions (stage 3), other databases (stage 4), a history of changes.

# Run 11

## What the developer sees

| The step | Now |
|---|---|
| `insert into log, line=%line%`, and the llm adds `Source="shop"` | the build refuses the answer: `your answer writes "shop", which the step doesn't` |
| `insert into notes, body=%secret%`, which `encrypt` made | the step stops: `The value of @body is encrypted, or has an encrypted value in it, and decrypt can't open what a database gives back. Decrypt it before this step, or save it in a .plang file.` |
| `insert into notes, body=%logo%`, a picture from `read` | its bytes are saved |

## What was done, by the brief's points

1. **runtime2 is in** (c37cb067b). The choices that are neither side's as it was:
   - `actor/context/this.cs`: runtime2's values made at the first ask; `Setup` stays out of it, as we had it.
   - `goal/setup/this.cs`: ours, reading its goal through runtime2's `_goals.Read(file, stat, context)`, one look at the disk.
   - `type/item/content/this.cs`: both sides' facts beside each other (`!sender`, `!encryption`; a csv's `!count`).
   - `type/item/setting/this.cs`: runtime2's `Fill`, our `IsSetting`.
   - Three `handlepermissiondenied.pr` are runtime2's whole. Both goldens are made again. The surface golden differs from runtime2's by this
     branch's own lines alone: the table, row and column types, `db`, and `build.table`.
   - `on.cache` was read: the key is worked out in the clause's own attempt, and the data source is still a part of it.
     `DataSourceStackTests` holds that.
2. **A data source's name the step doesn't say is refused** (188), in `Texts` of `goal/step/this.Validate.cs`, where every other text is. The
   name is judged whole and in any case: `users/%user.id%` has to stand in the step. Its variables are judged where all variables are.
3. **What a database gets,** in `ValueInTests`:
   - **What `encrypt` made was lost.** The column got `app.module.crypto.type.encryption.Secret`, the name of a C# class, and no error. In a
     dict its characters were saved, and `decrypt` doesn't open those. Now the step stops, also when it's in a dict, a list or a form's field.
   - **A picture was lost the same way.** Its bytes are saved now, and come back as `binary`.
   - Any other value with no text of its own (an encryption key) was lost too, and stops the step.
   - These held already: what came encrypted and opened by itself is saved open; characters like `%user.id%` from outside are saved as they are;
     a variable that somebody else sent stops the step; a file is saved as its content.
4. **The two stubs of stage 3** are out of `SelectReadingTests`; row 35f in `start.md` has them.

```csharp
// Texts, before: only what is of the type text
if (p.Type?.Name != "text" || p.Value is null || …) continue;
// now: a name that is no variable too
var isName = p.Value is IName and not variable.@this;
if (p.Type?.Name != "text" && !isName || p.Value is null || …) continue;
```

## For Ingi: what it would take to keep an encrypted value in a database

A type of column that says so, such as `note(encrypted)`. It would hold what a `.plang` file holds, signed by the app, and open as that file does
when it's read. An ordinary text column can't do it: anybody whose text is saved there could write something that looks encrypted. By
reading, it would be one more kind of column in the db module, as `datetime` is, and nothing in the core. I haven't tried it.

## For the architect

- **A url, a header and a program's argument should have the same fault,** by reading: they'd get the class's name of an encrypted value.
  It's in `View.Text`, older than this branch, and in the backlog.
- Still open from before: the type list at a root app's birth; a data source whose step is taken out is there in the run, and the build
  doesn't know it; `TheNonce_IsRememberedForTheWindow` was red once, unexplained.

Smells looked for in the diff: fork, second answer, stray helper, creative name, broken seal, clr leak. `statement/this.cs` names the
encrypted value's type, since only that type needs an answer of its own. New names, all private there: `Form`, `IsClosed`, `Closed`.
No locked surface is touched.
