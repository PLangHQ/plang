# builder — equal-and-empty (v1)

## What this is
The builder's side of the branch: `\%` is a plain `%`, one meaning of "empty", one `assert.compare` in place of the
ten assert actions, and tests for modules that had none.

## What was done
- Parts 1, 2A, 3 and 2B's first 20 goals are built; the folders holding them run 131 of 131.
- Teaching: `is null` is `isempty` (condition); `list<path>` is written `{name, kind}` (variable.set); `assert.compare`
  (description, notes, examples); `code.list` says when its Type is written; terminal says it waits for and stops a program.
- The decider's templates offer only `compare` of the assert module while the ten old actions are still in C#.
- Every build is judged step by step in `Tools/Build/record.md`.

## Next
The rest of the goals that assert wait for Ingi's word: see `v1/plan.md`.

## Open (backlog, with the architect)
- `wait for %program%` answers `task.wait` first, and comes right on the retry.
- `code.list()` without Type about 1 in 20.
- Whether `%file% exists` can mean the file.

## Code example
`assert %retries% is at most 3, "gave up in time"` →
`assert.compare(Left=%retries%, Operator="<=", Right=3, Message="gave up in time")`
