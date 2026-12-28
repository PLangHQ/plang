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

**Open:**
- `test/module/goal/dynamic` calls `%goalName%` with no list: goes red, the builder gives it a list.
- `OnEventTests` calls `%target%` with no list (its recovered case): expected to go red.
- `SchemaSentTests.S520a`, `PlangGoalAnswerTests.S433_TheSameBytes…` and `test/plan/schema/.../ASentGoal_IsNotRun` call a
  sent goal with no list: they would stay green for the list, not for the goal being data.
- `UnreachedTests.AFileWithADynamicCall_WarnsAboutNothing`: the plan doesn't say what a file with an unlisted dynamic call warns.
- The plan doesn't say what `call A, allow B` does (a name written out, with a list).

**Next:** coder.
