# db-stage1, coder: v28 (run 7, data sources in a running program, the end)

Code: a270da138, and for the reviews 10df24512, 28f5741fd, e3472c457, fac439302,
80ac2410e, 0abe8bfae (a test), fafb06e11,
95dd830f6, and 4d094ad1b and aaa1df022 (tests). The gate: `v28/gate-tests.md`. The briefs: `../architect/plan/brief-run-7.md` and `brief-run-7-end.md`.

## What tester v27 found, and what was done

No bug: two parts of the plan could go and no test would notice. Tests alone, no production code changed.

| Finding | Test | Red without its line |
|---|---|---|
| 1. A goal called in parallel on another actor is on `data` (15) | `AGoalCalledInParallelOnAnotherActor_IsOnData` | 1 |
| 2. A step under a setup that names its database (24) | `ASetupGoalsStep_MayNameItsOwnDatabase` (`users/5`, `users/%user.id%`), and `AnEventsWriteWhileItIsSetUp_IsPartOfIt` where the event's step names it | 3 |
| Found here: the same from a goal the setup calls on another actor | `AGoalItCallsOnAnotherActor_MayNameItToo` | 1 |

## What codeanalyzer v25 found, and what was done

| Finding | Done |
|---|---|
| 1. A step on a database that was closed allocated 213 KB, 180 before | Fixed, as it proposed: the four places are looked at once, and then both connections are opened. 179.7 KB, under the lowest row on record (180.0). `Make` looks for itself |
| 2. That the program's own database was there was kept twice | One set of names in the provider, `_program`: `Remove` puts one in, `Setup` takes it out, `Missing` asks. `IsAgain` is gone, and the dead `or` with it. A database has the name it is found by (`Name`), so `End` doesn't search |
| 2. `_witness` is named for its role | `_connection`, opened by `Connect` |

- **Each guard was broken again,** since the code round it is new: `Setup`'s part 1 red, `Remove`'s 4, the look in `Open` 4.
- **The look in `Make` has its test since v26's review:** `ANameThatBecameALink_IsNotMadeWhereItLeads`, whose link leads to a name inside
  the app, so the gate has nothing against it. Red without the look: SQLite makes the database where the link leads. On Linux only, as
  the look is.

## What codeanalyzer v24 found, and what was done

| Finding | Done |
|---|---|
| 1. A file replaced while a statement runs: a write lost, old rows read | Fixed, as it proposed. A file database keeps one connection that runs no statement (in `medium/file.cs`) and is only asked whether the file has moved. Each new connection asks it before it reads anything. Red before |
| 2. `data` deleted after it was closed gave `DataSourceUnfit` and an empty file | Fixed: the provider keeps the names of the program's own that were there, when it closes one. Red before |
| 3. Guards no test needs | Each has one now, and I took each out to see it go red. `IsGone` is gone, and so is `_made.TryRemove`: no test needed it |
| 4. 0.2 KB more a step | Gone: insert 40.6 KB, select 15.5 KB, as in run 6. The lambdas are static |
| 5. Names, braces | `Closed()` is `Close()`, `_made` is gone, `Lay` has no loose `else` |

- **What the extra connection costs:** 15 KB and one more file for each open database: 192 KB in SQLite (177 before) and 4 files (3), so
  the 64 that may be open hold 13 MB and 256 files. The first write (5 ms) and a reopen (2.7 to 3.0 ms, 2.6 before; 180 KB) are about as they were.
- **What stays:** who comes while a long statement still runs on the old file waits for it, five seconds at most, and then gets
  `DatabaseBusy`. Nothing is lost, and with the file where it was nobody waits.

## The end of run 7: what was built

**1. No write answers success and is lost** (169). A user's folder is deleted, or a backup is put in its place, while the program runs:

```plang
- insert into orders in data source users/5, product="hat"
```

| The database | Its file is gone | Another file is there |
|---|---|---|
| `users/5` | made anew, set up, and the hat is in it | opened, set up where it lacks, and the hat is in it |
| `data` | `DatabaseMissing`: start the program again. No file is made | opened, and the hat is in it |
| somebody else's | `DatabaseMissing` | opened, and the hat is in it |

- **SQLite is asked** (`HAS_MOVED`, by an import of our own) when the step has the place to write, and once more before a transaction
  is saved. So a list, or a setup goal, whose file goes halfway is done again whole, and isn't half there.
- **The steps on the old one end on it.** A select that is half read gets its old rows to the end. Whoever comes waits for them, five
  seconds at most, and then gets `DatabaseBusy`.
- **Not in the brief, found by trying it: the old journal.** SQLite finds `data.sqlite-wal` by its name. With only `data.sqlite`
  replaced, the next connection read the *old* rows, none of the backup's, and called the database whole. A restart would have done the
  same. Now plang empties the old journal before the new file is opened, and also when it closes a database, so a program that ends
  leaves nothing in it.
