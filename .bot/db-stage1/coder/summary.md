# db-stage1, coder: v20 (run 7, data sources in a running program)

Code: a270da138. The gate: `v20/gate-tests.md`. The brief: `../architect/plan/brief-run-7.md`, the coder's points 1 to 33.

## What this is

A program has more than one database. `create data source` in `Setup` says what one is, `set data source` picks it for a goal
and all it calls, and a user's database is made and set up by the first write to it.

```plang
Setup
- create data source users/%user.id%, setup goal UserTables

AddOrder
- set data source users/%user.id%
- insert into orders, product=%product%
- select * from products in data source data, write to %products%
```

It is C# alone. What the build says of it, the teaching and the plang tests are run 8.

## How it is made

Each db action hands itself to the app's data sources, which find the one it is on and hand it to that one's kind of database:

```csharp
public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source) => database.Insert(action, source));
```

- **Where the list lives:** `app.goal.list.Setup.source` (internal, `module/db/source/list`). Setup's steps make the data sources,
  so its owner is Setup, and nothing new stands on `app`. It is loaded by the first who names one that isn't `data`.
- **Which one a step uses** is asked when it runs: `Of(context)` in that file goes outward over the call stack. What `set` lays
  there is `db.set`, a value in the frame's `property`, with its place (the step and action it was said in).
- **The name** is `db.name` (`source/name`), its parts `source/name/part`. The parts become a folder in `code/sqlite/folder`.
- **The setup goal** runs by `goal/setup/run`, which is Setup's too. Who keeps the marks is handed to it (`goal/setup/IMark`).
- **The provider** (`code/Sqlite.cs`) holds the open databases, and knows no goals. The data source knows no SQLite.
- **`call`:** no new member. `property` now lies among the frame's items, so `GetItem` asks for it without making one.
- **The formal reader** answers a name that is none (`user-%id%`, `5`) as an error. It let it through as an exception.

New names: `db.source`, `db.set`, `source.list`, `source.name`, `name.part`, `source.set`, `set.list`, `sqlite.folder`, `IMark`.
The surface moved in the db module alone, pinned by decisions 96 and 41. The decider's pins didn't move.

## Measured

planghost (11th Gen i5-11300H), a Release build, `TieredPGO` off, `BENCH_DB=source` (a new part of the bench) and `step`. No row
was written to `record.md`.

| On a database that is open | `users/5`, said in the step | `users/5`, set above | `data` |
|---|---|---|---|
| insert | 65 us, 20 KB | 50 us, 15 KB | 51 us, 15 KB |
| select by id | 43 us, 15 KB | 30 us, 10 KB | 28 us, 10 KB |

- **The walk out through ten goals:** 30.0 us, against 28.2 us for the same step alone: 2 us and 0.6 KB for all ten.
- **First write for a new user** (the file, two tables and an index, the row): 5.2 ms, 444 KB.
- **First read for one nobody has written for:** 1.6 ms, 254 KB. The setup goal's three steps run in memory for it. SQLite alone
  takes 0.3 ms, by the brief.
- **What an open one holds:** 16 KB in .NET, 177 KB in SQLite, 3 files. **The limit is 64:** 12 MB and 192 files, where a process
  often may have 1,024. A step on one that was closed takes 2.6 ms.
- **`data` in a program with no data sources:** insert 87.0 us, 40.7 KB (run 6's row: 84.5 to 85.3 us, 40.6 KB); select by id
  38.8 us, 15.6 KB (35.5 us, 15.6 KB). Measured once.
- **For codeanalyzer:** `request` and `start` come out higher today than v19's rows, and run 6's code does too. Side by side, twice
  each: a request 888 and 893 us at 34c4702d1, 901 and 878 us with this, in fewer bytes. `setupafter` was 19.0 and 19.6 ms there,
  24.3 and 21.3 ms with this (20.2 ms in two runs of its own). That may be one or two ms more; I didn't find where they'd come from.

## Mutations

Each was put in, seen red and taken out again: 8 (uncoded), 11 (the goal's frame alone), 12 (no place), 13 (a walk that makes a
`property`), 16, 17 (the app alone as the key), 20, 21 (one in use is closed), 23 (saved step by step), 26 (the variables in the
name aren't set), 29 (kept in memory), 32 (no 256 MB). For 12 one test alone goes red: `AParallelCall_KeepsWhatItWasCalledWith`.
The brief's other points have tests, and weren't mutated.

## Settled here, smaller than a question

**The name**
- `%x%` alone could also be `data`, so it is refused as a data source's name.
- Two data sources with one path are refused.
- `create data source` again with the same written parts takes the old one's place.
- A variable in the step where the data source has a written part finds nothing: `%kind%/5` isn't `users/%id%`.
- A value can be 64 characters and still stop as too long: 64 letters that take two bytes each are over 255 in the coded form.
- A bad name in a `.pr` stops when the step is read, before it runs.

**Which one a step uses**
- An event's goal finds a name with a variable by what the variable holds when the event's goal asks.
- A program can write in a frame's `property`. What isn't of `set`'s form is refused, and its parts are judged as a step's.

**The database**
- The look for a file that differs in capitals (28) is only for a path a step gave. The names among the app's stores are plang's
  own, always in small letters.
- One of the app's own that is open is found by its name without asking the gate again. A path a step gave is asked each time.
- A question for a permission when a database is opened ends the step as an error.
- The 256 MB is counted for each answer, and may be passed by one row.
- Whoever holds the place to write for more than five seconds gives the others `DatabaseBusy`.
- **When a user's folder is deleted while the program runs,** connections that are open go on writing to the file that is gone, and
  nothing says so. It isn't decided; the brief asks security to look at it.

**In a test** a data source with no setup goal is never there: a test keeps nothing on disk, and plang makes none.

## What's left

- **`scratchdb/`** is where it was, not opened and not deleted. `NoBuiltGoalIsRefused` is red for it, here only.
- Run 8: the build's part. The 18 stubs in `BuildCheckTests` are its, and the 2 in `SelectReadingTests` are stage 3's.
- The bench's part `source` has no row in `record.md`; codeanalyzer writes the first.
