# birth-cost: the architect's log

## 2026-12-30: started, on runtime2 13682d2fa

Ingi's yes to the small branch after `cleanup`: what is made at birth and never asked for, and the loader's four asks of the disk about each built goal. The lighter way: tests first, one review at the end, two hours from 02:00. Nothing here is built on later in a way that's hard to take back, no locked surface changes, and the permission gate stays as it is, so security isn't in it.

| Part | What | Who | Status |
|---|---|---|---|
| tests | bytes and asks, red first | test-designer | done (33c94058c, 4fb27f441) |
| 1 | six things made only when asked for | coder | done (21a7f2124, 6760dd8fb); row 6 stays only if the bench shows it saves something |
| 2 | a built file is asked about twice, not four times | coder | done (97bf9cbc1) |
| review | with the bench | codeanalyzer | in progress on 6760dd8fb |

My own reading of the code, for the one round after the review: `_childType` is a glued name; five `HasKind ? kind.X : null` in `type` could be one private member answering the kind it was given, or none; an action's constructor in a block body; `new(StringComparer…)` for a frame's names stands twice.

The decisions are at the end of [plan/start.md](plan/start.md).

Example, part 2:

```
load /start.goal today:   is the .pr there? · its size and time · its size and time · its bytes
after:                    its size and time (or: it isn't there) · its bytes
```
