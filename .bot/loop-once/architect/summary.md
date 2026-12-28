# loop-once: the log

The plan is `plan/start.md`.

**Done, 2026-12-28**, once its full run is green.

**Replaced decisions**

| Replaced | By | What changed |
|---|---|---|
| 2, what follows a loop is known when the list is read | 9 | still by the list they stand in, but asked at the loop's first run |

| # | Decision | From |
|---|---|---|
| 1 | The extra run after a loop that recovered is fixed, in a small branch of its own, right after `as-decimal` | Ingi, 2026-12-28: "Yeah, let's fix this", to "shall I fix the loop in a small branch of its own, right after the decimal?" |
| 2 | That what follows a loop is the loop's is known by the list they stand in, never by a mark on an answer | the architect, told to Ingi 2026-12-28 with the code |
| 3 | A loop inside a recovery, which runs no items today, is in the branch: the same cause. It was in the backlog for the cleanup | the architect, 2026-12-28; told to Ingi |
| 4 | A `write to` after a loop that was recovered keeps the recovery's answer, as after any other action | the architect, 2026-12-28 |
| 5 | A clause inside a recovery takes effect (`on error`, `on cache`, `on timeout` on an action of an `on error`'s own list). It was passed over without a word, since only a step's code was attached when it was read. The loop in a recovery needs it (test 10), and it gets a test without a loop | the coder's find; the architect, 2026-12-28 |
| 6 | When a run is cancelled, a `write to` right after an action that has answered still keeps the answer, and nothing else starts. For every action, not only a loop | the coder, for `{count, complete: false}`; the architect, 2026-12-28 |
| 7 | A run saved inside a loop's item and resumed isn't in this branch. It's in the backlog | the coder's find; the architect, 2026-12-28 |
| 8 | A chain is attached by whoever makes it: the `.pr` readers and the formal reader. A step's code that a program writes and runs at once does as a saved one does, its `on error` too | the codeanalyzer's finding; the architect, 2026-12-28 |
| 9 | A loop works out what it runs the first time it's asked, from the chain it stands in, since a build puts actions into the chain after it's read | the coder's find; the architect, 2026-12-28 |

