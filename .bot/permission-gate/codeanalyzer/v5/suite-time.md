# permission-gate — is the C# suite slower than on runtime2, and why

Modules only, `nice -n 10`, one run each, each started under load 2.0 (2026-12-28).

| | tests | TUnit duration | red |
|---|---|---|---|
| runtime2 `3911f1222` | 5972 | 137 s | 1 |
| permission-gate `b2f069fe9` | 6230 | 160 s | 1 |

The red one is the same on both: `ModulePageTests.ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`
(cause not looked at).

**+23 s (17 %), from one pair of runs.** The rest of the gap the tester saw is not this branch:
`record.md`'s 63.8 s was measured at `a9fe0e380`, which has no schema tests (`3911f1222` has 64 schema test
files), and `dev.sh`'s "Modules ~43 s" is older still.

## The new classes, alone on the branch

`Gate*` together (248 tests): **26 s wall, 107 CPU-s**. That accounts for the 23 s.

| class | tests | wall s | CPU s | |
|---|---|---|---|---|
| GateHeldFolderTests | 16 | 7.8 | 37 | races, 1000 tries |
| GateNewFileTests | 5 | 6.7 | 21 | races, 3000 |
| GatePlaceTests | 33 | 6.5 | 13 | swaps at each check, no race count |
| GatePlaceAnswerTests | 9 | 4.8 | 17 | races, 2000 and 4000 |

Every other `Gate*` class is 3–7 s wall alone, most of it process start (times taken under more load, so not
tabled).

`PermissionCheckTests` (not new) is **6 s on runtime2, 18 s here**, same CPU: the branch raised the permission's
life in three tests from 3 s to `Window` = 15 s, and they wait it out. It costs waiting, not CPU.
`SchemaStoredTests` looked doubled inside the sweep; alone it is 10 s on both sides.

The suite's largest classes overall are runtime2's own (`SchemaRuleOverRandomTests`, `SchemaStoredTests`,
`SchemaUncheckedTests`, `SchemaSharedTests`, `RefusedAnswerBuildTests`).

## How few tries still turn each red

Fix removed by a temporary switch in `filesystem/this.cs`; test counts temporarily lowered; all reverted.

| test (row) | now | enough | red with the fix out, at "enough" |
|---|---|---|---|
| 94 no overwrite (save, copy, move) | 3000 | **500** | 60 of 60; fewest 6 replaced |
| 85 four writers, four readers | 2000 | **200** | 20 of 20; fewest 39 refusals |
| 88 rotated log | 4000 | **400** | 20 of 20; fewest 39 refusals |
| 89, 90, 91, 96, 97 held folder | 1000 | **keep 1000** | see below |

* What was removed. 94: the new file is closed and opened again by name; the move checks, then renames over.
  89–97: the folder is checked, then acted in by name. 88: no reopen (`most` = 1).
* **85 goes red only with both removed** (the `" (deleted)"` answer and the reopen). With either one alone it
  stays green (3 of 3 each): the reopen covers the other. I ran only this class for that.
* **Held folder.** Against check-then-act, hits per 1000 over 12 runs average about 4–5 (`link`, `delete`) to
  about 40 (`folder`). `link` and `delete` each had one run with 0 hits. So 1000 is not too many; those two would
  miss now and then as it is.
* The reduced counts are green on the unchanged code (3 runs each). 94 and the two 85/88 tests together then save
  only a few seconds, and the largest class by CPU can't be cut. **Cutting tries won't bring back the 23 s.**
