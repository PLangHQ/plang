# codeanalyzer v29: run 8 (row ids, how many databases are open, `delete data source`)

Reviewed `4636c62b4` against `5eed35698` (HEAD `229bd88c0`, which adds only `.bot/`).

**Verdict: NEEDS WORK (FAIL → coder).** Two findings change production code, both small. Nothing a developer's program does
today gives a wrong answer that I could find.

## Findings

### 1. `Trim` closes a database in memory, and its rows are gone (`PLang/app/module/db/code/Sqlite.cs:341`)

**Pattern:** the value answers (whether a database can be closed is its own answer).

The old `Trim` chose among `_database.Values.Where(database => database.IsKept)`, with the comment "One in memory is there
as long as it is open, so it stays". The new one chooses every `database.IsIdle`, and `IsIdle`
(`code/sqlite/this.cs:95`) doesn't ask `IsKept`.

- **Shown by a probe:** a database in memory that a step has been on, then `%!db.setting.open.max% = 1` and one file opened:
  it is closed for good and gone from the open ones.
- **Who reaches it:** only one `Sqlite` with databases in memory and in files at once. A memory database never starts a
  trim itself (`Leave` answers true only for a kept one), so `plang --test` alone is safe. A `run test` inside a running
  program shares the program's data sources and writes files (probe), so it isn't reached that way either. I found no door a
  developer has today. It is a guard that was lost, with no test on it.
- **Fix:** `IsIdle` answers false for one that isn't kept (`!IsKept`), in the one place that knows. `Leave`'s
  `Shut()` asks `IsIdle` for `IsKept: true` only, so nothing else changes. `OneThatWasJustMade_IsNotIdle…` uses a file.
  `Over` then counts memory ones toward the most while none of them can go: count the kept ones, or say that they count.
- **Test:** the probe's shape (`new database(context, id)` put among the open ones, then a file past the most).

### 2. `db.setting` overrides `Set` for one member by its name (`PLang/app/module/db/setting/this.cs:22-28`)

**Root-cause smell**
- **Symptom:** `if (!key.Equals(nameof(Open), …) || … is not dict options) return await base.Set(…)`.
- **Producer:** `type/item/setting/this.cs:193-207`. The base `Set` of a nested setting writes its members at their leaf
  addresses, and never asks the member's own `Set`. So any setting that refuses a value is bypassed by its parent.
- **Why this patches the symptom:** tell 4, special-casing by a literal name. The next nested setting that refuses values
  needs the same seven lines, and without them it takes the bad value and says nothing.
- **Root-level fix:** in the base `Set`, a member that is itself a setting is handed the dict
  (`Set(value, context)`, which is already all-or-none); delete the override. It is a behaviour fix inside the type system,
  no new member. `debug.setting.length`, `Nested`'s other case, has no refusal, so it behaves as before.
  If the architect would rather not touch the base now, the override stays and this goes to the backlog.

## Smaller, the coder's with the same pass

- `Sqlite.cs:102` and `:276`: two `Remove`s that mean different things. The public one deletes a database's files; the
  private one takes a database out of the open ones. Give the private one another name.
- `Sqlite.cs:357` `Over`: a question ("how many are to be closed") that also sets SQLite's memory limit for the whole
  process (`:369`). The limit is something `Trim` does.
- `actor/permission/this.cs:55` (a line this run changed): `said.ToString()?.Trim()`. A value's text is asked of its
  `Letters`, which stop at a secret, and `:61` echoes the answer back (`Invalid answer '…'`).

## For the architect, not asked of the coder

- **The open databases are a missing type (OBP: split lifecycle).** `Sqlite` holds `_database`, `_most`, `_over`, `_closing`,
  `_program`, and `Trim`, `Over`, `Freed`, `Remove(database)`, `entry`: one collection and its discipline, inside the
  provider. It would be `code/sqlite/list/this.cs`. It grew in runs 7 and 8 and is now the larger part of the file. A move
  of this size is your call; if not here, it belongs on `obp-cleanup.md`. It must not cost a step on an open database more
  than one dictionary lookup.

## `Sqlite.cs`: who holds the lock, and for how long

`_gate` is held in four places. Three are one `HashSet` call (`:87`, `:207`, `:279`), and one is the `_closing--` (`:350`).
The fifth, `Trim` (`:335-345`), chooses the ones to close: it reads every open database when one has to go.

| Open | Choosing one, under the lock |
|---|---|
| 101 | 0.012 ms |
| 1,001 | 0.094 ms |
| 4,001 | 0.48 ms |

It is linear, so about 1.2 ms at 10,000 (not measured there). That is under half of a close and an open (about 2.7 ms),
and it is paid only when one has to go. No file is opened or closed under the lock. While somebody is owed a close (`_over > 0`,
all in use), every step that ends comes here; the old `Trim` did the same. Not a finding.

Also looked at, and sound: `Shut`/`Open`/`Dispose` and `End` (who waits is always let on), `Rest` against rows still read,
`Ended` when the file moved, the order of the files in `file.Remove`, the question in `source.list.Remove` (values taken
once, the answer handed back whole). `Trim` has no `finally`: a close that threw would leave the others shut for good. I
found no close that throws.

Every kind of number is taken as `open.max` (int, long, short, byte, ulong, decimal, double, the text `5`); `1e30` is
refused.

## Bench

planghost, i5-11300H, 8 cpus, `DOTNET_TieredPGO=0`. No OpenAI call.

**A step on an open database hasn't moved.** `BENCH_DB=source`, this branch and `1e0bf3532` in turn, twice each, load 2.8
to 3.4: the same bytes on every step (16.4 / 15.2 / 15.0 KB insert, 11.5 / 10.4 / 10.1 KB select), times within 3 us of
each other. `run.sh`'s `db` rows are in `record.md` (load 1.47) and nothing in them has grown from this diff. What one open
database holds reads 192 KB against 177 on record; `1e0bf3532` reads 192 too, so it isn't this diff. A step on a database
that was closed: 2.6 ms → 0.13 ms, since it isn't closed any more.

**More users than 64, at random, one select and one insert each, through goals** (4,000 requests; a temporary part of
`mode/db/source`, not committed):

| Users | Workers | 1e0bf3532 (64 open) | run 8, memory free | run 8, little memory |
|---|---|---|---|---|
| 500 | 1 | 393, 398 a second, median 2.7 ms | 7,069, 7,071, median 0.13 ms | 395, median 2.7 ms |
| 500 | 8 | 347, 689 a second, median 11.8, 10.9 ms | 24,956, 24,594, median 0.20 ms | 1,331, median 5.9 ms |
| 2,000 | 1 | 130 a second, median 2.8 ms | 5,239, median 0.17 ms | - |
| 2,000 | 8 | 136 a second, median 53 ms | 15,720, median 0.26 ms | - |

With little memory (`DOTNET_GCHighMemPercent=5`) 64 stay open as before, and closing outside the lock makes eight workers
two to four times faster.

With `open.max` set and twice as many users as it, requests a second fell as the cap grew (562 at 100, 310 at 1,000, 117
at 4,000, eight workers 1,441, 1,306, 465). The load on the machine rose to 11 meanwhile and I did not repeat them, so I
don't say what part is the cap's. The choosing (above) is too small to be most of it.

**What the question about memory costs at an open:** nothing that shows. A new user's first read and first write are the
same on both sides (1.6 to 1.7 ms, 5.3 to 5.9 ms, 258 KB).
