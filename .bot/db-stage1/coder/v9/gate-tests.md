# The gate, run 3

`heavy ./dev.sh full` on 465d0efcf (planghost), analyzers on, no build error. Only `.bot/` and `Tools/Bench/record.md` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,526 | 146 | the same as before the run: 145 stubs for later runs, and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1,223 | 0 | |
| Wire | 701 | 2 | **new:** `StageOnesAnswer_RendersThePinnedStageTwoQuestions`, `StageOnesAnswer_ThroughBuildPick_RendersThePinnedStageTwoQuestions` |
| Data | 1,017 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,658 | 0 | |
| plang | 576 | 0 | 542 pass, 1 skipped, 33 stale: 25 as before, and this run's 8 goals, which the builder builds |

The two new reds compare the decider's second question with its pin. The brief leaves re-pinning them to the builder.
The likely cause is the new word `row` in the list of types; I haven't read their diff, which is too long for the test to
print, so read it before accepting the pin.

One earlier full sweep, before the commit, ended with a segmentation fault in Modules. My own new test cloned a table
holding a plang value, and `item.Clone()` copies the whole app then. A plain dict does the same (2.3 s and 33 MB for one
text), so it's older than the branch: `.bot/architect/backlog.md`. The test clones raw values now.
