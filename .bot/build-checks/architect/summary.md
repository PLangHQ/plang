# build-checks: the architect's log

## 2026-12-23 — the plan

The plan is `plan/start.md`: a build asks the decider plainly about one action before it refuses an answer because of it, and a call to a goal that doesn't exist is a warning. It waits for `cleanup-errors`, which it is cut from.

| # | Decision | Whose |
|---|---|---|
| 1 | Both fixes, in their own branch, before the never-set variables | Ingi, 2026-12-23 |
| 2 | One place asks: the number's question and the action's question are one list, one key, one goal. A match answers one error, so two keys could not ask about both in one goal | the architect |
| 3 | An action that is certain only through a settled module is asked too (the backlog's F1): the same question answers it, 0.06 where the forced choice gave 0.94 | the architect |
| 4 | A yes lets the writer's answer stand, with no second answer from the writer | the builder's trace |
| 5 | A missing goal is a warning, never a refusal: a goal may be made at run | the architect |
