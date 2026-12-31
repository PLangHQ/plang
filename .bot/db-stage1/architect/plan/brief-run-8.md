# Run 8 of stage 1: row ids, how many databases are open, and deleting one

Three things in the running program, C# alone. For everyone in the chain: coder, codeanalyzer, security and tester. The builder isn't in it: all the build says about data sources, and the words the llm is taught, is run 9 (175). Nothing is merged, and docs and the auditor aren't in it.

**Read first:** `start.md` beside this file, "Data sources" under stage 1 (`delete data source` and how many are open), and its tests 26c, 26d and 26e. The decisions are in `../summary.md`: 169, 172, 173, 174. Run 7 is read by the architect and stands (1e0bf3532); this run also takes the last finding of its tester (v28).

## What the developer sees

```plang
DeleteAccount
- delete data source users/%user.id%
- write out "Your data is gone"
```

- The person who runs the program is asked `Delete the database users/5 and everything in it? It can't be brought back. (y/n)`. On `y` it's gone. On `n`, no answer, or nobody there, the step stops with `PermissionDenied` and nothing is deleted.
- A busy site is as fast with 10,000 users' databases open as with 64, as long as the server has memory.
- `- set %!db.setting.open.max% = 1000` says the most that may be open.

## Coder

Tests first, each seen red.

### 1. Two programs don't give the same row id (174, tester v28)

`ManyWhoComeFirst_SetItUpOnce(2)` is red 16 to 30 times in 100: two root apps in one process each have a counter, the same number for the process, and a counter that starts at 0 in every millisecond. Two real programs on one database have the same fault when their numbers are the same modulo 1,024: then any two rows made in the same millisecond collide.

- **No static.** One counter for the OS process, as the tester tried, would hide the test's case, leave the two real programs, and be a static that changes (no statics but constants).
- `sqlite/id/this.cs`: the ten bits are a number by chance, taken when the counter is made (`Random.Shared`), instead of the machine's name and the process's number.
- When a millisecond begins that is later than the last id's, the counter starts at a number by chance under 2,048. In the same millisecond, or when the clock is set back, the next is the last one and one more, as now. Not a new number by chance at each id: two programs that make many would both climb to the top and meet there.
- So two programs that each make a row in the same millisecond have the same id about once in two million, and then the insert stops with `ValueExists`: nothing is overwritten. The class's summary says "Every row made in this process gets its id from the one there is", which isn't so: say what holds.
- Tests: `ManyWhoComeFirst_SetItUpOnce(2)` 100 times in a row, none red; the ids of one counter grow, also from many threads at once and past 4,096 in a millisecond.

### 2. Memory decides how many databases are open (173)

Today `Trim` closes down to 64, one at a time, while it holds the provider's lock. Measured by the architect on SQLite alone, 2,000 users coming at random: about 600 requests a second with 64 kept, and more than 59,000 when none is closed. With 10,000 open a select and an insert were as fast as with 64.

- **Up to 64, nothing is asked.** From then on, each time one more is opened, it's asked how much of the server's memory is in use, by every program on it. While a fifth or more is free, none is closed. Else the one used longest ago that nobody uses is closed for the one that was opened.
- **Where the number comes from:** `GC.GetGCMemoryInfo()`. `MemoryLoadBytes` is what is in use on the machine at the last collection, and `HighMemoryLoadThresholdBytes` where .NET begins to clean harder, 90% by default, both of the container's memory where there is one, by the docs. So "a fifth free" is `MemoryLoadBytes` under 8/9 of the threshold. `TotalAvailableMemoryBytes` isn't it: it's the collector's own limit where one is set. All are 0 before the first collection: with no answer it stays at 64. Check these on .NET 10 here, in a container with a limit too if you can, and say what you saw. If they aren't what the docs say, choose what is, and say why.
- **SQLite gets its limit at the same moment** (`raw.sqlite3_soft_heap_limit64`): what it has now (`raw.sqlite3_memory_used`) and what is free above that fifth. It then keeps fewer pages by itself. 200 databases of 4 MB, read whole, held 414 MB with no limit and 113 MB with one of 100 MB, at the same speed.
- **`%!db.setting.open.max%`**: the most that may be open; not set, memory alone decides. It never makes more stay open than memory allows. A number under 64 holds too. What has no whole number of 1 or more is refused when it's set. Its class lies as `debug/setting/length` does.
- **Nobody else waits while one is closed.** The one to go is chosen under the lock and closed outside it, by the step that opened one more. A step that asks for a database while it's being closed waits for that and then opens it; it doesn't spin, and it never sees SQLite's "busy" (SQLite answers that to an open while the last connection is being closed; seen in the probe).
- One that is in use is never closed. No timer. A step on a database that is open pays nothing more than today.
- Tests are 26e. For "less than a fifth free" run a process of its own with .NET's own `DOTNET_GCHighMemPercent` set low, so no code is there for a test's sake.

### 3. `delete data source …` (172)

