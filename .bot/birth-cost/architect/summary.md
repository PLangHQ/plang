# birth-cost: the architect's log

## 2026-12-30: started, on runtime2 13682d2fa

Ingi's yes to the small branch after `cleanup`: what is made at birth and never asked for, and the loader's four asks of the disk about each built goal. The lighter way: tests first, one review at the end, two hours from 02:00. Nothing here is built on later in a way that's hard to take back, no locked surface changes, and the permission gate stays as it is, so security isn't in it.

| Part | What | Who | Status |
|---|---|---|---|
| tests | bytes and asks, red first | test-designer | done (33c94058c, 4fb27f441) |
| 1 | six things made only when asked for | coder | done (21a7f2124, 6760dd8fb); row 6 taken out again (df43bba7f) |
| 2 | a built file is asked about twice, not four times | coder | done (97bf9cbc1) |
| review | with the bench | codeanalyzer | PASS on 6760dd8fb; its round done in df43bba7f |
| gate | `./dev.sh full` on 9ab430b3c | coder | one red, the standing one (the container runs as root); 567 plang tests, 0 failed |
| llm live | 13 ran, 13 passed | builder | done |
| docs | 389e704b5 | docs | done |
| merge | bd90c71a3, 2026-12-30 | docs | done |

What it saved (codeanalyzer, one machine, one sitting): a root start 3,427 → 3,106 KB, a sub app's request 207 → 173 KB, a root app's birth 2,090 → 2,018 KB, a sub app's 37 → 35 KB. Each is the lowest on record there.

The decisions are at the end of [plan/start.md](plan/start.md).

Example, part 2:

```
load /start.goal today:   is the .pr there? · its size and time · its size and time · its bytes
after:                    its size and time (or: it isn't there) · its bytes
```
