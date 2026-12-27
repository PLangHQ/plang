# permission-gate: baseline, 8d150bebc

C# (`./dev.sh test`), load 10 to 13:

| Suite | Total | Red |
|---|---|---|
| Modules | 6018 | 28 |
| Types | 1108 | 0 |
| Wire | 698 | 0 |
| Data | 983 | 0 |
| Generator | 194 | 0 |
| Runtime | 1582 | 0 |

The 28: 27 are the plan's expected reds (21 `GateEventTests`, 2 `GateListingTests`, 4 `GiveBuildTests`/`GiveOptionTests` on
`Always`); the other is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before the branch (the tests run
as root, which reads every file).

Plang (`./dev.sh ptest`): 7 tests could not load, no `.pr` (`test/plan/permission-gate/`, to be built).
