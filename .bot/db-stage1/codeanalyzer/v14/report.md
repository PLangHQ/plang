# v14 — the database's bench

Code measured: run 4's (`2e22711a3`; production code as `44afba8dc`). planghost, i5-11300H, 8 cpus. Numbers are medians of
six runs; all six and the noise bands are in `Tools/Bench/record.md`.

## The bench

`Tools/Bench/mode/db/`, run by `run.sh` as before, ~40 s, no key, no network. A program in a folder of its own (goals and
`.pr` made in C#), a database in a file, SQLite alone on a file with the same settings. All seven rows of the brief are
there. Kept from C#: `connection.Run` insert and select (splits a step into action and connection), a table's csv, `where`
and sort. The memory-database numbers are gone; their old rows stay in `record.md` under their own heading.

Added beyond the brief: the insert with no `Value` and with written values; a request app and 100-at-once with no database
step, which say how much of a request is the database's.

## Where plang takes much longer than SQLite alone

| # | What | plang / SQLite | The part it goes to |
|---|---|---|---|
| 1 | An `insert` step, four values from variables | 82 µs, 41 KB / 5.5 µs, 3 B | **`Value`**. Connection 9 µs; the step with no `Value` 20 µs, 6 KB; with four written values 56 µs, 21 KB; with four `%variables%` 82 µs, 41 KB. So building the dict is ~36 µs and 15 KB, resolving the variables ~26 µs and 20 KB. |
| 2 | A `foreach` over 100,000 rows that sets one variable | 1.33 s, 803 MB / 0.10 s, 27 MB | **The loop, not the database.** Reading every row is ~0.1 s (see 3); the rest is ~12 µs and 8 KB per row in `foreach` and `set %seen% = %row.name%`. |
| 3 | A goal that selects 100,000 rows and uses the first | 107 ms, 22 MB / 2 µs | **The goal's end.** `connection.Leave` puts it on the goal's frame, and its dispose reads every row never asked for (`handle.Release` → `Finish`), since the variable may outlive the goal. A program pays the whole table for its first row unless it writes `return 1` or a `limit`. A design question for the architect. |
| 4 | 10,000 inserts in a loop | 915 ms, 422 MB / 94 ms | Number 1 per row, plus `foreach`. |
| 5 | One select by id, a step | 35 µs, 16 KB / 2.1 µs | Connection 4.3 µs; the rest is the action and its one-entry `Value` (number 1). |
| 6 | An app's start | 16 ms / 0.17 ms | **plang's start, not the database**: with and without `Setup` it is the same. The first start with 20 `Setup` steps is 38 ms, without 21 ms: ~0.8 ms a step against SQLite's 0.2 (not broken down). |
| 7 | A request app, select + insert | 702 µs, 246 KB / 12 µs | **The app**: with no database step it is 527 µs, 219 KB. The two steps add ~175 µs, 28 KB. |
| 8 | 100 at once | 3,600 a second, p99 10–20 ms / 40,000, 1.8 ms | The app again: 4,400 a second with no database step. None failed. |
| 9 | The first row, inside the goal | 232 µs / 2 µs | Not traced. A one-row select and its write in a tight loop read 72 µs; this one is measured after a 100 ms goal. Only one row is read ahead. |

`synchronous = full`: 445 µs against SQLite's 300; the difference is the step (number 1), the rest is the disk.

## Held memory grows with the number of requests

- **Seen:** request apps outside test mode, as a server's are: 3.2 → 4.5 → 5.8 → 7.1 MB at 0 / 1k / 2k / 3k, ~1.3 KB a
  request. The same slope with no database step.
- **Cause (from a `gcdump`):** 2,000 more requests leave 2,000 more `SqliteConnectionPool`, `…PoolGroup` and
  `…ConnectionStringBuilder`. `app/store/sqlite/this.cs:144` gives each app's store its own connection string
  (`?store=<name>`), `Microsoft.Data.Sqlite` keeps a pool per string, and `ClearPool` closes its connections, not the pool.
- **Bounded by time:** after 420 s of rest it fell from 7.0 to 2.8 MB. So a server holds (requests a second × some minutes
  × 1.3 KB).
- **Not this branch's:** the runtime2 base (`8b03d0c29`) grows the same, 1.5 → 3.1 → 4.3 → 5.4.
- **Why no review saw it:** the `request` part makes its apps in test mode, where the store is in memory and opens none.
- Not traced: what opens a request app's store at all.

## A root app's +48 KB (run 3 `ebf9e5497` → run 4)

**The guess holds, and the price is by action more than by class.**

| | Root birth, KB |
|---|---|
| run 3 | 2,151–2,155 |
| run 3 + 87 empty classes (run 4 adds 87 types) | 2,160–2,161 |
| run 3 + those + 3 empty actions (run 4 adds 3) | 2,189–2,191 |
| run 4 | 2,193–2,198 |

- A plain class costs ~100 B at each root birth. **An action costs ~10 KB** (`module.Discover` registers it and makes its
  catalog element; `app/module/this.cs:177`). The action measured has one property.
- The last ~5 KB: by the allocation sample, more entries in the type list's dictionaries, most likely the new setting type
  and its choice. Not isolated.
- By type, run 4 over run 3 (sampled): `RuntimeType[]` +10 KB, `RuntimeTypeCache` +7, string iterators +4,
  `Grouping<string, Type>` +3, `string` +3, the type list's dictionary nodes +4.
- The root **request** grew 3,613 → 3,666 (+53). Its born phase is +46 (2,417 → 2,463). The same two mutations gave only
  +30 there; ~23 KB is not reproduced.
- Extrapolated, not measured: 142 actions at ~10 KB is most of a root birth's 2.2 MB. Making an action's catalog element at
  its first ask would be where to look.

Each part needs its reason in the branch's decisions before the merge: run 4's three actions (`db.create`, `insert`,
`select`), its classes and its setting.

## Smaller

- Every `plang` start writes `This is system event` (`os/system/event/Hello.goal`, older than the branch).
- A first measurement in a fresh process reads twice the steady one for ~2 s (tiered compilation); the bench warms first.
