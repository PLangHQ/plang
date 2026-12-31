# v24: run 7, the end (code `761d3a40c`, production `fac439302`, against `e3472c457`)

**Verdict: FAIL**
**Next bot: coder**

Two cells of 169's table don't hold. Each was run through plang's own door with a throwaway test (removed).

## Findings

### 1. A write answers success and is lost: the file is replaced while a statement is running (major)
`PLang/app/module/db/code/sqlite/connection/list/this.cs:80-96` (`Same`), pattern 12 (one question, one answer).

`Same` asks the pool's other connections whether the file has moved, and only those not in a statement can answer.
After 20 ms of no answer it **goes on and opens the new file beside the old one's `-wal`**.

Run: `users/5` with five rows; a select that takes a few seconds; `backup.sqlite` (one row) moved over `data.sqlite`
(the "replaced alone" case); a second run while the select is still going.

| | the second run answers | after a restart |
|---|---|---|
| reads | ok, the **old** five rows | `backup` |
| inserts `next` | **ok**, old rows and `next` | `backup` (`next` is gone) |

Both halves of the brief fail: a write is lost, and somebody who came after got the old database. The new tests stay
green because no statement in them runs for 20 ms while a connection is opened.

**Fix at the root:** the question mustn't depend on a connection being idle. One connection per file database that runs
no statement and is only asked. `Same`, `Turns`, the delay, `IsMoved(TimeSpan)` and its `bool?` then go. It must still
open when the file hasn't moved, also while others run long. Raising `Turns` is not the fix. Measure what the extra
connection costs beside "one open holds" (16 KB + 177 KB, 3 files). This fix is proposed, not tried.

**Test:** the run above, with the insert: the second run has `backup` or stops, and its row is there after a restart.

### 2. The program's own: a write leaves an empty `data.sqlite` and sends the developer to a user's database (major, narrow)
`PLang/app/module/db/code/Sqlite.cs:29, 83, 161, 196` (`_made`), smell: stored twice.

`_made` is written only in `Ready`, which a step's read or write reaches. `Setup` on a start where all is marked goes
`Setup(source)` → `database.Setup`, and never `Ready`.

Run: start, start again, 70 users' writes (so `data` is closed, `Most` = 64), delete `.data/.db/data/`, insert:

```
DataSourceUnfit: The SQL doesn't fit the data source data, which the step is on. It fits users/%user.id%:
say it in the step, in data source users/%user.id%.        (data.sqlite is there now, empty)
```

The table says `DatabaseMissing`, "start it again", and no empty file. `TheProgramsOwnFileIsGone_AfterItWasClosed` passes
because `Started()` has written to `data` first.

**Fix:** the smallest is to record it in `Setup(source)` too. Better, if it keeps every cell: no `_made` at all, `data`'s
file is made only under a `Setup` run (which the call stack already says), so nothing is remembered in two places. That
changes what a write on `data` says in a program with no `Setup.goal`, so check that case.

### 3. Guards that no test needs (deletion test: all 21 `DatabaseMovedTests` stay green without each)
| Guard | What it is for |
|---|---|
| `sqlite/this.cs:368`, `connection.Lost` in `Setup` | marks of a file that is gone. A write corrects itself anyway: test it or delete it |
| `connection/list/this.cs:242`, `Lost` in `Begin` | the save asks too; this one keeps a transaction's work (a setup goal) from running on a dead file |
| `connection/list/this.cs:172`, `IsGone` | gone, with no other connection to say so |
| `Sqlite.cs:83`, `_made.TryRemove` | a later `Setup` on the same provider (finding 2 may remove it) |

(`Begin` and `TryRemove` were broken in one run.) Red when broken: `Same` (1 test), the journal's truncate (5), `Lost`
before the save (1).

### 4. Every db step is 0.2 KB heavier, selects too (small)
`Sqlite.cs:101-140`: `On` takes a delegate, and `Read` and `Write` make a closure for it on every step. With the file
question switched off the bytes stay, so they are not the question's. Pass the action as state with `static` lambdas, or
say why not.

### 5. Names and shape, in files the branch wrote (small)
- `connection/list/this.cs:110`: `Closed()` closes. `database.Close()` has the same contract and the right name.
- `Sqlite.cs:29` and `:143`: `_made` (files seen to be there) and `Made()` (the delegate that makes one) are unrelated.
- `source/list/this.cs:181-184`: an `if`/`else if` under an `if` with no braces.

## Checked and holds
- `Part` lets its error through and `Fingerprint` answers it (v23's 1). `SetItem` says what is meant, and `GetItem`
  allocates nothing.
- Deleted files and folders, for all three kinds of database, at rest: the coder's tests pass as the table says.
- `On`'s retry: a single statement and a list are all or nothing, so doing it again writes once.
- Locked core: **no added member**. Outside `module/db` only `Fingerprint.cs` changed, in its body.
- v23's 2 and 3 stand as the brief says.

## Bench (planghost, i5-11300H, 8 cpus), `db`, A B A B against `e3472c457`
| | `e3472c457` | `761d3a40c` |
|---|---|---|
| Insert step, `data` | 88.2 / 88.2 us, 40.6 KB | 93.2 / 92.4 us, 40.8 KB |
| Insert, `data` beside users | 48.0 / 47.4 us | 55.8 / 56.3 us |
| Insert, `users/5` set above | 49.1 / 49.4 us | 53.9 / 53.0 us |
| Insert, `users/5` said | 59.9 / 57.7 us | 56.7 / 57.7 us |
| Select by id, step | 39.2 / 38.0 us, 15.5 KB | 39.4 / 38.6 us, 15.7 KB |

- **The select hasn't moved in time.** It grew 0.2 KB (finding 4).
- **The question costs an insert about 3 to 9 us** (the architect's estimate was 1.5). Switched off at HEAD, two runs:
  `data` 47.1 / 47.3, set above 49.5 / 49.2, said 53.6 / 55.3, which is the parent again. Alone in a Debug loop it is
  0.8 us, so why it costs more in a step I don't know. It is the price of 169 and has its reason.
- Reads weren't made to ask, so I have no number for "if reads asked too".

## A cached step's key, no database (Debug probe)
The data source's part is 0.2 us and 408 B at one frame, 0.5 us and 408 B at ten, of a key of about 30 us and 23.7 KB.
Nothing to do.

## For the architect: a backup copied with `cp` isn't seen
`cp backup.sqlite data.sqlite` keeps the file's identity, so SQLite says it hasn't moved. Run: the next insert answered
ok, and after a restart the rows were the old ones and the new one, without the backup's. The old journal wins over the
copied file. SQLite warns of exactly this, and asking "has it moved" can't see it. 169 says "a backup copied back": that
holds for a move, not a copy. I'd leave the code and have the docs say to move the file in, or stop the program first.

## Not run
The full suite (the coder's gate on `fac439302` stands), `Tools/ObpScan` (the files were read whole), Windows (where
`HAS_MOVED` isn't answered).
