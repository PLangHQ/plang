# test-designer: webserver

**Version:** v1, the tests for stage 2 (a server that answers).

## What this is
Stage 1 left the webserver actions answering `NotBuiltYet`. These tests say what stage 2 has to do.

## What was done
- 30 plang tests under `test/plan/webserver/`, one per row under `Answers`; the index changed as `brief-tests-2.md` says (`ASignedPost` stays in `Asking`, stage 3, no file yet). No `.pr`: they are the builder's.
- All 48 C# rows (`test-plan.md` says where). Rows 44, 46, 47, 48 are real and red for their reason; the rest are stubs.
- `CalledGoalChangedTests` waits 1.1 s after each change: a held goal asks the disk at most once a second (78).
- Run: only the C# classes touched, and `plang --test --test.list=plan/webserver` (30 could not load: no `.pr`). No full sweep.

## After the architect's read
`%!error.status.code%` (an error has `Status`, not `statusCode`); `TwoServers` sets `%who%` without reading it; `is empty` in `QueryAndBody`; row 46 moved to `LoaderAsksTests`, where it counts the disk asks.

**For the coder:** `LoaderAsksTests` has tests that expect one stat right after a load (`AHeldGoalCalledByItsName_AsksOneStatAndReadsNothing`, `AGoalLoadedAgainUnchanged_AsksOneStatAndReadsNothing`, `AGoalChangedOnDisk_IsReadAgainOnce…`). Decision 78 may move them.

## Names the plang tests use (ruled by the architect)

| Assumed | Used by |
|---|---|
| `port 0` takes a free port, and `%server.port%` says which | all of them |
| the goal of `after request` reads `%!event!item.path%`, `.status`, `.duration` | `AfterRequest` |
| the visitor's number is the error's `id`, read as `%!data.id%` in the error channel's goal | `OnlyANumber` |
| the refusal of `add route` with no server has "server" in its message | `NoServer` |
| `stop` waits for what runs after an answer | `AfterRequest` |

`AtOnce` has a time in it: the caller has 3 s to get the first part while the goal sleeps.

## Code example
```plang
- start webserver, port 0, on start call ConfigureNumbered, write to %server%
- get http://127.0.0.1:%server.port%/product/5, write to %answer%
- assert %answer% equals "the next is 6"
```

## Next
Coder for stage 2; then the builder builds the `.pr` files (the `%!user…%` steps are to be measured then).
