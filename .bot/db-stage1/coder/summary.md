# db-stage1, coder: v10 (run 4, a program with a database of its own)

## What this is

A plang program can have a database. `Setup.goal` makes its tables, and `insert` and `select` work on the database `data`,
the only one so far. Setup's steps run once in the app's life, before the app's own goal.

```plang
Setup
- create table users, columns: name(text, not null)

Start
- insert into users, name="Anna", write to %id%
- select * from users where id=%id%, return 1, write to %user%
```

```csharp
// an action hands itself on whole; the data source finds its kind of database by name
public Task<data.@this> Start() => new source.@this(Context).Insert(this);
```

## What was done

- **Actions:** `module/db/{select,insert,create}.cs` → `db/source` → `db/code/IDatabase.cs` → `db/code/Sqlite.cs`. The file is `.data/.db/data/data.sqlite`, made at the first write. In a test it's in memory, one per test. `%!db.setting.synchronous%` is `normal` or `full`.
- **Setup:** `goal/setup/this.cs` and `goal/setup/run/this.cs`, started in `Launch`. A db step saves its mark in the transaction its work is in; any other step is marked in the app's store after it. `IsTolerableError`, `context.Setup` and `test/app/setupgoal` are gone, and `SetupRunTests` replaces the old `SetupTests`.
- **Rows half read:** a run has one open answer at most. It lies on the goal's frame, which disposes it as it ends. `call/this.cs` has no new member others can call, but `SetItem` now keeps things in a concurrent dictionary, and a frame disposes what lies on it.
- **Points 27 to 30** (`table`, `row`, the columns) are done. A header `@schema` is refused with `ReservedKey`.
- **Teaching** in `os/system/modules/db/`, ten files. The first decider page and the surface are re-pinned: the `db` module, and `Count` on `row` and `table` (decision 124).
- **Two new goals:** `setup/SetupAlone` and `setting/EachSaveWaits`. They aren't built, and nothing of `db` has run from a built goal yet. See `builder-handoff.md`.

Gate: `v10/gate-tests.md`. No new red; 38 fewer stubs.

## The numbers (planghost, against run 3's row)

| | run 3 | now |
|---|---|---|
| insert, from C# | 3.8 us, 1.2 KB | 4.1 us, 1.4 KB |
| one row by its id, from C# | 4.4 us, 1.9 KB | 4.6 us, 2.1 KB |
| insert, a step | - | 86 us, 43.8 KB |
| one by id, a step | - | 47 us, 18.7 KB |
| 10,000 inserts, a step | - | 914 ms, 450 MB |
| sub birth / sub request | 41 KB / 211 KB | 39 KB / 212 KB |
| root birth / root request | 2,147 / 3,611 KB | **2,194 / 3,657 KB** |

**What a step adds to an insert,** worked out from other steps measured beside it, so each part is approximate:

| Part | Cost |
|---|---|
| Reading the four values out of the step's dict. `set %x% = {...}` with the same dict costs this too, with no database (backlog) | 47 us, 33 KB |
| A step and its action (`set %x% = %name%`) | 9 us, 5 KB |
| The statement | 4 us, 1.4 KB |
| The rest of the action, not broken down further | 26 us, 4 KB |

- **The root's 47 KB more** is probably the new classes, which `module.Discover` reads through reflection at each root birth (backlog; run 2 added 22 KB that way). I haven't measured it by its parts. Sub apps don't pay it.
- The 0.2 KB more from C# is probably the second async method the public `Run` goes through. The insert action doesn't take that way.
- The bench's "First of the rows" is now of a two-row select, so its time can't be compared with earlier rows.

## For the reviewers

- **`handle`, `connection` and `list` grew, against the brief's expectation:** 329 to 451 lines, 63 to 143, and 124 to 184. The transaction, plang's own statement list, `synchronous`, the time limit and the wait for a connection came in.
- `insert or replace` can delete a row that SQLite never names to the list (decision 87).
- A step with several db actions is marked with the last one. A db action in a loop, or in a goal Setup calls, is marked by the store after it, so a crash between the two runs it again.
- A variable set in Setup stays in Setup.
- A view with no end and very large values can use much memory within its five seconds.
- `SQLITE_MISMATCH` comes out as `DatabaseFailed`; `ValueRefused` may fit better.
- The provider keeps the databases of sub apps in other folders open for as long as the root lives.
- `alter table users rename to plang_setup` isn't named by SQLite, so run 5 has to refuse it itself.
- The type list still shows `first`, `last`, `random` and `all` for `table`, the same flaw `.count` had. Decision 124 names only `count`.
- `%t!count%` on a csv that can't be read is empty instead of an error (backlog).
- `os/system/modules/db/Builder/llm/{GetDataSourceForStepSystem,MethodSelectionSystem}.llm` are v0.1's. I found no user of them and left them.

## What's left

The builder builds the nine goals. After that, the reviews of run 4.