- **A read doesn't ask,** as decided. One that needs a new connection finds out all the same, since that would open the new file beside
  the old. **If each read asked, it would add 0.75 us and no memory to a select by id** (28 to 38 us). A write pays that now; a list, twice.
- Once a write has found that `data` is gone, a read of it says `DatabaseMissing` too, not that there is no such table.

What it doesn't see:
- **A file that is written over where it lies** (`cp backup.sqlite data.sqlite`): to the disk it is the same file, so SQLite can't say it
  has moved. Run by codeanalyzer: the next insert says ok, and after a restart the old rows and the new one are there, without the backup's.
  `mv`, or a restore while the program is stopped, is the way. It is the architect's whether the docs say so.
- The microseconds between the question and the save.
- Windows: nothing was run there. By reading, a file SQLite has open can't be deleted or replaced on it.

**2. A key that can't say which database is none.** `Part` throws, and `Fingerprint` answers its error; the step stops with the one it
has without `cache`, and its `on error` is asked.

**3. `SetItem(source!)`** is `Lay`, which says that none takes away what an earlier try laid. A frame has no way to be rid of an item, so
a `null!` with that said beside it is still there; without it, `call` needs a new member.

**4. `scratchdb/` is deleted**, not opened, nothing copied from it.

One test changed what it asks: `AFileThatBecameALink_IsNotOpened`, for the database's own file, is now about the first open. After that,
the connection that is open says first that the file isn't there any more. `AUsersFolderSwappedForALinkInUse_IsRefused` holds the rest,
and is as it was.

## Three that stand as built (171)

**1. A third thing now lies on a frame: the data source a step wrote in.** The brief's line for the reviewer names two, `set` and
the setup's run. Without it an event's goal can write in another user's database, which point 15 forbids:

```plang
AddOrder
- insert into orders in data source users/%id%, product=%product%
/ an event after the step calls a goal that sets %id% = 2 and then inserts: that one is on users/1 too
```

Only the action lays it, as it runs, on its own frame and the step's. A step that names none lays nothing. `call` has no new
member. The rule for its events:

| The event runs | It is on |
|---|---|
| after the action, or anywhere later in the step | the one the step wrote in |
| before the action | the one the name says at that moment, for the event alone. The step asks again for itself |
| before, and the name can't be told yet | what holds where the step stands (`set data source`, else `data`) |

So a step that sets `%id%` itself and then inserts writes where it does without the event, while a line the event's goal logged
before it is in the old user's database.

**2. A retry works the name out again. codeanalyzer would have kept the first one, and I had it so.** A retry reads all the step's
values again. With the first try's data source kept, `insert … product=%user.product% in data source users/%user.id%` wrote
user 2's row in user 1's database, when what `on error` calls had changed `%user%`. A test shows it
(`ARetriedStep_IsOnWhatItsNameSaysThen`).

**3. `Setup` and a name with a variable.** codeanalyzer asked for a choice: refuse such a step, or keep its mark in the app's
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
- **Such a step runs once for the app, not once for each database.** If its name says another one at a later start (a variable
  from the environment), it isn't run there.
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

## What the last reviews (security v11, codeanalyzer v22) found, and what was done

| Finding | Done |
|---|---|
| security 10. A kept answer is given to another user | Fixed: the key has the data source's name and values. Four ways, red before: said in the step, `set`, a setting (found here), a cached `call` |
| security 11. A deleted folder | Built now, 1 above |
| security 12, 13. A read runs the setup each time; one big row | In the backlog |
| codeanalyzer: an event's catch took every error | Only values that can't be told are caught. A before-event of a step on a data source nobody made now stops with `DataSourceNotFound`; its goal wrote in `data` |
| codeanalyzer: a retry whose name can't be told kept the first try's | It takes it away |

And from v21:

| Finding | Done |
|---|---|
| 1. A before-event decides which database the step writes to | Fixed, by codeanalyzer's rule, above. Six cases, red before |
| 2. A retried step keeps the database of its first try | Changed: it asks again, above. An event before the second try does too |
| 3. A `Setup` step with a variable in its name runs once for the app | As it is, above |
| A root request takes 24 KB more | Told by its parts below |
| Small | The names: the record `said` is gone, the frame holds the data source itself; `Said` and `Came` are `Of` and `Event`. The long line is split |

An event after a step with a loop is on what holds where the step stands: the loop's items are each on their own.

## Measured

planghost (11th Gen i5-11300H), a Release build, `TieredPGO` off, run 6 (34c4702d1) and this by turns, the mean of three:

| Step on `data` | Run 6 | Now |
|---|---|---|
| insert, four values | 85.4 us, 40.6 KB | 86.4 us, 40.6 KB |
| insert, no values | 19.7 us, 5.8 KB | 20.3 us, 5.8 KB |
| select by id | 36.0 us, 15.6 KB | 37.7 us, 15.5 KB |
| an insert in a loop | 95.0 us | 95.1 us |

