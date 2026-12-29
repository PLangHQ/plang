# builder — file-in-text

**Version:** v1.

**What this is:** `variable.exists` now asks whether the thing is there (a path asks the disk);
`variable.defined` (new) asks whether the variable is set. The teaching has to make the llm tell them apart.

**Done**
- Counted three rounds of wording (`counts.md`); the one that went in gives both actions' examples the same
  variable name, so only the words tell them apart. 16 of 16 steps 10/10; `if %order% does not exist` 8/10.
- Teaching in `os/system/**`, `pick_golden.json` and `confirm_actions_golden.json` re-pinned (7960fa925).
- 19 of the plan's 20 tests, its `start.goal` and `module/file/list/Cut3` built (1bbcbe923); rows in `Tools/Build/record.md`.

**Open**
- `AValueThatIsThereExists`: steps 5-8 refused. `%count% + 1` needs `math.add`, which the decider doesn't offer,
  and the formal given to the writer reads `%!data%` with no `if`. Its `.pr` is not committed. With the architect.
- `AFolderWrittenOut`: red at run, a channel's goal gets the folder, not its text. With the coder.
- `NeverSetDoesntExist` passes, but `if %neverSet% does not exist` built `variable.defined`.
- `plan/file-in-text/start.goal` can't run (`GoalNotFound` on calls to `.test.goal` files).

**Example**
```
- if %report% exists, ...      -> variable.exists(Name=%report%)
- if %report% is set, ...      -> variable.defined(Name=%report%)
```
