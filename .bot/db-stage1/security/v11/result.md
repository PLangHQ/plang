# security v11: db-stage1 run 7

**Verdict: FAIL.** One high, in one place. Code judged: `32bb57450`. Next: coder.

## 10, high: a cached select gives one user another's rows

```plang
- set data source users/%user.id%
- select one product from orders, cache 5 minutes, write to %rows%
```

Run for user 5, then user 6: **user 6 gets user 5's row.** The same with `in data source users/%user.id%` in the step.
Both run in C#.

`action.Fingerprint` (`goal/step/action/this.Fingerprint.cs:11`) digests actor, goal, step, action and parameters. A set
data source is none of these. A said one is a parameter, but its digest is the name as written, not its values. Before
this branch there was one database, so the key was right.

Fix: the fingerprint includes the data source that holds where the action runs, with its values. That also covers
`call Goal, cache` whose goal reads (by reading, not run). The file is in the core: a behaviour fix, and how the action
asks the db module for it is the architect's to say. Tests: the two ways above, and the `call` one.

## 11, medium: a user's folder deleted while the program runs (the brief asks what happens)

- The next **write** answers success. No file exists. The row is lost when the database is closed or plang restarts.
- The next **read** returns the deleted user's rows, and the new one.

My choice: before a step, a database whose file is gone is closed. A write makes and sets it up anew, a read finds
nothing. Not decided by the plan, so it is the architect's (Ingi's) call.

## Low

- **12.** A read for a value nobody has written for runs the whole setup goal each time, outside effects included. By
  reading.
- **13.** The 256 MB room is checked between rows. One row of many large computed columns, from a file somebody else
  made, is not bounded. By reading.
- Older, still open: 2, 6, 7, 8, 9 (not re-tried). 5 is fixed: the room.

## The brief's list

| Asked | Answer |
|---|---|
| Two values or names in one folder | None found. Values are coded byte by byte, device names too; written parts are lower case; names that could meet are refused (by reading) |
| Links, `.data`, paths | Own folders must be where the name says; a given path goes through the gate, which refuses any `.data` (by reading) |
| Parallel, loops, events, `ask`, `property`, another actor, sub app | No way found beyond 10. A snapshot somebody changed is the signature's to stop |
| Setup: another user's values, never ending | Only the name's variables are there. A second comer gets `DatabaseBusy` after 5 s |
| A file somebody else made: is a `delete` trigger's delete all it can do? | Its triggers get the action's list: rows of that file only; no attach, pragma, DDL or `plang_setup`. `execute` lets them insert, update and delete. A trigger that never ends is stopped only by the run's cancellation |
| A thousand ids | Held to 64 open (by reading; the tests for it are in `DatabaseFileTests`) |

semgrep is not installed, so it was not run. I did not run the C# sweep or `plang --test`.
