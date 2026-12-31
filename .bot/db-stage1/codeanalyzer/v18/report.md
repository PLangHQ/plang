# v18: run 6, the build knows the tables. FAIL (coder)

Code at `e0e2dee14`.

## Blocking

### 1. A view over a dropped table breaks the whole build
`Setup`: `create table orders…`, `create view w as select user from orders`, `drop table orders`. SQLite takes all three.
The build then fails at `build.table` for a goal that uses the database, with "The database can't run this SQL: it isn't
written right…", which names no step and no view.

- `module/db/code/sqlite/schema/this.cs:30-31`: `pragma_table_xinfo` of the broken view throws, and nothing answers it.
  `Touch` asks the same `Table()`, so each db step goes the same way.
- **Skipping the view in `Table()` is not enough** (tried, reverted). `Named` (same file) then finds that no column can be
  renamed, since SQLite refuses a rename while a view is broken. `if (!await Rename(name, None)) continue;` takes that for
  "not named", and `build.Insert` (`this.Build.cs:178`) reads an empty answer as "every column". Result: an upsert on
  `(id, name)`, with `name` not unique, **builds** (point 13 gone), and its `.pr` says `"insert":["*"]`.
- Fix: a view that can't be read shouldn't be in the build's database (it can be dropped there: no row, no file).
  Separately, a rename that fails must not read as "the SQL names no column": answer "can't say" (`Table = null`, warning
  18) or stop the step. Tests: this `Setup` builds; an upsert on a column that isn't unique is still refused.

### 2. Point 22: `create index` writes `table` too, not only `drop`
The builder's finding is right and is wider than their report says ("create and alter report nothing"). Probe:
`create index i on users(phone)` writes `"table":{"users":{"read":["phone"]}}`; `drop table orders` writes
`{"orders":{"delete":["*"]}}`.

- Producer: `module/db/code/sqlite/this.Build.cs:91-113`: a setup step goes on into the same "what it touches" tail as a
  statement. Fix there (after `Changed`, answer `Text` and no `Table`), not with an `is ISetup` in `source.Build`.
- `ASetupStep_SaysNothingOfWhatItTouches` (`BuildStepTests.cs:182`) holds `create table` only. Add `create index` and `drop`.
- After it: rebuild `test/plan/db/module/db/setup/columnschange` setup with `--build.setting.cache=skip`.

## To fix in the same round

### 3. Fork / second answer: which list an action goes to is said twice
A run says it by method (`source.Select` → `database.Select` → `_select`). The build says it again by matching names
(`this.Build.cs:11-16`, `Writes`/`Allow`, `.First(each => each.Name == action.Action.Name)`) and again by type
(`:123-128`, `setup switch { create…, alter…, _ => Drop }`). A new action missing from the array throws
`InvalidOperationException`; a new `ISetup` is taken for a `drop`. `Make` (`:54-56`) is a third way: it runs a setup step
with a bare `Do`, while `Changed` runs `Create`/`Alter`/`Drop`. One place in the database should say each action's list
and work, and the run and the build both ask it.

### 4. Names (creative name)
- `this.Build.cs:29` `_done` → `_action` (it holds actions).
- `this.Build.cs:32` `_insert` holds the columns each insert names, in a class whose outer has the `_insert` writer → `_named`.
- `source/this.Build.cs:66` `IsWord` asks whether a name may be shown, not whether it is a word.
- `sql/this.cs` `Alone` and `this.Build.cs:83` `written` (a `sql`): name what they are.
- `build.Empty(statement, …)` beside `@this.Empty(context, work)`: two unrelated `Empty`s in one class.

### 5. Stray helper: `source/this.Build.cs:104-115`
`Holds` and `Is` are two recursions of one question, "is this action somewhere in that code", asked of another class's
tree. One member on the code (`goal/step/action/list`, not a locked surface) answers both.

### 6. `Make`'s limit is shared
`this.Build.cs:48`: one 5 s limit for all the steps of a `Setup`, while `Patience` says it is what one step may take.
`_done.Add` comes before the step runs, so one cut off is not tried again and its table is missing without a word.

## For the architect (not blocking)

- **A read changes the goal.** `goal/this.Item.cs:123-136` overrides `Get` so that the first `%goal.IsCached%` reopens
  steps. It special-cases the member's name, and C#'s `IsCached` answers without judging. It does nothing outside a build
  (no `PriorText`), so no run is harmed. An explicit ask would need a builder action, which is the locked catalog.
- **Cost.** 30 tables, 100 db steps, my measure (planghost, one round, no llm, first build / unchanged build): selects
  557 / 115 ms, the same as 100 `set` steps (556 / 117); **inserts 1024 / 694 ms**, so 4.5 to 6 ms an insert, again on every
  build. No db step and no Setup: 319 / 36 ms (not compared with the parent). More than the brief's "some milliseconds";
  the coder has said so and it is in the backlog.
- **Root birth +21 KB.** See below.

## Bench (planghost, i5-11300H, load 1.9-2.8; rows added to record.md)

| | before | run 6 |
|---|---|---|
| insert step | 40.8 KB | 40.6 KB |
| one by id, a step | 15.9 KB | 15.6 KB |
| list of 10,000 / two foreign keys | 42.1 / 61.9 MB | 42.1 / 61.9 MB |
| update step | 23.9 KB | 23.7 KB |
| root birth (parent 6ee571eb7, same sitting) | 2227 KB | 2248 KB |
| root request (parent) | 3698 KB | 3722 KB (band ±3) |
| sub birth / sub request (parent) | 39 / 212 KB | 39 / 207 KB |

"Before" for the db rows is 461bb9aae. The `.pr`'s new part doesn't show in the steps. The root app grew 21 KB at birth,
and its request grew with it; decision 139 gives some 10 KB for `build.table`, so about 10 KB has no reason yet (inside
birth's ±25 band; one run each side). The coder should say what it is by its parts, or the architect take it.

## Passes, short

- **The check is written once** (`source/this.Build.cs`), and `module/build` and `goal` ask no action whether it is a db
  action. `source.Table` asks by the `db.` prefix, inside db.
- **Locked core:** `build.table` (brief 28) and `table`'s public `First`/`Last`/`Random`/`All` (29) are in the golden;
  the `type/list` and `type/property` changes are private behaviour; `IDatabase.Schema` is the one member the brief allows.
- **105:** no new "is it a dict, a list, a table". `Value="abc"` is refused before `Key`'s `(dict)` cast (probed).
- **`properties.pr`** reads as the builder's own output.
- **Shape smells:** glued name no; creative name **yes** (4); naked collection no; middleman no; cross-file lock no; stored
  twice no; split lifecycle no; flat copy no; raw hand-off no; stray helper **yes** (5); broken seal no; opened box no;
  clr leak no; late stamp no; envelope no; fork **yes** (3); eager placement no; second answer **yes** (3, 5); verb+noun no;
  runtime code for tests no; write on a shared object no.

## Not done

I didn't run the full suite (the coder's gate is the one run) or `plang --test`. Probes were throwaway tests, deleted; the
one mutation was reverted. What a downloaded app's `Setup` can do in a build is security's.
