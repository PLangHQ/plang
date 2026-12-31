# codeanalyzer v22: db-stage1 run 7, after v21

**Verdict: PASS (CLEAN)**, with two small findings and decisions for the architect.
**Next: security, then tester** (as in run 6).

Code judged: `4e8c00e37` (production `28f5741fd`), diff from `24be3a3cb`: `module/db/source/list`, `goal/setup`,
`DataSourceStackTests`. `DataSourceStackTests` 32 of 32. The C# sweep and `plang --test` not re-run (the coder's gate is on
this code). `Tools/ObpScan` not run; the two files were read whole.

## v21's findings

| v21 | Now |
|---|---|
| 1. A before-event decides which database the step writes to | **Fixed.** Only the action lays its data source; an event before it asks the name for itself and lays nothing |
| 2. A retried step keeps the database of its first try | **Changed: it asks again.** The coder is right and I was wrong: a retry reads all the step's values again, so keeping the database could put user 2's row in user 1's |
| 3. A `Setup` step with a variable in its name runs once for the app | As it is; architect |
| Root request +24 KB | 17 KB told by parts (three types, two actions, 68 classes), 7 KB not found |
| Small | Fixed |

Pattern 10 (one door) holds: `Of(action, name, context)` is the only writer of the frame item.

Mutations (announced, reverted), each caught:

| Broken | Red |
|---|---|
| No guard against an earlier try's item before an action (`source/list:190`) | `ARetriedStep_IsOnWhatItsNameSaysThen` |
| A name that says nothing yet throws out of the event (`source/list:194`) | `AnEventsGoalBeforeTheStep_NeverDecidesWhereTheStepWrites` (action/step, not set before) |

## Small (not blocking)

1. **`module/db/source/list/this.cs:194`**, repo rule "every catch answers `ex.Error`". The catch is for a name that says
   nothing yet, but it takes every `AppException`: also `DataSourceUnread` (a row in the app's store that can't be read),
   after which the event's db step goes on on what holds where the step stands, `data` when nothing is set. The action
   fails with the same error right after. Let the catch cover the name's values only, so `Find`'s errors stay errors. By
   reading.
2. **`source/list:173`**, an earlier try's item stays on the frames when a retry can't tell its name (`Named` throws before
   anything is laid). Whatever fires after that try and isn't "before" reads the first try's database. By reading, not run;
   narrow.

## For the architect

- **A third thing lies on a frame** (the data source a step wrote in). I'd say yes.
- **Before-event:** as built. Know what it means: a before-event that only logs, on a step that sets `%user%` itself, logs
  in the old user's database. The test asserts it.
- **Retry asks again:** I'd say yes, and write it in the plan.
- **`Setup` with a variable in the name runs once for the app:** yes or take refusing the step.
- **+24 KB per root request** (band ±3): CLAUDE.md wants the reason in the branch's decisions before it's accepted. The
  parts are the two actions and three types the plan asks for; write that line.
- **A `data` step +2 us** over run 6 (inside the band): accept in writing.

## Bench
planghost (i5-11300H), `TieredPGO` off, part `db` only (the diff is on no birth, request or build path). Two runs at
`4e8c00e37`, rows in `record.md`. Against v21's row: `data` select 38.0 / 38.6 us (38.4), bytes the same. The no-values
insert read 23.5 us once (load 2.5) and 19.8 us the second time (20.5): noise. `users/5` select 32.8 / 33.4 us (33.6).
First read 1.4 ms, first write 5.0 to 5.1 ms, as v21. Held memory flat as before.

## Verdict: CLEAN
The row in the wrong user's database is gone, and tests hold both new guards.
