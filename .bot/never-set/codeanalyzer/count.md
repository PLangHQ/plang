# never-set: what the stricter rule turns red (af404e6f7)

Probe: in the generated `__Live`, every slot the step gave except a name slot, an action or list of actions and
`on.event`'s `Event`; its variables asked, the slot untouched. `clause.Start` asks the clause's properties through
the same method (`on error` keeps the program's error; timeout and cache answer VariableNotFound). **A** asks the
root only, **B** the whole path. Variables that call a method are skipped, **and so are shortcuts** (first fault
below). Every suite forced.

## Counts

| | C# | `plang --test` |
|---|---|---|
| A, root never set | **8** | **14** |
| B, A plus a missing member | **18** | **19** |

Not counted: `ATeachingFile…` (red before) and the surface golden (my probe's own file).

### A

| The test wanted | Red |
|---|---|
| **Asks absence on purpose** (`assert %x% is null` / `is empty` / `is number` on one never set) | C#: `AVariableThatIsntSet_IsNull` (4 rows: isNull, isFalse, notEquals, notContains), `IsEmpty_AnUnsetVariable_IsEmpty`, `Run_FreshAppPerTest_IsolationBoundaryIsFileLevel`. plang: `math/OverflowPromoteWidens` (`%err%`), `data/operator/IsType`, `foreach/LoopItemEndsWithTheLoop`, `goal/call/ParameterEndsWithTheCall`, `condition/if/MissingIsEmpty` (`%nothere%`), `test/run/TestRunIsolatesMemoryStack…`, `channel/set/CallbackWriteReachesTheCaller`, `channel/set/explicitactor`, `file/exists/IfExists`, `variable/scoping`, `kind-is-type/…/JsonIsItemsKind`, `variable/op/VariableOps` (asks whether it exists, built as a compare on its value) |
| **Optional parameter** (the old rule) | C#: `AParameterNamingAnUnsetVariable_DoesNotFailTheCall` |
| **A real mistake** | plang: `type/text/TextForEachDoesNotIterateChars` (`%word%`), `loop/foreach/dictionary` (`%entry%`) |
| Other: only the error's key | C#: `ANamedKey_ThatHoldsNothing_IsTheStepsError(missing)`, wants `CacheKeyEmpty` |

**The real mistake.** `foreach %words%, call CountWord item=%word%` was built as a `foreach` with no item name
(default `%item%`) and a call passing `item=%word%`. `%word%` is never set; the test passes today because the goal
never reads it. Read in that `.pr`; `ForeachDictionary` is the same by its refusal.

### B adds

| The test wanted | Red |
|---|---|
| Asks a missing member on purpose | C#: `EqualsNull_AMissingProperty_IsTrue`, `IsEmpty_AMissingProperty_IsEmpty` |
| Asks an `%!app…%` member that doesn't exist | plang: `app/actor/OneDoorToAnActor` (`assert %!app.system% is null`). An error under Ingi's 2026-10-12 ruling |
| **Real name holding nothing (decision 1)** | C#: `WithNoneInPlay_AQuestionReadsNull` (5 rows), `…_AUseIsRefused…` (3 rows). plang: `HandledFlagSetWhenRecoverySucceeds`, `RetryFirst…`, `MultiActionRecovery…`, `GoalFirstReturnsRecoveryValue` |

The decision-1 rows fail inside plang's own shortcut goal: its `return %!app.error.current%` is refused. So the
null answer for `current` has to land with the check, or `%!error%` can't be asked at all.

Under A, `variable.set`'s `Value` turns nothing red, so exempting it (Ingi's "except variable.set") changes no
count. A set of a never-set name already fails today.

## Faults the shape has to avoid
1. **Asking whether `%!goal%` is there runs a goal.** A shortcut is program code, and `IsLookup` is true for it.
   Without a skip, `SystemGoalsLeftAlone` counted 10 goal starts for 7 and `Set_OfAShortcut_RunsItsGoalOnce` ran it
   twice. The test is the one `Names()` uses: `!v.Code.IsLookup || await v.Code.Root.Runs(context)`.
2. **A list of rows has no names of its own** (C below).

## Clauses
The same code as the step: yes, as one method that takes a slot (`data`) and the context. The step calls it per
generated slot; `clause.Start` calls it per `_clause.Property`, using `property.Data(context)`. No
`ICodeGenerated` member. It has to live on something both reach, such as `goal.step.action`, not in the generator.

## C. Does `Peek().Variable` see every name? No.
Read through `RealGoalLoad` from `.pr` text:

| Value | `Peek().Variable` |
|---|---|
| list, dict in a list, list in a list, dict in a dict, with `template` | the name is there |
| a `goal.call` parameter list (rows, no template on the list) | **empty** |

In a real load that list is opened and the names sit on its rows: 430 `goal.call.Parameter` and 26
`ui.render.Parameter` asks in the two suites had names only there. The check has to walk the rows of a list or dict
whose own `Variable` is empty. A list still unopened (my `RealGoalLoad` case) shows no rows without opening it.

## D. Asking `Check()` at the same spot: no
- **Red:** 11 C# (plang none): `ALengthLongerThanASpanHolds…`, `ARequiredVariableThatCallsAMethod_RunsItOnce`,
  `ARunThatIsNoBool_FailsTheGive`, `AnEndThatIsANumber_FailsTheGive`, `AnLlmThatCantSay…(empty)`,
  `AnUnreadableSettingRow…`, `ElseWithoutIf_InSettle…`, `NoLengthOfTime_FailsWithTheEndsError…`,
  `ResumingADict…`, `ResumingAnUnsignedValue…`, `WhatIsNotAnEvent_IsTheError`. It answers `PropertyType` before
  the action can answer in its own words, and calls a method twice.
- **Opens a file the action wouldn't: yes.** A passing `assert.equals(…, Message=%f%)`, `%f%` a file read and since
  gone, fails `File not found`. With the root check alone it passes.
- **The NullReferenceExceptions: partly.** A whole variable holding `"abc"` gets a named refusal. A variable holding
  null into a choice still throws it, and so does a literal `"abc"` duration. It is the actions' own fault
  (reading a declined `Value()`), so it wants its own fix.

## E. Cost of A
None. `list.range`, bytes per run, off and A, two rounds: literals 16,336 and 16,336; 1 variable 17,627 and
17,626–17,627; 3 variables 17,674 and 17,674–17,676. (Measured with the check reading the slot's own names; the
walk over rows would add its enumeration, not measured.) B's read of a path can open content (`%f.name%`), by
reading.

Probes reverted, rebuilt, tree clean.