`db.remove`, an action beside `db.source`: `Name`, as `db.set` has it. `start.md` has all it does; in short, and in this order:

1. The name is found and its values are taken, once: what is asked about is what is deleted.
2. Refused, and nobody is asked: `data`; one with no setup goal, since somebody else made it (its message points to `delete file`); in a setup goal, and in `Setup`.
3. Not there: `DatabaseMissing`, and nobody is asked.
4. The question, through `context.Actor.Permission.Ask`. Its answer is handed on whole when it isn't a yes. Never `output.ask`, and no setting turns the question off.
5. From here nobody comes to it. The steps that are on it are waited for as `End` waits, five seconds at most, then `DatabaseBusy`: nothing is deleted, and it can be used again.
6. Its files go: `data.sqlite` and the three SQLite has beside it, and its folder when it's empty then. `users/5/mail` is another database, in a folder inside, and stays. With a `path` said, the files alone, and the gate is asked as for any step's file. Deleting goes through the path's own verbs.
7. Who waited for it finds none there, and a write makes a new, empty one. The data source stays in the app's list.

- A run that has an unread answer of its own on that database: what holds before any db step holds here, it's read to its end first (112).
- A build asks nobody and deletes nothing.
- If only some of the files can be deleted, the step says so with the error of the one that stayed. `data.sqlite` goes last, so a new database is never opened beside an old journal.
- Tests are 26c and 26d, and: two who delete the same one at once; a write that comes while the question waits; another program that has it open (its next write finds the file gone, 169).
- 13b is a plang test and needs the builder: run 9.

### 4. Small

- `DatabaseMovedTests`: a `[Timeout]` on those that can hang (tester v28).
- `if (_isMoved) throw` in `Take` (`connection/list/this.cs`): no test sees it go. A test that needs it, or take it out.
- The moved-link tests are for Linux: say so with `RunOn(OS.Linux)` (codeanalyzer v28).
- `scratch` goes in `Apart` in `BuiltGoalWalkTests`, as a folder for throwaway apps.
- Two programs on one folder, or `cp` over an open database (security 14, codeanalyzer v24): nothing is built. The docs will say that a database is replaced with its programs stopped.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name. The 20 stubs stay red (18 in `BuildCheckTests` for run 9, 2 in `SelectReadingTests` for stage 3).

## Codeanalyzer

- The bench's part `db`. New row, through plang's own door: more users than 64 coming at random, one select and one insert each, against the same on 1e0bf3532. A step on a database that is open must not have moved, in time or bytes.
- What the question about memory costs at an open.
- `Sqlite.cs` read whole: who holds the lock, and for how long.
- **A finding that changes no production code and hides no fault goes in your report with a pass.** The coder takes it with what the next reviewer finds. Run 7's end used up its five rounds partly on such ones.

## Security

- 3: every way a database can be deleted that the person wasn't asked about: a name whose value changes while the question waits, a link put in its place, a folder swapped, an answer that a step or an event gives.
- 3: who can delete another user's. The name is the step's to choose, as it is for a write; say if a delete needs more.
- 2: one user who makes many others wait, or fills the server's memory.
- 1: an id is no secret and isn't meant to be. Say if anything takes it for one.

## Tester

Break each numbered point in turn and see a test go red. In particular: the question left out, or asked after the wait; the order of the files; the folder taken with `mail` in it; the lock held while one is closed; the limit that closes one in use; the counter that starts at 0.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.

## Measured for number 2

By the architect, 2026-12-30: a probe in the scratchpad on planghost, SQLite 3.53.3 alone with no plang, 8 threads, load 7 to 16, two connections for each database:

| Open at once | Insert, median | Select, median | Files |
|---|---|---|---|
| 64 | 0.041 ms | 0.047 ms | 324 |
| 1,000 | 0.053 ms | 0.044 ms | 5,004 |
| 10,000 | 0.040 ms | 0.047 ms | 50,004 |

2,000 users coming at random, each request one select and one insert, two rounds:

| Kept open | Requests a second | Median |
|---|---|---|
| 64, closed one at a time (as `Trim` does, under the provider's lock) | 585, 630 | 12.9, 12.3 ms |
| 64, closed side by side | 1,557, 1,573 | 5.2, 5.2 ms |
| 1,000, closed side by side | 2,331, 2,652 | 3.9, 2.1 ms |
| 2,000, none closed | 59,565, 73,847 | 0.09, 0.09 ms |

- So how many are open costs nothing in time, only memory. What costs is a close and an open for each request, which any limit under the number of users at once brings.
- **The 209 KB for each are of a nearly empty database.** One with 4 MB in it is 150 KB in SQLite when one row was read and 2.1 MB when all were: SQLite keeps up to 2 MB of pages for each connection, and a database may have 16. So a number of databases says little about memory.
- Whoever closes one outside the lock has to keep a step that asks for it meanwhile waiting: SQLite answers "busy" to an open while the last connection is closed (seen in the probe).
