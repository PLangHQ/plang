# Baseline, 22e20ea9b (before any code)

| Suite | Total | Red | Which |
|---|---|---|---|
| Data | 971 | 0 | |
| Generator | 195 | 0 | |
| Modules | 2154 | 99 | 97 NeverSet, `ANamedKey_ThatHoldsNothing_IsTheStepsError`, `ATeachingFileThatCantBeRead_…` (known: root reads a mode-0 file) |
| Runtime | 1504 | 8 | the plan's: `OutsideOne_IsNull`, `Error_WithNoneInPlay_HasNoCurrent`, `Dot_WithNothingInside_IsNull`, `AParameterNamingAVariableNeverSet_*` (2), `WithNoneInPlay_*` (3) |
| Types | 1096 | 1 | the plan's: `Current_WithNothingInside_IsNull` |
| Wire | 694 | 0 | |

plang: 5 rebuild needed, 1 no .pr, 3 failed (`plan/never-set`: isNull/NeverSetStops, call/NeverSetParameterStops,
write/NoErrorPrintsNothing).

Red only when its class runs alone, on this commit too: `TimeoutAfterTests.After_ParentCancellation_PropagatesException`
(the actor's events load on their first ask, under a token the test has already cancelled).
