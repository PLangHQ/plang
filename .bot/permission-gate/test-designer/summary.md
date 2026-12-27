# test-designer summary: permission-gate

**Version:** v1

## What this is
Tests for the plan that stops an app opening the permission gate for itself, lets a recursive listing skip what it can't
read, turns `permission.give`'s `Run` into `Always`, and (stage 4) asks an overwrite's deletes as deletes and hands a
waiting question back whole.

## What was done
Tests for rows 1 to 34 and 37 (rows 35 and 36 are on hold until the shape of `folder.list` is settled); the "Today" column of `architect/plan/test.md` says what each run showed. Nothing under `PLang/`
or `os/` was touched.

- Rows 1 to 27: `GateEventTests`, `GateStaysTests`, `GateListingTests`, `GateWaitsTests`, `GiveBuildTests`,
  `GiveOptionTests`. The tests that call `Authorize` read its one answer (null for yes).
- Rows 28 to 33: `GateSweepTests`. Row 34: the end of `GateListingTests`. Row 37: `GateWaitsTests`.
- Plang tests: `test/plan/permission-gate/` (index `start.goal`). Rows 28 and 30 are new and not built yet.

Row 28's plang test needs a store on disk: `module/file/move/stores/A/B/.data/identity.key` is committed with
`git add -f`. Until stage 4 is in, that test fails by deleting it: restore with `git checkout` after a run.

Red on c237d2cd5 (`GateSweepTests` + `GateListingTests`, 29 tests, 14 red): rows 28, 28b, 29, 31, 31b, 32 and 34. Row 34 is green since 27c390af6.
The full sweep was last run on c7948d280 (before stage 2): 22 red = the 16 new and listing reds then, 5 give rows,
and `ATeachingFileThatCantBeRead…` (tests run as root).

## Code example
A refusal is checked on what happened, not only on the error:
```csharp
await Assert.That(System.IO.File.Exists(At("app", "B", ".data", "identity.key"))).IsTrue();
await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue();
```
A question that waits is checked on the goal and on the outside world: `ran.result.Exits`, the next step not run, the
url's server with no request, nothing sent to the llm.

## Next
- Builder builds `test/plan/permission-gate/` (give-for-good, and rows 28 and 30).
- Coder implements the rest of stage 2 (row 34), stage 3 and stage 4.
- After stage 3, replace `ForGood()`/`ForTheRun()` (`PLang.Tests/Shared/Giving.cs`) with the one form left.
