# The gate, v41

`heavy ./dev.sh full` on cffba38cd, analyzers on, no build error. Only `.bot/` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 9,068 | 4 | below |
| Types | 1,446 | 0 | |
| Wire | 726 | 0 | |
| Data | 1,012 | 0 | |
| Generator | 207 | 0 | |
| Runtime | 1,669 | 0 | |
| plang | 661 | 0 | 646 pass, 1 skipped, 14 stale |

Red in Modules:

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one
- waiting for 208: `ARowATriggerOfTheFileChanges_StartsItsEventToo`, `ATriggerOfTheFileThatWritesInSetupsTable_IsStopped_WithAnEventBound`,
  `AViewOfTheFile_CanBeRead_WithAnEventBound`

The 14 stale are all of `test/plan/db/module/on/event/`: they have no `.pr` until the builder builds them. Two of them wait for 208 too:
`AnEventIsForEveryDataSourceOrForOne`, `ASetupGoalsInsertStartsNoEvent`.

Modules had 9,107 before: the 47 cases of `PreupdateTests` are gone, and 8 are new.
