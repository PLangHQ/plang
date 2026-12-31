# v17: stage 7, long running

Every row of `brief-tests-7.md` (109 to 146) has its body. None is removed or renamed.

| Part | Decisions | Commit | Tests |
|---|---|---|---|
| What stage 6 left | 132 to 135 | `0a374f7ef` | `InternetRulingTests`, `NamedByHostTests` |
| The setup again | 138 to 140, 145, 148, 149 | `f722a6362` | `SetupAgainTests` |
| The numbers | 41, 42, 143, 144, 150 | `fe56d3526` | `MetricTests` |
| How many at once | 35, 141, 146, 147 | `cd22f00e9` | `ConcurrentTests` |
| The load test, and 16 from it | 35, 142 | `e07220018` | `Tools/Bench` web, rows in `record.md` |
| Two reds of the first gate | | `3f8a09a16` | below |

**The gate's two new reds, both mine, on `e07220018`:**

- `NoItem_DeclaresAContextFieldOrProperty`: the `webserver` item held a context, with what the `on start` step's variables
  were. It is the setup's now (`type/setup/this.cs`, no item), with the call and its caller. A new setup is started from
  the one before it: `next.Start(_setup)`.
- `TheConnectionLimit_IsForBothPortsTogether`: the test took it that the first to connect is the first the server counts.
  Under load it isn't. It now opens two silent ones and says that exactly one is closed, with nothing said. The limit, the
  two ports and the refused https visitor are checked as before.

**Mutations, each seen red, then reverted:** rows 112, 113, 132, 134, 139, 141.

**The surface golden** moved with the numbers: `webserver.metric`, `webserver.metric.span`, `webserver.route`,
`webserver.route.list`, and `.route` and `.metric` on the server. `app.module.webserver.type.named` is there as an internal
type. Nothing in the locked core changed.

**Older tests that changed:**

- `TheTimeHoldsTheWholeRequest("slow body")`: 408 and no goal, where it was 503 with the goal begun (decision 147).
- `CountsAndTimes.test.goal`: `throw "made to fail"` is `…, status 500`. A throw with no status is a 400.

**Names new here:** `setup`, `setup.goal` (`file`, `name`), `metric`, `metric.span`, `metric.stretch`, `turn`, `turn.list`,
`named`, `request.concurrent`, `request.wait`, `body.Fill`.
**Smells looked for in the diff:** creative and glued names, verb+noun, second answer, split lifecycle, late stamp, flat copy,
cross-file lock, naked collection, fork, stray helper.

**The gate:** `./dev.sh full` on `3f8a09a16`. Modules 9660, 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`,
red in the baseline too). Types 1486, Wire 726, Data 1024, Generator 207, Runtime 1671: 0 red. plang --test 693: 689 pass,
0 fail, 3 stale (`CountsAndTimes`, `Concurrent`, `APageSeesIt`: they have no `.pr` until the builder builds them), 1 skipped.
