# db-stage1, coder: v21 (run 7, data sources in a running program, after codeanalyzer's v20)

Code: a270da138, and 10df24512 for the review. The gate: `v21/gate-tests.md`. The brief: `../architect/plan/brief-run-7.md`.

## For the architect: two things to look at

**1. A third thing now lies on a frame: the data source a step said.** The brief's line for the reviewer names two, `set` and the
setup's run. Without it an event's goal can write in another user's database, which point 15 forbids:

```plang
AddOrder
- insert into orders in data source users/%id%, product=%product%
/ an event after the step calls a goal that sets %id% = 2 and then inserts: that one is on users/1 too
```

The name is worked out once a run of the step, by whoever asks first (the step or an event of it), and lies on the action's
frame and the step's. A step that names none lays nothing. `call` has no new member.

**2. `Setup` and a name with a variable.** codeanalyzer asked for a choice: refuse such a step, or keep its mark in the app's
store. I kept the mark in the store, so nothing is taken from the developer:

```plang
Setup
- create data source users/%id%, setup goal UserTables
- set %id% = 1
- insert into orders in data source users/%id%, product='first'
```

At the second start `set %id%` isn't run again, so the third step's name couldn't be told, and every start stopped. What follows:
- If the program dies between the save of the row and the mark in the store, the step runs again at the next start, with no
  value in `%id%`, and stops there.
- If the user's database is deleted, this step isn't run again for it. One written out (`users/5`) is.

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

## What the review found, and what was done

| Finding | Done |
|---|---|
| 1. An event's goal writes in another user's database | Fixed, above. Four test cases, red before |
| 2. `Setup` fails from the second start | Fixed, above. A test, red before |
| 3. A step on `data` costs 3 us more than run 6 | 1 us is left, told by its parts below |
| 4. What a step says was read in two places | One member, `Says(step)` in `source/list`, which asks the action's type (`ISql`) |
| 5. A name in the step is built again each time | The last one made is kept: an insert 68 to 56 us, a select 44 to 34 us |
| 6. A data source can't be widened or removed | In `.bot/architect/backlog.md`, with codeanalyzer's two notes for security |
| The small ones | All done. `run.sh` writes the rows for the part `source`; only its cells were tried, not a whole run |

A sixth case is an event after a step with a loop: the loop's items are each on their own data source, so the step is on none of
them, and the event's goal is on what holds where the step stands.

## Measured

planghost (11th Gen i5-11300H), a Release build, `TieredPGO` off, run 6 (34c4702d1) and this by turns, the mean of three:

| Step on `data` | Run 6 | Now |
|---|---|---|
| insert, four values | 85.0 us, 40.6 KB | 86.2 us, 40.5 KB |
| insert, no values | 19.7 us, 5.8 KB | 20.3 us, 5.8 KB |
| select by id | 36.4 us, 15.6 KB | 37.8 us, 15.5 KB |
| an insert in a loop | 93.5 us | 94.9 us |

One tree moves by up to 2 us between its own runs. **What is left, timed in a select:**
- **0.3 us: the option `Source`** on each db action, asked of the settings and the defaults when the step leaves it out. Any
  option costs this (decision 96).
- **0.3 us: finding the data source,** the walk out over the frames (three here) for `set`, a setup or an event.
- **0.3 us: the database is held while the step is on it,** so that it isn't closed under it (the limit of 64), and is asked
  whether it is there and set up.
- **0.1 us: whether a setup runs here,** which refuses a step on another database.

Run 6 had a small lookup of its own that isn't taken off here.

**A database for each user,** on one that is open, now:

| | `users/5`, said in the step | `users/5`, set above | `data` |
|---|---|---|---|
| insert | 56 us, 17 KB | 50 us, 15 KB | 49 us, 15 KB |
| select by id | 34 us, 12 KB | 30 us, 10 KB | 29 us, 10 KB |

- The first write for a new user takes 5.1 ms, the first read for one nobody has written for 1.7 ms, and a step on a database that
  was closed 2.6 ms. An open one holds 16 KB in .NET, 177 KB in SQLite and 3 files, so the 64 that may be open hold 12 MB.
- A request app: 886 us, 245.8 KB, as before.

## How it is made

Each db action hands itself to the app's data sources, which find the one it is on and hand it to that one's kind of database:

```csharp
public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source) => database.Insert(action, source));
```

- **Where the list lives:** `app.goal.list.Setup.source` (internal, `module/db/source/list`). Setup's steps make the data sources,
  so its owner is Setup, and nothing new stands on `app`. It is loaded by the first who names one that isn't `data`.
- **Which one a step uses** is asked when it runs. The one it says is `Said`; with none, `Of(context)` goes outward over the call
  stack. What `set` lays there is `db.set`, a value in the frame's `property`, with its place (the step and action it was said in).
- **The name** is `db.name` (`source/name`), its parts `source/name/part`. The parts become a folder in `code/sqlite/folder`.
- **The setup goal** runs by `goal/setup/run`, which is Setup's too. Who keeps the marks is handed to it (`goal/setup/IMark`).
- **The provider** (`code/Sqlite.cs`) holds the open databases, and knows no goals. The data source knows no SQLite.
- **`call`:** no new member. `property` lies among the frame's items, so `GetItem` asks for it without making one.

New names this round, all private or internal: `said` (the record on the frame), `Said`, `Came`, `Says`, `IsFixed`, `Written`, `Named`.

## Settled here, smaller than a question

**The name**
- `%x%` alone could also be `data`, so it is refused as a data source's name.
- Two data sources with one path are refused.
- `create data source` again with the same written parts takes the old one's place.
- A variable in the step where the data source has a written part finds nothing: `%kind%/5` isn't `users/%id%`.
- A value can be 64 characters and still stop as too long: 64 letters that take two bytes each are over 255 in the coded form.
- A bad name in a `.pr` stops when the step is read, before it runs.

**Which one a step uses**
- A step that is tried again (`on error, retry`) stays on the data source it said first (by reading, no test).
- An event of an action that names none, in a step where another does, goes outward and doesn't take the other's.
- An event's goal that asks the person something and goes on in a saved run: which data source it is on then isn't tested.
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

- The architect's yes to the two at the top.
- **`scratchdb/`** is where it was, not opened and not deleted. `NoBuiltGoalIsRefused` is red for it, here only.
- Run 8: the build's part. The 18 stubs in `BuildCheckTests` are its, and the 2 in `SelectReadingTests` are stage 3's.
