# v19: run 6, v18's findings answered. PASS (tester next)

Code at `95f9c3f1a`. Patterns: one question, one answer, on the element; the value answers, or says it can't.

## v18's findings

| # | finding | now |
|---|---|---|
| 1 | a view over a dropped table stopped the build | fixed |
| 2 | `create index` and `drop` wrote `table` | fixed; `columnschange`'s setup rebuilt, no `create`/`alter`/`drop` `.pr` under `test/` has `table` |
| 3 | which list an action goes to said twice | fixed: `Reads`, `Writes`, `Changes`; `Setup` is done by the run's `Change` |
| 4 | names | fixed |
| 5 | two walks through a step's code | fixed: `action.list.Every`, also replacing `pick/list`'s |
| 6 | one time limit for all of `Setup` | fixed, no test |

**Mutations** (each reverted, tree clean), `BuildStepTests`, 46 tests:
- no dropping of views in `schema.Named`: 3 red;
- no skipping of an unreadable view in `schema.Table`: 4 red;
- no early answer for a change in `this.Build.cs`: 2 red (`create index`, `drop`).

**Probes** (throwaway test, deleted): views with functions, a recursive query, `json_each`, a window, `sqlite_master`
all build. A view over `pragma_table_info` is refused when read ("unsafe use of virtual table"). `create table … as
select` is refused in `Setup`, which is why I also found no SQL that reaches `SqlTooSlow`.

## Small, not blocking

1. **`this.Build.cs:113-114`: "can't say the columns" skips the upsert check.** It returns before `NothingUnique`. With the
   views gone the one way there I found is a column named `plang_none` (the name a rename goes to): a table
   `users(id, name, plang_none)` lets an upsert by `name`, not unique, build, with `ColumnsUnknown`. It warns, so nothing is
   silent. A name no program can have would close it.
2. **`goal/step/action/list/this.cs:87`: `Within(action)`** reads only the action's own `Action` and `Child`. It is the
   action's member (`action.Every`), not the list's (stray helper).

## Pass 1b

Glued name no; creative name no; naked collection no; middleman no; cross-file lock no; stored twice no; split lifecycle
no; flat copy no; raw hand-off no; stray helper **yes** (2); broken seal no; opened box no; clr leak no; late stamp no;
envelope no; fork no (the type switch in `Reads`/`Writes`/`Changes` is SQLite's own list per action, the one place);
eager placement no; second answer no; verb+noun no; runtime code for tests no; write on a shared object no.

Return early: held in what was touched. Root cause: the view fix is at the producer (`schema`), and a rename's error is no
longer read as "not named".

## Locked core

No member added to a locked surface by this round. The one new public member, `action.list.Every`, is on `goal/step`, which
isn't on the list.

## Bench (planghost, i5-11300H, load 1.4-3.1; rows in record.md)

The db rows are v18's: insert 40.6 KB, by id 15.6 KB, update 23.7 KB, lists 42.1 / 61.9 MB.

| | v18's code, same sitting | v19 |
|---|---|---|
| root birth | 10.38 ms, 2253 KB | 10.35 / 10.36 ms, 2252 / 2244 KB |
| root request | 3736 KB | 3733 / 3733 KB |
| sub birth / request | 39 / 209 KB | 39 / 209 KB |

v19 adds nothing. v18's row had 3722 KB for that same code, so 3722 against 3733 isn't the code's. The first v19 run read
12.28 ms birth at load 3.1; two more read 10.35 and 10.36.

**Root birth over the parent (2227 KB):** the coder's reason is one table of the type list growing once more (`_classes`,
`type/list/this.cs:235`), some 18 KB. It is a field of each type list, so each root app pays it, not "once in a process";
a process has one root app as a rule. A reason is given, so it doesn't block.

## For the architect (not blocking)

- **A join with `using (…)` or `natural` leaves a column, or a whole table, out of the `.pr`** (coder, in the backlog; I
  didn't see it in v18). That is short of points 19 to 21 for SQL that is right. Nothing reads `table` yet. It wants a
  choice before something asks which steps touch a table.
- An insert still costs some 4 ms in a build (backlog). The build cost wasn't measured again.

## Not done

No full suite and no `plang --test` (the coder's gate and the builder's run are on this code). Security's points are
security's.
