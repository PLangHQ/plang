# never-set: the two probes before the plan (at e472a2499)

Run with temporary probes, switched by environment, every suite forced, all reverted. Pattern 12 (second answer) is why
probe 2 (b) is wrong: whether an option's value will do is answered where the handler opens it, and (b) answers it again
afterwards.

## Probe 1: the rule, with decision 1

| | C# | `plang --test` |
|---|---|---|
| The rule | 8 | 15 |
| Decision 1 | 8 | 1 |

Not counted: `ATeachingFile…` (red before), the surface golden and two `GeneratedExecuteAsync_*` generator tests (the
probe's own text).

**The rule, C#:** `AVariableThatIsntSet_IsNull` (4 rows: isNull, isFalse, notEquals, notContains),
`IsEmpty_AnUnsetVariable_IsEmpty`, `Run_FreshAppPerTest_IsolationBoundaryIsFileLevel`,
`AParameterNamingAnUnsetVariable_DoesNotFailTheCall`, `ANamedKey_ThatHoldsNothing_IsTheStepsError(missing)`.

**The rule, plang:** `math/OverflowPromoteWidens`, `data/operator/IsType`, `type/text/TextForEachDoesNotIterateChars`,
`loop/foreach/dictionary`, `loop/foreach/LoopItemEndsWithTheLoop`, `goal/call/ParameterEndsWithTheCall`,
`condition/if/MissingIsEmpty`, `test/run/TestRunIsolatesMemoryStack…`, `channel/set/CallbackWriteReachesTheCaller`,
`channel/set/explicitactor`, `file/exists/IfExists`, `variable/op/VariableOps`, `variable/scoping`,
`plan/kind-is-type/…/JsonIsItemsKind`, `app/actor/OneDoorToAnActor` (`%!app.system%`, the whole path).

**Decision 1, all ask for "unset" on purpose:** C#: `Error_WithNoneInPlay_HasNoCurrent`, `Dot_WithNothingInside_IsNotFound`,
`OutsideOne_IsUnset`, `Current_WithNothingInside_IsUnset`, `GoalsTypeNamesNoSettings_ItsListDoes`,
`WithNoneInPlay_AUseIsRefused_AndATextKeepsItsName` (`%!error%`, `%!event%`, `%!test%`). plang:
`app/callstack/ErrorVarIsNullOutsideHandler`: it wants `set %check% = %!error%` refused. It now succeeds, so the on.error
never runs and the next step is refused for `%caught%`.

So decision 1 also means: **`set %y% = %!error%` with no error sets null** instead of failing.

### Your `%user.phone%` case: confirmed

| `call Sms phone=%user.phone%`, Sms: `assert %phone% is null` | |
|---|---|
| today | passes |
| the rule | refused: `%phone% is not set` |
| the rule, the call binds null | passes |

**Binding null (goal/call.cs `Bind` and foreach.cs `Bound`) turns nothing red**, C# or plang. I ran the call case, not a
foreach one. The other ways a missing member could leave a name unset already fail today: `return %user.phone%` and
`set %q% = %user.phone%` are both refused.

### Bytes per run of the row walk (TieredPGO off, two rounds each)

| goal.call parameters | off | on |
|---|---|---|
| 0 | 20,913 / 20,913 | 20,913 / 20,912 |
| 1 literal | 27,513 / 27,513 | 27,513 / 27,513 |
| 3 literal | 35,755 / 35,755 | 35,754 / 35,754 |
| 1 `%var%` | 32,241 / 32,240 | 32,240 / 32,240 |
| 3 `%var%` | 49,955 / 49,955 | 49,955 / 49,955 |

No measurable cost. Checked that the walk runs: the list's own `Variable` is empty, its rows are walked, `x` has one name.

## Probe 2: a declined option, answered after the run

| | New red, C# | New red, plang |
|---|---|---|
| (a) only when the handler threw | none | none |
| (b) also when it succeeded | none | none |

The suites barely reach it: one declined slot in both runs (`timer.sleep` `Duration` "2000", the exception half), and no
handler succeeded holding one. So I drove handlers with `%t%` = "abc":

| Step | today | (a) | (b) |
|---|---|---|---|
| `timer.sleep` Duration | NullReference | DurationParseFailed | same |
| `math.add` / `subtract` Overflow, Precision | NullReference | ChoiceInvalid | same |
| `loop.foreach` Parallel | **succeeds**, runs in turn | succeeds | **ParallelInvalid, after the loop has run** |

`variable.set` Type, `error.throw` Cause, `file.read` Template and `output.write` Channel already answer their own error.

### Why (b) is wrong
It puts an error on a step whose work is done. An `on error` retry then does the work twice, and a `Returned` answer is
lost with it (by reading). `foreach` holds the declined slot and succeeds (`loop/foreach.cs:62`,
`Parallel.ToBooleanAsync()` answers false). The same guard is on terminal's `Clean`/`Keep`/`Parameter`/`Environment`,
http's `Header`/`DefaultHeaders`, llm's `Schema`/`Format`/`Tool` and `error.throw`'s `FixSuggestion` (by reading, not run;
I didn't check which of those types can decline). With (b), an http request would go out without its headers and the step
would fail after the server took it.

If a given option that was declined should fail the step, the handler has to say so where it opens it, before it works:
`foreach` first. (a) is safe on its own: it only changes what a failure says.

(a)'s message names no option or variable: `Cannot parse 'abc' as duration — …`.

## A clause with "abc": neither half reaches it

A clause's handler never goes through the generated dispatcher.

| Step | today |
|---|---|
| `set …, timeout after %t%` | the action never runs; ServiceError "NullReferenceException", no step |
| the same with `on error` | the same; **the on.error does not run** |
| `set …, cache for %t%` | the action **runs**, then the step fails the same way |
| `on error retry %t% times` | no retry, the program's error; nothing says "abc" |
| `on error %t% ignore` | ignored, order silently the default |
| `on error ignore=%t%` | **ignored** ("abc" is true) |

**Where the exception ends up:** out of `Begin`/`End`, through `clause.Start` and `Attempt`, past `DispatchAsync` (not
in it), to the step's action walk (`goal/step/action/list/this.cs:60`), which wraps it with `FromException`. So the
action's `on.error` is skipped (run), and so are the actor's error and after events (by reading).

For the plan: `timeout` and `cache` should open their duration and answer its error (`context.Error(After.Error)`), which
`on.error` can then catch (by reading). That covers `timeout` (before the action); `cache` reads `Duration` only in `End`, so it
should read it in `Begin`, or the work runs and then fails.
