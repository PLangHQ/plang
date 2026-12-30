# db-stage1, coder: v14 (run 4, a program with a database of its own, after the review)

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

## After the tester (v13)

Four tests and no production code: a Setup step with two inserts, one with an insert in a loop, a build that runs no
Setup, and a connection that goes back with a transaction open. Each goes red when what it guards is broken.

Security v7 passed with one low, left open: rows read ahead have no byte limit.

## After the reviews (codeanalyzer v10 and v11)

v11 left two names, now `entry` and `path`. The rest is from v10:

- **Setup is found in any case.** `Setup/Setup.goal` never ran on Linux, because `Find` asked for two spellings while `goal.IsSetup` ignores case. Now `Find` looks among the folders and files there are, as a call does. Two setups that differ in case alone stop the start with `SetupTwice`.
- **An insert that adds no row answers empty** instead of an id no row has: `insert or ignore`, `on conflict do nothing`, and an `insert … select` that finds nothing. SQLite is asked how many rows it added. In Setup such a step is still marked, since it ran. `insert.notes.md` says it; no golden moved.
- **Names:** `hasNoSource`, `context` for `asker`, the class `entry` for `held`. In `handle`, a transaction has `Begin`; an answer has `Open`, `End` (read to its end) and `Drop` (the rows left are thrown away).
- `setup` and `schema` ask a value's `Letters` instead of `ToString()`.

```csharp
if (!answer.Success) return answer;
return connection.Changed > 0 ? context.Ok(id.Peek()) : context.Ok();
```

**For the architect, from the review, not touched:** the root app's bytes against run 3 (birth 2,147 to 2,198 KB, request 3,611 to 3,665 KB), a second list in a select that isn't read with `json_each`, and `create`'s warning when it can't be written.

## The second round

- **`Sql` is `[Implied]`** in `select`, `insert` and `create`, so the build takes SQL the step gave in other words. `build-checks.md` says so. No golden moved.
- **An app's database is found once.** The provider worked out the file's path, the mode and the test's name for the database at every step; now it does so at the app's first (`Sqlite.cs`, `_name`). It holds the app weakly.
- **`ASecondSelect_SeesWhatWasWrittenSinceTheFirst`** now checks that the first answer was read whole and that one connection is open. It goes red without the reading.

```csharp
// before: every step made the path and asked for the mode and the test
var file = source.File;
if (source.IsMemory) { ... }
// now
if (_name.TryGetValue(source.App, out var name) && _database.TryGetValue(name, out var there)) return there;
```

## What was done in the first round

- **Actions:** `module/db/{select,insert,create}.cs` → `db/source` → `db/code/IDatabase.cs` → `db/code/Sqlite.cs`. The file is `.data/.db/data/data.sqlite`, made at the first write. In a test it's in memory, one per test. `%!db.setting.synchronous%` is `normal` or `full`.
- **Setup:** `goal/setup/this.cs` and `goal/setup/run/this.cs`, started in `Launch`. A db step saves its mark in the transaction its work is in; any other step is marked in the app's store after it. `IsTolerableError`, `context.Setup` and `test/app/setupgoal` are gone, and `SetupRunTests` replaces the old `SetupTests`.
- **Rows half read:** a run has one open answer at most. It lies on the goal's frame, which disposes it as it ends. `call/this.cs` has no new member others can call, but `SetItem` now keeps things in a concurrent dictionary, and a frame disposes what lies on it.
- **Points 27 to 30** (`table`, `row`, the columns) are done. A header `@schema` is refused with `ReservedKey`.
- **Teaching** in `os/system/modules/db/`, ten files. The first decider page and the surface are re-pinned: the `db` module, and `Count` on `row` and `table` (decision 124).
- **Two new goals:** `setup/SetupAlone` and `setting/EachSaveWaits`. They aren't built, and nothing of `db` has run from a built goal yet. See `builder-handoff.md`.

Gate: `v14/gate-tests.md`.

## The numbers (planghost)

| | run 3 | run 4, first round | now |
|---|---|---|---|
| insert, from C# | 3.8 us, 1.2 KB | 4.1 us, 1.4 KB | 4.1 us, 1.4 KB |
| one row by its id, from C# | 4.4 us, 1.9 KB | 4.6 us, 2.1 KB | 4.4 us, 2.1 KB |
| insert, a step | - | 86 us, 43.8 KB | **75 us, 41.0 KB** |
| one by id, a step | - | 47 us, 18.7 KB | **37 us, 15.9 KB** |
| 10,000 inserts, a step | - | 914 ms, 450 MB | **805 ms, 422 MB** |
| sub birth / sub request | 41 / 211 KB | 39 / 212 KB | 39 / 209 KB |
| root birth / root request | 2,147 / 3,611 KB | 2,194 / 3,657 KB | 2,194 / 3,660 KB |

**What was taken away from every step,** about 6 us and 2.7 KB when measured alone (the whole step fell by 8 to 11 us):

| Part | Cost |
|---|---|
| The file's path (three `Combine`) | 0.8 us, 1.4 KB |
| Asking the mode and the test, which makes a choice each time | 2.6 us, 1.3 KB |
| The test's name for the database, so only in a test | about 2.9 us |

**An insert's step by its parts, now** (75 us, 41 KB, four values):

| Part | Cost |
|---|---|
| Opening the step's dict of values and filling its variables (backlog) | 41 us, 32.5 KB |
| The database's work: the values judged and bound, the statement, the id | 9 us, 3.7 KB |
| The connection and `synchronous` | 0.3 us, 0.1 KB |
| Reading `Sql` out of the step | 1.3 us, 1.0 KB |
| The action around that: its frame, its events, its properties | about 11 us |
| The step around the action | about 6 us |
| **Not found** | about 7 us |

The action and the step share the memory that is left, about 3.7 KB. Their times are what was left over when the parts
inside them were taken off, so they are approximate. A whole `set %x% = %name%` step is 8.6 us, less than the two rows
together, so some of what I put on them may belong with the 7 us. Those 7 us show up only when the dict is opened inside
the action. I ruled out reading, judging and storing the values, then the hour was up.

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

- The reviews of run 4 go on. The builder has built the nine goals.
- The 7 us above, and the dict's 41 us (backlog).