One tree moves by up to 2 us between its own runs. The brief says `data` costs what it did, so this is the architect's to accept.
**What is left, timed in a select in v21, 1 us of it:**
- **0.3 us: the option `Source`** on each db action, asked of the settings and the defaults when the step leaves it out. Any
  option costs this (decision 96).
- **0.3 us: finding the data source,** the walk out over the frames (three here) for `set`, a setup or an event.
- **0.3 us: the database is held while the step is on it,** so that it isn't closed under it (the limit of 64), and is asked
  whether it is there and set up.
- **0.1 us: whether a setup runs here,** which refuses a step on another database.

Run 6 had a small lookup of its own that isn't taken off here.

**A root app takes 24 KB more a request** (codeanalyzer's rows, 3,722 to 3,746 KB). 17 KB of it is at the app's birth, counted at
the places that allocate it, against run 6:
- **9.4 KB: three types** in the type list, some 3.1 KB each: `db.name` (what `Source` holds), `db.set` (what `set` lays on a frame)
  and `db.source` (a row in the app's store).
- **3.0 KB: two actions** in the module registry, `source` and `set`, 1.5 KB each.
- **4.6 KB: 68 more classes** in the assembly, most of them C#'s own for async methods and lambdas. Each root app goes through all
  4,276 (in the backlog since run 2).

The other 7 KB I didn't find; two births of one tree differ by up to 14 KB. None of the 17 can go while the actions are there.
A request app made from another has none of it.

**A database for each user,** on one that is open, now:

| | `users/5`, said in the step | `users/5`, set above | `data` |
|---|---|---|---|
| insert | 53 us, 16 KB | 49 us, 15 KB | 48 us, 15 KB |
| select by id | 33 us, 12 KB | 30 us, 10 KB | 28 us, 10 KB |

- The first write for a new user takes 5.1 ms, the first read for one nobody has written for 1.7 ms, and a step on a database that
  was closed 2.7 to 3.0 ms, 180 KB. An open one holds 16 KB in .NET, 192 KB in SQLite and 4 files, so the 64 that may be open hold 13 MB.
- A request app: 886 us, 245.8 KB, as before.

## How it is made

Each db action hands itself to the app's data sources, which find the one it is on and hand it to that one's kind of database:

```csharp
public Task<data.@this> Start() => Context.App.goal.list.Setup.source.Do(this, static (database, action, source) => database.Insert(action, source));
```

- **Where the list lives:** `app.goal.list.Setup.source` (internal, `module/db/source/list`). Setup's steps make the data sources,
  so its owner is Setup, and nothing new stands on `app`. It is loaded by the first who names one that isn't `data`.
- **Which one a step uses** is asked when it runs. The one it says is `Of(action, name, context)`; with none, `Of(context)` goes outward over the call
  stack. What `set` lays there is `db.set`, a value in the frame's `property`, with its place (the step and action it was said in).
- **The name** is `db.name` (`source/name`), its parts `source/name/part`. The parts become a folder in `code/sqlite/folder`.
- **The setup goal** runs by `goal/setup/run`, which is Setup's too. Who keeps the marks is handed to it (`goal/setup/IMark`).
- **The provider** (`code/Sqlite.cs`) holds the open databases, and knows no goals. The data source knows no SQLite.
- **`call`:** no new member. `property` lies among the frame's items, so `GetItem` asks for it without making one.

New names, all private or internal. From the reviews, in `source/list`: `Event`, `Says`, `IsFixed`, `Written`, `Named`, `Lay`. From the end:
`IsMoved`, `Moved` (medium), `Connect` (file), `Lost`, `End`, `Release` (pool), `Checkpoint` (connection), `Name`, `IsProgram` (database),
`On`, `First`, `Remove`, `Missing` (provider).

## Settled here, smaller than a question

**The name**
- `%x%` alone could also be `data`, so it is refused as a data source's name.
- Two data sources with one path are refused.
- `create data source` again with the same written parts takes the old one's place.
- A variable in the step where the data source has a written part finds nothing: `%kind%/5` isn't `users/%id%`.
- A value can be 64 characters and still stop as too long: 64 letters that take two bytes each are over 255 in the coded form.
- A bad name in a `.pr` stops when the step is read, before it runs.

**Which one a step uses**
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

**In a test** a data source with no setup goal is never there: a test keeps nothing on disk, and plang makes none.

## What's left

- **For the architect, security's 14 (low):** two programs on one folder, and the database's file replaced alone while both run. A row the
  other one wrote in the new file is lost, though it was answered as done. Security's advice: say that a database file is replaced
  with its programs stopped, as for `cp`.
- A cached `call` whose goal reads a variable it isn't passed: to Ingi, for a branch of its own (170).
- What the question costs an insert is 3 to 9 us by codeanalyzer's bench, against the code before it. I didn't run the two by turns.
- `cp` over an open database, for the docs (above).
- `run.sh` writes the rows for the part `source` now; codeanalyzer ran it whole.
- Run 8: the build's part. The 18 stubs in `BuildCheckTests` are its, and the 2 in `SelectReadingTests` are stage 3's.
