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
| 6 | The decider is asked about an action where the answer puts it, not whether the step uses it: a mention drops from 0.98 to 0.30, the right action stays at 0.96 (the builder, live, 5 asks each). A yes is 0.9 or more | the architect, on the builder's numbers |
| 7 | The coder's six points (2026-12-23): the retry ends because `Confirm` holds no recovery; only the main work and a recovery ask; a missing goal is read from each file's own steps, before the early return; GoalNotFound and GoalNameClimbs warn, GoalNotBuilt doesn't | the coder's reading, the architect |
| 8 | `add "apple" to %x%` starts a new list when `%x%` is null, as when it was never set (2026-12-23). `set %x.apple% = 2` on a null: decision 9 | Ingi |
| 9 | `set %x.apple% = 2` starts a dict when `%x%` is null ("yes", 2026-12-23). With 8 and `clear %cart%` taught as a set to null (his idea, the same day), it is the plan's stage 3 | Ingi |
