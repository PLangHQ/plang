# cleanup: the architect's log

## 2026-12-30: the code is done, the review and the last teaching run

Part 1 took another shape than planned: a cache or a timeout belongs to one attempt of an action, which begins it and ends it (`goal/step/action/attempt/`, decision 11). Binding it as two events, as first planned, ran its end too late. Part 2's cause was in the pick, not the teaching: the action a step also needs was never listed (decisions 8, 9, 12, 14). Counting in an `if` went from 4 to 10 right of 10, and after `exists` from 0 to 9 or 10; one of ten there still built wrong with no error, and the builder has one try at it.

| Part | Status |
|---|---|
| 1 | done, 56da136ec and 089d5443f |
| 2 | C# done; the last teaching and two tests' `.pr` run |
| 3, 4 | done |

The builder's last try took the silent wrong away: `if %x% exists` counts right 20 of 20. The llm tests are green live (13 of 13), the docs are in, and the review passed: no bug, three lines no test guarded (they have one now). Its fourth finding was taken back by the architect: it opened a private member of the module registry, which is locked, and wasn't worth Ingi's yes.

The full run on 49eb9d87b was green but for the root container's one red and a test of `Data.Parent`, which went with the member (decision 7). Merged into runtime2, 13682d2fa.

## 2026-12-29: started, on runtime2 a7c3f11fd

Ingi's yes to the cleanup, with two bugs in it. The list holds some thirty items; this branch takes the two bugs, the code nobody calls and three small ones. The birth cost and the loader's four asks are the next small branch. The lighter way: tests first, one review at the end, two hours. Nothing here is built on later in a way that's hard to take back, and nothing touches permissions, keys or what comes from outside.

| Part | What | Who | Status |
|---|---|---|---|
| 1 | a cache or a timeout held by `on.event` runs whole | test-designer, coder | pending |
| 2 | counting in a step builds right the first time | builder, measured first | pending |
| 3 | code nobody calls goes | coder | pending; Ingi's yes to the locked rows came 2026-12-29 (decision 6) |
| 4 | three small ones | coder | pending |

The decisions are at the end of [plan/start.md](plan/start.md), with a table of the replaced ones.

Example, part 1:

```plang
Start
- before each file.read, cache for 10 minutes
- call ReadNote, write to %first%
- write "changed" to note.txt
- call ReadNote, write to %second%      / before, "changed"; now, what %first% holds

ReadNote
- read note.txt, write to %content%
- return %content%
```
