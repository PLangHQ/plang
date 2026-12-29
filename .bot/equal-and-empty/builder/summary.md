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
- Whole suite at 4d7a5474d: 542 total, 541 pass, 0 fail, 0 stale, 1 skipped, as before the rebuild.

## Left: one goal keeps its old `.pr`
`test/module/file/list/Cut3`: "read file 'cut3dir'" is built `file.list` 8 of 10 (`file.read` 2), so
`%dir% is directory` is false. The decider offers only the one it picks; the writer never sees the other.

## Next
The architect rules on Cut3. Then: delete the ten's markdown (`os/system/modules/assert`) and the two filter lines
in the decider templates, re-pin, and push it together with the coder's commit that removes the C#.

## Open (backlog, with the architect)
- `wait for %program%` answers `task.wait` first, and comes right on the retry.
- `code.list()` without Type about 1 in 20.
- Whether `%file% exists` can mean the file.

## Code example
`assert %retries% is at most 3, "gave up in time"` →
`assert.compare(Left=%retries%, Operator="<=", Right=3, Message="gave up in time")`
