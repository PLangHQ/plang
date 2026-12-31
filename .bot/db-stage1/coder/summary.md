# db-stage1, coder: v36 (run 11: runtime2 in, and stage 1 is whole)

Code: the merge 8ca48ac4c, and 058e502de after it. The gate: `v36/gate-tests.md`. Runs 1 to 10 are in this file's history and in `v1` to `v35`.
The plan is `../architect/plan/start.md`, the decisions are in `../architect/summary.md` (1 to 192).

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

## Next

The builder: `builder-handoff.md`.
