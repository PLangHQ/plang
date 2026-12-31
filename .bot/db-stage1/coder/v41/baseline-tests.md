# Baseline, v41

`heavy ./dev.sh test` at 8cb852d8a, before any change. planghost, 11th Gen Intel Core i5-11300H.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,107 | 29: the 28 of `EventTests`, and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the known one |
| Types | 1,446 | 0 |
| Wire | 726 | 0 |
| Data | 1,012 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,669 | 0 |

The plang tests weren't run here: the last full run on the branch is `../v38/gate-tests.md` (647, none red), and no production code changed after it.
