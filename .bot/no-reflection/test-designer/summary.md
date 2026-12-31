# no-reflection — test-designer v1

**What this is:** the source generator is to write what an action's options are, so no app reflects the class at run.
These tests pin that. New tests only, no production change. Plan: `.bot/no-reflection/architect/plan/start.md`.

**Files:** `PLang.Tests/Modules/App/Modules/CatalogTests/ActionOptionTests.cs` (rows 1, 3, 4, 5, 8, 9);
rows 6 and 7 are `BoundCacheTests` and `LibraryOptionTests`.

| Row | Test | Before the code |
|---|---|---|
| 1 | EveryActionsOptions_AreWhatItsClassSays; EveryActionsOptions_SayWhichHoldRecords | green; red (no `Records` yet, read by name so it compiles) |
| 3 | AStepsAction_HasNoOptionsUntilItsStepsAreRead (`Program` and `composed`) | green: it guards a list that loads itself |
| 9 | ARootAppsFirstAskOfGoalCallsOptions_IsCheap | red (31,640 bytes, bound 29,184; the coder lowers the bound) |

The old row 3 (a type not looked up) is gone with the constructor it was for.

Also on this branch: file-in-text's 20 plang tests moved to the concept tree (19542eb97).

```csharp
var program = action.Program(null).Property.Count;   // 0: the step has written nothing
```
