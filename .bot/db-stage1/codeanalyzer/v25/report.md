# v25: run 7, the end, second round (code `41b8105e9`, against `761d3a40c`)

**Verdict: FAIL**
**Next bot: coder**

v24's findings are fixed. What blocks is small: a reopen allocates 33 KB more, for a second link check that isn't needed.

## Findings (by pattern)

### 1. A step on a closed database allocates 33 KB more (bench, blocking by the speed-record rule)
`PLang/app/module/db/code/sqlite/medium/file.cs:48-49` and `:56-65`, pattern 12 (one question, one answer).

| "A step on one that was closed" | HEAD | `761d3a40c` |
|---|---|---|
| run 1 / run 2 | 2.8 ms, 213.2 KB / 2.7 ms, 213.2 KB | 2.6 ms, 180.1 KB / 2.6 ms, 180.1 KB |

The lowest rows on record are 180.0 KB. The coder's summary gives the reopen's time (2.8 ms), not its bytes.

**Its part:** `Open` asks the gate to look at the four places twice, once in `Witness` and once for the connection,
right after each other. With the witness's look taken out, a reopen is 180.2 KB. A program with more users than 64
reopens on ordinary requests.

**Fix, tried and reverted:** look once, then open both.

```csharp
foreach (var place in all) asker.Filesystem.Look(place);
// the witness, when there is none, then the connection: both Open(_place.Absolute, …)
```

With it: 2.9 ms (one run), 180.2 KB; `DatabaseMovedTests` 27, `DatabaseFileTests` 51, `SqlConnectionTests` 26, none
red (the link tests among them). `Make` calls `Witness` too and needs its own look. The look still comes right before
SQLite opens by name.

### 2. That the program's own database was there is kept twice (small, same commit)
`Sqlite.cs:29, 83, 225, 258` and `sqlite/this.cs:76`, smells: stored twice, creative name.

`_closed` (a set, written as a dictionary of `true`) and `database.IsAgain`, which is copied from it at birth, then
set to false from outside by `Setup`, while `_closed` still says true.

- **Dead:** `|| each.Value.IsAgain` in `Remove` (`:225`). `IsAgain` is true only when `_closed` has the name already,
  and nothing takes a name out. Broken: `DatabaseMovedTests` 27, none red. It goes.
- **Shape, proposed and not tried:** one set, asked where the answer is needed: `Missing` asks it, `Setup` takes the
  name out of it. `IsAgain` and its initializer in `Find` go. Name the set for what it holds, not for how it got there.
  Every cell of 169's table must stay green.
- `_witness` / `Witness()` (`medium/file.cs:23, 56`) is named for its role too. It is a connection.

## v24's findings

| v24 | Now |
|---|---|
| 1. Replaced while a statement runs: a write lost | Holds. One connection per file that is only asked; `Same`, `Turns`, `IsMoved(TimeSpan)` are gone |
| 2. `data` closed, then deleted: empty file, wrong error | Holds, also after a second start (see finding 2 for the shape) |
| 3. Four guards no test needs | Two are gone (`IsGone`, `TryRemove`), two have tests by the coder's word; not broken again by me |
| 4. 0.2 KB more a step | Gone: select 15.5 KB, insert 40.6 KB |
| 5. Names, braces | Done |

**Deletion test on the new guards** (`DatabaseMovedTests`, each reverted): the check after `Open` 2 red; the pool's
flag when an open fails 5 red; `IsAgain = false` 1 red; `|| IsAgain` none (finding 2).

## Checked and holds
- Order in the pool: the witness is opened before any connection and closed after the last one. A moved file's journal
  is emptied before each of its connections closes.
- `End` can't wait on its own run for ever: waiting for a connection reads others' half-read answers to their end.
- Locked core: **no added member**. The production diff is inside `module/db`.
- Return early and the other OBP smells: nothing else new in the diff.

## Bench (planghost, i5-11300H, 8 cpus, load 2.5 to 3.0), `db`, A B A B against `761d3a40c`
| | HEAD | `761d3a40c` |
|---|---|---|
| Insert step, `data` | 91.1 / 89.5 us, 40.6 / 40.5 KB | 90.5 / 91.2 us, 40.8 KB |
| Select by id, step | 38.3 / 37.4 us, 15.5 KB | 39.8 / 38.7 us, 15.7 KB |
| `users/5` insert, said | 57.4 / 61.2 us, 16.4 KB | 61.2 / 57.4 us, 16.6 KB |
| First write, new user | 5.5 / 4.9 ms, 423.1 / 420.7 KB | 5.0 / 5.1 ms, 449.8 / 447.5 KB |
| One open holds | 16.2 KB, 192.4 KB, 4 files | 16.1 KB, 177.0 KB, 3 files |
| **A step on one that was closed** | **2.8 / 2.7 ms, 213.2 KB** | 2.6 / 2.6 ms, 180.1 KB |

One open costing 15 KB and a file more is the witness, and the coder says why. The rest holds or came down.
`request` wasn't run: the diff is in `module/db` alone. The rows are here and not in `record.md`.

A cached step's key: `Fingerprint` didn't change since v24's measure (0.2 to 0.5 us, 408 B).

## Not run
The full suite (the coder's gate on `fafb06e11` stands: 21 reds, 20 stubs and one that was red before the run),
`Tools/ObpScan`, Windows, two processes on one file that is replaced.

## Still the architect's (from v24)
A backup copied over the file with `cp` isn't seen; only a move is. The coder's summary says the same.
