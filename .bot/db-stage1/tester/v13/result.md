# Tester v13: run 4 — FAIL (three behaviours nothing guards), fix: coder

Judged aebbc4418, on planghost. Source was only edited for mutations; all reverted, tree clean, rebuilt.

## Runs

- Gate: the coder's `v13/gate-tests.md` on a3566b988 (C# 12,386, 108 red, all as before; plang 559 pass, 0 fail).
  Only `.bot/` changed since, so the full sweeps weren't run again. No coverage run: each point was broken instead.
- db classes and `TableTypeTests`: 13 red names, all in `baseline-failures.txt` (stubs for later runs).
- `plang --test.list=plan/db`, twice: 18 pass, 0 fail, 18 stale (later runs). No `.pr` rewritten.
- The builder's 10 goals' `.pr` files read: each step maps to the right action with the values its words say. Not rebuilt here.

## Findings

1. **major, missing test — which action marks a step** (`goal/setup/run/this.cs`, `Ends`; points 15, 20).
   `Ends => action != null` leaves every test green. Then the first of two inserts in one step saves the mark, and the
   second finds it and is skipped, silently; a loop in a step body would keep only its first turn.
   Probed (not committed): a Setup step with two inserts passes today and fails under that break.
   Test: `Says("add two", User("a"), each => User("b")(each).Actions[0])` as Setup, then `a,b`. One more for a db action
   in a step's body that runs twice.
2. **minor, missing test — a build doesn't run Setup** (point 14; `app/this.cs:538` returns before `:554`).
   Running Setup ahead of the build check leaves the db classes green, and no C# test elsewhere names Setup with a build.
   Test: an app with a Setup, started with build on, has no database file.
3. **minor, missing test — a connection that goes back undoes an open transaction** (point 24;
   `connection/handle/this.cs`, `Release` → `Undo()`). Removing that call leaves everything green: `Write`'s own `finally`
   undoes first, and no action can say `begin`. Test beside `SqlRowsTests.ARollback_…`: `begin` and an insert under the
   everything list, dispose the connection, take it again, no row and no transaction.

## Broken, and red

2 variable in SQL; 3 select makes no database, test in memory; 4 `@id` required, the step's id used; 5 no id refused;
6 answers read before the next step; 7 returned after the last row; 8 frame disposes, closed after a cancel;
9 five seconds; 10 stop between rows; 11 sixteen, others read when full; 12 unread list refused, a date in a list;
14 failed Setup stops the start; 15 mark and work together; 16 which of the same words; 17 the turn, the second look;
18 sub app; 20 create from a called goal; 21 warnings, index too; 22 (ids) one counter, grows; 23 marks table, views;
25 linked `-wal`; 29 `@schema`; 30 one column for `a,A`; 122 synchronous told, default `normal`; the folder's mode;
Setup not run as System.

Not broken: 1, 13 (teaching), 19 (covered by the failed-start break only), 22 (the removal), 26-28.

## Notes, nothing to do

- Removing the first use of `json_each` (point 12) turns no C# test red: the bundled SQLite seems not to ask for it
  as 3.37.2 did. The plang `InAList` wasn't run under that break.
- `ContainsInWords` looks for lowercase words only, so a rebuild that wrote `instr(lower(name), @part)` would still pass.
  `contains Apple` would tell.
