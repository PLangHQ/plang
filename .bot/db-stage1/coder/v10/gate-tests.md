# The gate, run 4

`heavy ./dev.sh full` on 8c17e2045 (planghost), analyzers on, no build error. Only `.bot/` and `Tools/Bench/record.md` changed after it.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,583 | 108 | 107 stubs for later runs (`Not implemented`; 145 before this run), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before this run too |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | |
| plang | 578 | 0 | 550 pass, 1 skipped, 27 stale: 25 as before, and this run's two new goals. The builder builds nine of the 27 |

No name is red that wasn't before.

Mutations, each reverted: the link beside the database not refused, the run's open rows not read before a step, the mark
not looked for again inside the transaction, a sub app on its maker's folder running Setup, no five-second limit, the
marks table not refused. Each turned at least one test red. With the open rows not read, `ACalledGoalsSelect_SeesWhatWasWritten`
is the red one; `ASecondSelect_SeesWhatWasWrittenSinceTheFirst` stays green, so it doesn't guard that reading.
