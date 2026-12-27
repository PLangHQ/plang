# test-designer summary: permission-gate

**Version:** v1

## What this is
Tests for the plan that stops an app opening the permission gate for itself, lets a recursive listing skip what it can't
read, makes a permission last for the run unless the step says longer, asks an overwrite's deletes as deletes, and
(stage 5) lets only the path reach the disk.

## What was done
Tests for rows 1 to 48 and 50 to 96, but for 36 (dropped), 38 and 49 (the coder's) and 39 (not mine). The "Today" column of
`architect/plan/test.md` says what each run showed. Nothing under `PLang/` or `os/` was touched.

| Rows | File (`PLang.Tests/Modules/App/Modules/permission/`) |
|---|---|
| 1-27 | `GateEventTests`, `GateStaysTests`, `GateListingTests`, `GateWaitsTests`, `GiveBuildTests`, `GiveOptionTests` |
| 28-33 | `GateSweepTests` |
| 34, 37 | `GateListingTests`, `GateWaitsTests` |
| 35, 40-46 | `GateDiskTests`; the compile test of 44 is `PLang.Tests/Generator/Generator/Diagnostics/FilesystemBanTests.cs` |
| 47, 48, 50-52, 58, 60 | `GateArchiveTests` |
| 53-57, 59 | `GateStreamTests` |
| 62, 63 | `GateCompressedTests` | |
| 66-73 | `GatePlaceTests` | |
| 85-88 | `GatePlaceAnswerTests` | |
| 89-93, 96 | `GateHeldFolderTests` | |
| 94, 95 | `GateNewFileTests` | |
| 61 | `GateClearTests` (the coder's file; its row-60 doubles taken out) | |

Plang tests: `test/plan/permission-gate/` (index `start.goal`). Rows 28, 30, 40 and 52 are not built yet. Two of their
fixtures hold a `.data/identity.key` committed with `git add -f`. Until stage 4 is in, row 28's test deletes its one:
restore it with `git checkout` after a run.

Red at the last run: rows 53-57, 14, 14b, 34, 35 (decision 35: a listing goes through links) and `DownloadActionTests`' two cap tests (33), all before the coder's push.
tests run as root.

## Code example
A refusal is checked on what happened, not only on the error:
```csharp
await Assert.That(System.IO.File.Exists(At("app", "B", ".data", "identity.key"))).IsTrue();
await Assert.That(result.Error is global::app.error.StoreDenied).IsTrue();
```
A permission is given with a place as the asker's gate takes it (`Place(app, absolute)`): a bare `/tmp/...` is read from
the app's root. An "asks nobody" or "reports nothing" assert has a control that shows the same channel does speak.

## Next
- Builder builds `test/plan/permission-gate/`.
- Coder implements stages 4 and 5.
