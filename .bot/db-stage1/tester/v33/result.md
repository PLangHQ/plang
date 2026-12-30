# tester v33: run 9 round 3 (code 9eab2335b, judged at 32ff7ef7c): PASS

planghost (i5-11300H, 8 cpus). v32's findings are closed; no new ones.

## Run

- db C# tests, clean code: 926, 924 green; the 2 red are the `SelectReadingTests` stubs in the baseline.
- `DatabaseOpenTests` and `DataSourceStackTests` (the two rewritten timing tests): 30 rounds, 0 red (load 8 to 25).
- Full suites not rerun: `coder/v33/gate-tests.md` on 9eab2335b (C# 12,936, 3 red, all in the baseline by name; plang 582:
  573 pass, 0 fail, 1 skipped, 8 stale, run 10's). Only `.bot/` changed since.
- No coverage.json and no plang test (run 10's, by the brief). `plang build` not run with keys.

## Mutations: 13, all red

| Break | Red |
|---|---|
| `Union` answers the first data source alone | `OnTwo_ThePr_SaysWhatIsTouchedInEither` |
| a create of `Setup` on another data source is not refused | `ACreateOfSetup_OnAnotherDataSource_StopsTheBuild` |
| `Setup` taken as a setup goal | `SetupAsASetupGoal_StopsTheBuild` |
| no `IsShown` for a data source's name | `ADataSourceNameTooLong_IsLeftOutOfWhatTheWriterIsShown` |
| no exemption for a step with a body | `AnIfWithADbStepUnderIt_InASetupGoal_IsTaken` |
| `written.UnionWith(Bound(..))` gone | `WhatAnEarlierActionOfTheStepWrote_IsReadInASetupGoal` |
| `_none` fixed to `plang_none` | `AnUpsertByNothingUnique_IsRefused_WhateverItsColumnsAreNamed` |
| `Over` drops `_over` | `HowManyGo_ForWhatIsOpened` (2 rows) |
| `_count++` also when another was first | `TwoOfOneName_AreOne_AndItGoesOnce` |
| `_count--` also when nothing was removed | same |
| `build.setup.Top` takes every goal | `AGoalUnderAnotherFilesOwn_IsNoSetupGoal` |
| `Freed` does nothing | `WhenAllAreInUse_…`, `MoreThanTheMostAreOpen_…` |
| one used since it was found is closed anyway | `OneThatWasFoundToGoNext_AndIsUsedSince_Stays` and 3 more |

## Open, none for the coder

- Point 23 (`.isCached`) needs a yes to the surface change (coder v33). Architect.
- Security 17, 18, 19: low, backlog.
