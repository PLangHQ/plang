# Baseline, before v3 (webserver stage 2, run 1)

`./dev.sh full` on the unchanged tree at daa6c732f.

| Suite | total | failed | skipped |
|---|---|---|---|
| Modules | 7365 | 127 | 6 |
| Types | 1311 | 0 | 4 |
| Wire | 714 | 0 | 5 |
| Data | 989 | 3 | 7 |
| Generator | 207 | 0 | 4 |
| Runtime | 1681 | 1 | 6 |
| plang | 597 | 0 failed, 30 stale (no .pr) | 1 |

The reds, all known:
- Modules: the stubs in `PLang.Tests/Modules/App/Modules/webserver/` (every one `Assert.Fail("Not implemented")`), `OnEventTests.AtBind_TheRefusalNamesWhatWasAskedFor` (row 48), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (the container runs as root, old).
- Data: `SubAppSettingTests.ASettingTheSubAppHasNot_IsItsMakers_AndItsOwnStaysItsOwn` (row 44), `CalledGoalChangedTests.AGoalNoLongerBuilt_IsRefused_TheNextOfItsNameDoesNotRun` twice (row 47).
- Runtime: `LoaderAsksTests.AHeldGoalCalledInALoop_AsksTheDiskOnceASecond` (row 46).
- plang: the 30 tests under `test/plan/webserver/`, which the builder has not built.
