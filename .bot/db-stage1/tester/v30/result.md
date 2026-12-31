# tester v30: run 8 (judged at 4f7110683) — PASS

planghost (i5-11300H, 8 cpus), load 1 to 13.

## Run
- db classes: 222 of 222 green. The same set 39 times in a row under load: 0 red.
- `ManyWhoComeFirst_SetItUpOnce` 100 times alone: 0 red (v28: 16 to 30).
- Red in `BuildCheckTests`, `SelectReadingTests`, `ModulePageTests`: 21, all named in `baseline-failures.txt`.
- Full C# and plang suites not rerun: `coder/v30/gate-tests.md` (21 red, all the above; plang 573 pass, 1 skipped, 8 stale).
- No coverage.json: the mutations say more about what is guarded than line coverage.
- No plang test for `db.remove`: 13b needs the builder and is run 9, by the brief.

## Mutations: 46, of which 41 red
Every break the brief names goes red: the question left out, the database shut before the answer, `data.sqlite`
deleted first, the lock held while one is closed, one in use closed (steps, and rows still read), the counter at 0,
and the process's number as the ten bits. Also the refusals, the values taken twice, the gate asked late, the wait,
the setting, the memory answers, the secret and null answers.

## The five that stayed green
| What was changed | Seen from outside? |
|---|---|
| 7: the folder is deleted with all in it | No. The gate refuses what is inside; a file of the program's stays too (probed). The coder said so. |
| 3, 23, 33, 46 | Yes: findings below. No fault in the code, only a missing test. |

## Findings (all minor, no production change)
1. **One for each opened** (`Sqlite.Over`). `Math.Min(_over + opened, few)` → `few` is green. With 10,000 open and
   memory running low, that would close 9,936 at one open. Every memory test starts at 64, where both give one.
   .NET's memory answer can't be changed inside a process, so ask `Over` itself: count 1000, free below 0, opened 1 → 1.
2. **A link beside the file** (`medium/file.cs:156`, the check for `Verb.delete`). With it gone, a `-wal`, `-shm` or
   `-journal` that became a link while the question waited is taken along and the step succeeds. The other user's
   file stays (probed), so nothing is lost. `ALinkInItsPlace_…` covers the main file and the folder only. Add an
   argument per suffix: link `users/5/data.sqlite-journal` → `users/6/data.sqlite` in the answer, expect `DatabaseLinked`.
3. **The next id is one more** (`id/this.cs:31`). A new number by chance at each id (`Math.Max(last + 1, now<<12 | rand)`),
   which the brief forbids, is green. Assert: two ids of one counter in the same millisecond (`id >> 22` equal) differ by 1.
4. **Over the most after a write** (`Sqlite.cs`, `else if (_over > 0) Trim(0)` in `Leave`). Without it the database stays
   open over the set maximum until another is opened. Seen with: users/1 and /2 held by `Enter()`, set max 1, write
   users/3, `Leave()` users/1, write users/1 → users/1 is still open (with the line: closed).

Smaller: `WithMemoryFree_AllStayOpen` needs a machine with less than about 88% of its memory in use.

Open from security, not re-judged here: 15 (medium), 16.
