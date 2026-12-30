# db-stage1, coder: v19 (run 6, the build knows the tables; its first review fixed)

## What this is

A build makes the app's tables in memory from `Setup`, checks every db step's SQL on them, shows them to the writer, and
writes in the `.pr` what a step touches. So a column that isn't there stops the build and not the program, and `user` in the
words becomes `users`.

```plang
Start
- select everything from user where the age is larger than 10, write to %grown%    / select * from users where age > @age
- select birthday from users, write to %user%                                     / stops, and names the columns users has
```

```json
{"name": "Sql", "value": "select name from users where phone = @phone",
 "properties": {"table": {"users": {"read": ["name", "phone"]}}}}
```

## What the review found, and what changed (v19, b4a392e26)

1. **A view over a dropped table stopped the whole build.** A view that can't be read is no longer among the build's tables, and
   only a step that reads it stops. It stays in the database, since a later step of `Setup` may make its table again. The
   columns an insert names are looked for with every view out of the way, undone after, and a column that can't be given
   another name is "can't say" and never "not named":

```csharp
// before: a rename SQLite refuses was skipped, so the insert seemed to name nothing
if (!await Rename(name, None)) continue;
// now
var renamed = await Rename(name, None);
if (!renamed.Success) return renamed;      // Named answers null: the .pr says nothing, and ColumnsUnknown warns
```

   The tests showed one more of the same: beside a view that joins `using (id)`, an insert's `.pr` left out `id`. Fixed by it too.
2. **`create index` and `drop` say nothing they touch** (point 22), nor does any step of `Setup`.
3. **One place says what an action does here**: `Reads`, `Writes` and `Changes` in `sqlite/this.cs`. The run and the build go by
   them, and an action in none of them is one the database can't say anything of. A step of `Setup` is done in a build by the
   same `Change` as in a run, so the build now refuses what would change plang's own table too.
4. **Names:** `_action`, `_named`, `IsShown`, `sql.In`; the second `Empty` is gone.
5. **`action.list.Every`** walks all the actions in a code. It replaces the two walks in `source` and the one `pick/list` had.
6. **Each step of `Setup` has its own 5 s.** One that takes longer is told on every step that asks for the tables.

No test for: 6, a rename that fails now that the views are gone, and an action the database doesn't know. I found no SQL that
gets there and is fast to test.

**The 21 KB more at a root app's birth** (measured again: parent 2,229 to 2,234, now 2,241 to 2,261): some 18 of it is one table,
the type list's classes by .NET type (`_class`, a `ConcurrentDictionary`). Run 6's classes take it past a size where it grows
once more and copies its nodes. It is no action's cost, it is paid once in a process, and a sub app doesn't pay it. By
sampling 3,000 births on each side. Left as it is: the type list is locked, and nothing at run time gets faster by it.

**For the architect:** a join with `using (…)` or `natural` leaves its columns, and at times the whole table, out of the `.pr`,
since SQLite doesn't say them. It was so in v18. In the backlog, with two ways to answer it.

## What was done

All 31 points of the coder's part. The code is in 34b71df42 and b4a392e26; the gate is in `v19/gate-tests.md`.

- **One check.** Every db action hands itself to `source` (`module/db/source/this.Build.cs`), which answers `Validate` and
  `Build`. `module/build` and `goal` never ask whether an action is a db action.
- **The provider's one member**, `IDatabase.Schema`, answers an `ISchema`: its tables, and what an action touches. 8 and 28
  ask the same object. SQLite's is `module/db/code/sqlite/this.Build.cs`.
- **A goal's Setup** is `app.build.Setup.Of(goal)` (`module/build/setup/this.cs`): the nearest folder up.
- **A saved step** is judged at the first `%goal.IsCached%`, when its goal's turn comes.
- How a build judges SQL is in `Documentation/v0.2/build-checks.md`, "SQL".

**Pins:** the surface golden (`build.table`; a table's `first`, `last`, `random`, `all` are no members of it, 151). The decider's
first message didn't move; its stage 2 pin did, by the option `build.table`.

## What it costs (planghost)

- **A run:** the new part made the `Sql` slot's copy 136 B and some 40 ns dearer. Every other slot cloned an empty bag for the
  same 136 B, and no longer does (`type/property/this.cs`, `Data`). So a step with `Sql` and `Value` takes the 496 B it did, one
  with more slots takes less, and one with `Sql` alone 136 B more. Measured on the slots alone, not by the bench.
- **A build with 30 tables and 100 db steps:** selects, updates and deletes cost no more than 100 `set` steps, within what the
  measure swings. 100 inserts cost some 430 ms more, 4.4 ms each, and about the same in a build where nothing changed, since
  saved steps are judged again. That is more than the brief's "some milliseconds" for a program that is mostly inserts; a way
  to lower it is in the backlog.
- **A build with no db step** makes no database. It wasn't timed against the parent commit.

## Settled here, smaller than a question

- A `create` in `Setup` is done in memory and undone when it is checked, with a limit of 5 s and 64 MB.
- A `create` under an `if` is refused by the build.
- An `insert` in `Setup` followed by a `not null` column passes the build, though a run with a row there stops.
- A saved step with no `table` in its `.pr` is kept when its SQL fits, so the builder builds `test/` with `cache=skip`.
- A table or column whose name is over 64 long or has control characters isn't shown to the writer.
- `insert or replace` on a table that points to itself with `on delete set null` isn't caught by 12.

## With the real model

In a throwaway app, by the two keys: the first run ended with the expected `MissingLlmKey`, the second built `CheckKeys`. The
three steps the brief shows did what it says, a changed `Setup` step warned, and a second build built nothing.

## What's left

- **`/workspace/plang/scratchdb` is still in the coder's container and must be deleted by somebody who may.** It is my throwaway
  app. Its `.data` holds the two LLM keys in plain text; git ignores that folder, and nothing of `scratchdb` is committed. My
  delete was refused by the permission rules, and I didn't go around them. Until it is gone `NoBuiltGoalIsRefused` is red there,
  and nobody should run `git add -A` in that clone.
- **`test/plan/db/module/db/setup/columnschange`'s `setup.pr` is to be built again by the builder**, whose `test/.data` has the keys
  (mine takes none: `SettingSignatureInvalid`). Its `drop` still has `table`. By the code any build opens that step again by itself.
- The 18 stubs in `BuildCheckTests` that are run 7's.
