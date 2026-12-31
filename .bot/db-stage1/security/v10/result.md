# security v10, run 6: PASS

Judged `27dadf418`. No critical, high or medium finding. Two new low ones (8, 9).

## 1. A hostile `Setup` in a build
- **A query can't be run.** `create table ... as select` is refused: `create`'s list has no select, and the first thing
  such a statement does is one. Tried with a 3,000 x 1 MB recursive select, an endless one and a 2,000 MB one behind
  `if not exists`: all refused in under 1 s. `insert` is never run, so the build's database holds no row.
- **Files:** memdb, attach limit 0, no extensions, and no `vacuum` or `attach` in any list.
- **8 (low): the 5 s limit doesn't cover preparing.** The progress handler runs only while a statement steps. Views over
  views (`select * from v union all select * from v`): a `Setup` of 19 built in 3.8 s, of 25 in 17.8 s, and a step that
  selects from the last stops at SQLite's 65,535 references. Memory stayed about 130 MB. The build gets slow and ends.
  A run of the same `Setup` does the same work.
- Not tried: a constant, costly expression inside an index (`like` with many `%`), which SQLite might work out once on an
  empty table. It too would be no worse than the app's own run.

## 2. Names to the llm
A goal's tables come from the nearest `Setup.goal` upwards only, so a small app's names never reach a goal outside its
folder. The names are the app's own source, which is sent anyway. `IsShown` stops control characters and names over 64.
It lets U+2028 through, and the error text in `Unfit` isn't filtered at all; neither opens a way in for anybody else.

## 3. Point 9 in the run
Made a file with double-quoted texts on (the bundled SQLite has them off unless asked), then opened it with them off:
rows of the table with the check and the partial index are still read. A view or a trigger with such a text now fails
when used (`no such column: "hello" - should this be a string literal in single-quotes?`), and so does renaming a column
beside such a check. Nothing is lost or read wrong. That is what 149 asks.

## 4. Errors and warnings
`Key` reads the names in `Value` and `Field`, never a value. Every value bound in the build is null. `Unfit` carries
SQLite's words from a prepare on an empty database. `TextNotSaid` quotes a text written in the SQL, which the llm made
from the step's words and never saw a secret to make it from. No finding.

## 9 (low): `table` in the `.pr` can be incomplete
A join with `using` or `natural` leaves columns, at times a whole table, out (the coder's note to the architect; not
re-tried here). Nothing decides anything from `table` today. Before anything does (a permission, a review of a downloaded
app), it has to be complete or say that it can't tell.

## Ran
`BuildDatabaseTests` 24/24. `BuildCheckTests` 16 pass, 18 fail, as many as its `Not implemented` stubs (run 7's).
`semgrep` isn't installed here, so `scripts/semgrep-scan.sh` did not run. No full sweep (the coder's gate is that).
The probe was a temporary test file, removed; no source was changed. No key pattern in the run's diff, nothing of
`scratchdb/` is tracked.
