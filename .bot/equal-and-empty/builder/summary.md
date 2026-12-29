# builder — equal-and-empty (v1)

## What this is
The builder's side of the branch: `\%` is a plain `%`, one meaning of "empty", one `assert.compare` in place of the
ten assert actions, and tests for modules that had none.

## What was done
- Parts 1, 2A, 3 and 2B: the goals under `test/` that assert are rebuilt on `assert.compare` (541 `.pr` files use it).
- Teaching: `is null` is `isempty` (condition); `list<path>` is written `{name, kind}` (variable.set); `assert.compare`
  (description, notes, examples); `code.list` says when its Type is written; terminal says it waits for and stops a
  program; adding to a variable is `list.add` unless that step's `=> types` says text (variable.set).
- The decider's templates offer only `compare` of the assert module while the ten old actions are still in C#.
- Every build is judged step by step in `Tools/Build/record.md`.
- Teaching: a step's "on error" lines with one filter are one `on.error` clause (4 and 9 of 10 before, 10 of 10
  after); its Order question asks what follows "on error", not the step's own `call` (the decider had claimed
  `GoalFirst` for a clause with no recovery).
- Teaching: `file.read` says it reads a file or a folder ("read" on a folder: 1, 7 and 9 of 10 before, 10 after).
- No `.pr` under `test/` holds an old assert action; the ten's markdown and the two template filter lines are removed.
- Whole suite at 4d7a5474d: 541 pass, 0 fail, 1 skipped, as before the rebuild (the builds after it ran by folder).

## The plan's tests moved
47 goals built where they now live: 86 of their folders' tests pass. Beside paths, 40 builds are as before; 7 differ by
the test designer's own changes (a file name, comments, call targets) or the order an action's parts are written in.
`plan/equal-and-empty/start.goal` builds but doesn't run: its calls name goals of `.test.goal` files (GoalNotFound).

## Next
plang-coder runs the last gate on the pushed head; nothing is built or pushed until their report.

## Open (backlog, with the architect)
- `wait for %program%` answers `task.wait` first, and comes right on the retry.
- `code.list()` without Type about 1 in 20.
- Whether `%file% exists` can mean the file.

## Code example
`assert %retries% is at most 3, "gave up in time"` →
`assert.compare(Left=%retries%, Operator="<=", Right=3, Message="gave up in time")`
