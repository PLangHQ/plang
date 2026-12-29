# no-reflection — test-designer v1

**What this is:** the source generator is to write what an action's options are, so no app reflects the class at run. These tests pin that.

**What was done:** rows 1 and 3–9 of the plan's test table (files in `v1/plan.md`). New tests only, no production change.

| Row | Test | Today |
|---|---|---|
| 1 | EveryActionsOptions_AreWhatItsClassSays | green |
| 3 | ACall_DoesNotLookUpTheTypeOfAnOptionTheStepLeftOut | red |
| 4 | AnOptionTheActionNoLongerHas_AsksForARebuild, AStepNamingAChannel_IsNotAnOldPr | green |
| 5 | AMissingVariableInAnOption_StopsTheStep (4), ANameOption_IsNotReadAsAVariable | green |
| 6 | TwoRequestsDifferingInAnOption_…, TwoSecretsInASensitiveOption_… | green, both sides bound (architect's call) |
| 7 | AnActionFromAnAddedDll_HasItsOptions | green |
| 8 | ManyAppsAskingAtOnce_EachOptionIsThereOnce | green |
| 9 | ARootAppsFirstAskOfGoalCallsOptions_IsCheap | red (29,184 bytes, bound 29,184) |

**Finding (row 6):** one `on.event` holding `on.cache` binds only its `When` side. `before` looks up, nothing ever stores, and nothing refuses it: the same request is sent again. Probed with both sides bound (not committed): both cases pass, so the key does tell the two apart.

**Next:** the architect decides what row 6 should do; the coder lowers row 9's bound.

```csharp
var formal = $"on.event(Event=%!app.module.{action}.on.start%, When=before, Action=on.cache(Duration=\"10m\"))";
```
