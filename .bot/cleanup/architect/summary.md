# cleanup: the architect's log

## 2026-12-29: started, on runtime2 a7c3f11fd

Ingi's yes to the cleanup, with two bugs in it. The list holds some thirty items; this branch takes the two bugs, the code nobody calls and three small ones. The birth cost and the loader's four asks are the next small branch. The lighter way: tests first, one review at the end, two hours. Nothing here is built on later in a way that's hard to take back, and nothing touches permissions, keys or what comes from outside.

| Part | What | Who | Status |
|---|---|---|---|
| 1 | a cache or a timeout held by `on.event` runs whole | test-designer, coder | pending |
| 2 | counting in a step builds right the first time | builder, measured first | pending |
| 3 | code nobody calls goes | coder | pending; Ingi's yes to the locked rows came 2026-12-29 (decision 6) |
| 4 | three small ones | coder | pending |

The decisions are at the end of [plan/start.md](plan/start.md). None replaces another.

Example, part 1:

```plang
- before each file.read, cache for 10 minutes
- read note.txt, write to %first%
- write "changed" to note.txt
- read note.txt, write to %second%      / today "changed"; after, what %first% holds
```
