# test-designer: allow-list

**Version:** v1

**What this is:** `goal.call` gets `Allow`, the goals a step may call when the name is in a variable.

**What was done:** the plan's tests. Not compiled, built or run.
- `PLang.Tests/Modules/App/Modules/goal/AllowListTests.cs` (rows 7-14, and a `%g%` goal that isn't the listed one)
- `test/plan/allow-list/` (rows 1-6, to be built by the builder once `Allow` exists)

**Example:**

```csharp
await Refused(await Run("goal.call(Name=\"Show%suffix%\")"), "allow", "ran");
await Ran(await Run("goal.call(Name=\"Show%suffix%\", Allow=[\"ShowPrice\"])"), "ran");
```

**After the architect's rulings (decisions 7 to 9):** rows 15 and 17 added; row 16 in `UnreachedTests` (renamed
`AFileWithADynamicCallAndNoList_WarnsAboutTheList_AndAboutNoGoal`); a list given in `OnEventTests`, `SchemaSentTests.S520a`,
`PlangGoalAnswerTests.S433_TheSameBytes…`, `ASentGoal_IsNotRun` and `test/module/goal/dynamic`. The two `.goal` files
need the builder; their `.pr` is stale until then.

**Open:** `AGoalMadeByAsGoal_NeedsTheList` stays red after the code if `as goal` declines a text: tell the architect.

**Next:** coder.
