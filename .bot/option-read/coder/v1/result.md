# option-read, part 1: result

**The gate:** `./dev.sh full`, once, on ec643b64e, a clean tree.

| Suite | Total | Red |
|---|---|---|
| Modules | 6861 | 1 |
| Types | 1112 | 0 |
| Wire | 701 | 0 |
| Data | 987 | 0 |
| Generator | 205 | 0 |
| Runtime | 1650 | 0 |
| C# in all | 11,516 | 1 |
| plang | 492 | 0 (491 pass, 1 skipped, 0 stale) |

The one red is the baseline's: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (the container runs as root). Skipped: `/app/type/duration/DurationPartsAndCompare`. All 9 plang tests of the plan pass.

## What changed

| Where | What |
|---|---|
| `PLang/app/data/option.cs` | `data.option<T>`: `Fail` keeps the error and throws it, `Given()` takes that stop |
| `PLang/app/data/this.cs`, `this.Result.cs` | a read of a failed data goes through `Fail` again (`Value()`, `Held()`); `Fail` is virtual; the internal `Option<T>()` |
| `PLang.Generators/Emission/Property/Data/this.cs` | the step's row and a setting's are options; `Parse` and `Check` ask with `Given()` |
| `PLang/app/event/clause/this.cs` | a clause that can't be read ends as a missing variable does: the answer, or in the failure's list |
| `on.error` (`RetryCount`, `Ignore`), `on.cache`, `file.read` (`Type`), `variable.set` (`Type`, `Default`), `llm.query` (`Format`) | `Validate`, `Build`, `Scope` and the cache's key ask without stopping |

`Parse` of a selected option reads the copy and then the slot. Reading only the copy left the slot unread, and `variable.set`'s `Validate` looks at its `Type` with `Peek()`: six tests went red.

The rename to `option.list` was taken back: it added a type to the surface and to the decider's prompt.

## Existing tests edited (8)

| Test | Expected before | Expects now |
|---|---|---|
| `NeverSetClauseTests` K1 | a C# NullReference fault recorded before the refusal | only the refusal, `DurationParseFailed`, is recorded |
| `NeverSetClauseTests` K3 (renamed `K3_AnOptionThatCantBeRead_StopsTheLoopBeforeItsBody`) | the loop goes on past an unreadable `Parallel`; the error is the body's `Boom` | the loop stops with `ParallelInvalid` |
| `ActorChoiceTests.UnknownName_Declines_NamingTheOptions` | `Value()` answers null, the error on the slot | `Given()` answers a failed option, the same error |
| `ActorChoiceTests.VariableHoldingAnActor_Declines` | the same | the same |
| `IntPlainTests.IntPlain_UnconvertibleString_SurfacesFromError` | reads with `Value()`, then the error is there | reads with `Given()`, the same error |
| `Stage2_GetParameterLazyTests.ResolutionFailure_SurfacesAsTypedError_AtValueDoor` | the same | the same |
| `GeneratorValidationTests.GeneratedPropertyShape_UniformAcrossDataTtypes` | the generated row has `.As<…>()` | `.Option<…>()` |
| `GeneratorValidationTests.GeneratedPropertyBody_MakesTheRunsOwnDataFromTheProperty` | the same | the same; the frozen default is still `.As<` |

## Guards against the bare type (nobody asks with `Given()`)

| Row | Bare type |
|---|---|
| 5 | red (K6, K7 in C#; the plang test wasn't built then) |
| 8 | red (`ALiteralTheStepSetInATypeItsOptionIsNoLonger…`, `AKeptStepWithALiteral…`) |
| 9, 13, 14 | green |
| 1, 6 | not run: their plang tests were built after the quiet asks were in. C# tests of the build's checks (`WhatNothingMayHaveChanged_IsKnown`, `AStepThatKeepsItsCode…`) went red |

Red before the change: 2 (first case), 4, 7, 12, 15. Row 13's first test was red too, only because its step didn't stop.

## Runs

- C# sweep, 11,485 tests, on this commit's code with the old surface golden: 2 red. `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` is in the baseline (the container runs as root); `TheCoresSurface_IsThePinnedOne` is re-pinned in this commit.
- `test/plan/option-read`: 7 of 7 pass. The rest of the plang tests wait for `./dev.sh full`.

## Null through a variable, measured before the empty-variable piece

| Step | `data<T>` | `option<T>` |
|---|---|---|
| `http.request Timeout=%n%` | stops, `DurationConversionFailed` | the same |
| `timer.sleep Duration=%n%` | stops, `ValueRequired` | the same |
| `llm.query Temperature=%n%` | goes on, 1 request | stops, `NumberConversionFailed`, 0 requests |
| `llm.query Temperature=%form.temp%`, a field that wasn't sent | goes on, 1 request | stops, `NumberConversionFailed`, 0 requests |

## For the backlog

- An option's error often names neither the option nor the value: "Cannot convert text to number.", "a status is a code (404) or {code, text} — not a text". An unsent field says "Cannot convert number to number."
- By reading, not run: `on error retry %n% times` with no recovery and an `%n%` the build doesn't know is refused at build as doing nothing.

## An empty variable, and a clause's own call (decisions 24 to 33)

| Where | What |
|---|---|
| `PLang/app/data/this.cs` | `data<T>.Value()`: its value; none, `Context.Setting.Get(action, Name)`; none, the default. `action` is `Context.call.Current.Action`, asked only when it has an option of that name. No reference to the action is held |
| `PLang/app/data/option.cs` | an option is made from its name |
| `PLang.Generators/Emission/Property/Data/this.cs` | `Resolve` asks the setting and then the default itself, and reads no option |
| `PLang/app/goal/step/action/this.cs` | `Option` and `Fallback` are gone. `Refusal(name)` says why a required option stops, for `Resolve` and `Value()` |
| `PLang/app/type/item/setting/action/this.cs` | as before 66cec5b05 |
| `PLang/app/call/clause/this.cs`, new | the call of `on.error`, `on.cache`, `on.timeout`; pushed by `call.list`'s internal `Clause` |
| `goal/step/action/clause/this.cs`, `event/clause/this.cs` | a clause runs inside its call, the push in the `try` |
| `on/error.cs`, `on/cache.cs`, `on/timeout.cs` | `Handled`, the lookup and the deadline are on the wrapped action's call; a retry's attempts run in it (`call.Stand`) |
| `goal.call`, `loop.foreach` (`Parallel`), `on.error` (`Ignore`), `output.ask` (`Sensitive`), `variable.set` (`Default`) | asked with `Value()` |
| `archive/code/Default.cs`, `code/this.Snapshot.cs` | an empty `Level` or `Max` is the setting's; a provider row that holds nothing is refused, `SnapshotRowUnread` |

**What was seen red**

| Test | Red when |
|---|---|
| 20, `on.error` | the option asks the action running and the clause has no call |
| 22 | before the clause has its call |
| 23 | a retry runs in the clause's call |
| 24 | `call.action` in place of `call.clause`: the rest of the step runs twice (a mutation, reverted) |
| 25 | never: it passes before and after |
| 21 | not seen red by the coder: built and passing at ec643b64e |

**Row 24 is not as the plan says.** A run saved inside a recovery's own action can't be resumed: the action isn't in its step's code, so its frame saves index -1, and the resume refuses it ("the saved action -1 is past the end of step 1", `ActionNotFound`). It was so before the clause had a call: seen with the clause's call not yet built, and neither `goal/step/action/this.cs:32` nor `call/action/this.cs` is changed here. The C# test saves a run in a goal that stands straight under the clause's call.

**Counts** (a temporary probe in `Value()`, taken out again; one C# sweep; armed, as one class of 18 tests logged 21 empty options, each under its own action)

- Options read empty under a call that has no action: 0.
- A `data<T>` that is no option, read empty, with the name of an option of the action running: 0.
- The plang tests were not run with the probe.

**Bytes** (Debug, the least of 300 runs of a goal of one step; 799c987f3 beside this)

| Step | Before | Now |
|---|---|---|
| `list.split` | 15,768 | 15,704 |
| with `on.timeout` | 24,440 | 27,480 |
| with `on.cache` | 34,592 | 37,104 |
| `error.throw` | 19,264 | 18,848 |
| with `on.error(Ignore=true)` | 29,992 | 30,392 |

A clause's call is about 1.3 to 1.5 KB for each time it runs; `on.timeout` and `on.cache` run twice. The two limits 66cec5b05 moved in `SchemaStaysTests` are back.

**`BoundCacheTests`** (from `origin/no-reflection`, not committed): both red here, and both red with the same numbers on 799c987f3. They bind `on.cache` with `When=before` only, so nothing is ever stored. With `after` bound too, both are green here.

**OBP.** Checked against the catalog. Fixed: `erroredCall` in `on/error.cs`, a glued name. Left: `Value()` makes the default from the property's own members (`Value`, `Type`, `Default`), which is the property's to answer; `type/property/*` is another branch's now.

C# sweep, 11,516 tests: 1 red, the baseline's. The surface golden gains `call.clause` and nothing else (decision 31).

Not covered: an action that reads its option another way than `Value()` gets no setting from it: `View.Option` (http's headers, a program's environment and arguments), `error.throw`'s `Message` and `FixSuggestion`, `math`'s numbers (`Value<number>()`), `llm.query`'s `Schema`, `Format` and `Tool`. For part 2, with `timer.start`'s `Name` (`Clr<string>("default")`).

## After the review (decisions 37, 38, 40)

Test 26 is `OptionBuildTests`: every option of every action, given `%unknown%`, `%banana%` (known to be a text), `"none.schema.json"` and `5`, walked with `Scope` and `Build`. With `%unknown%` every option but `on.error`'s Recovery, which takes no variable, is walked. Each quiet ask taken back:

| Ask | Throws with | Now |
|---|---|---|
| `variable.set` Type | `"none.schema.json"` (never a variable: runtime2 didn't read one that holds a variable either) | quiet |
| `variable.set` Default | `%unknown%`, `%banana%`, the literal | quiet |
| `file.read` Type | `%unknown%` | quiet |
| `llm.query` Format | `%unknown%` | quiet |
| `on.error` RetryCount | `%unknown%`, `%banana%` | quiet |
| `on.error` Ignore | `%unknown%` | quiet |
| the generator's `Check` | `%banana%`, about 176 options | quiet |
| the generator's `Parse` | the literal, about 125 options | quiet |
| the generator's `Parse`, a selected key's copy | `goal.call(Name=5)` | quiet |
| `variable.set` Name | nothing: the reader refuses what isn't a name | as runtime2 |
| `loop.foreach` Item | nothing, the same | as runtime2 |
| `goal.call` Parameter | nothing, whatever argument list or variable was tried | as runtime2 |
| `on.error` Recovery | nothing: the reader takes only a list of actions | as runtime2 |

The module asks were taken back together, the test naming each action and option that threw; `Parse` and `Check` together, told apart by the value. The copy's throw was seen in a probe; the `5` case was added after it and not itself run against that revert.

Test 27 is `ASettingThatCantBeRead_BehindAPlainEmptyData_IsNeverTheDefault`, red before the fix. It covers the stop after the setting; no test covers the one after the default.

Older, found by test 26 and not changed: a text given to an option of type snapshot (`snapshot.resume(Snapshot=%x%)`, `%x%` a text) throws a `JsonReaderException` out of the walk (`PLang/app/snapshot/this.Wire.cs`, `Create`). The test leaves that pair out.

`./dev.sh test` on the finished code, once: Modules 6866 (1 red), Types 1112, Wire 701, Data 987, Generator 205, Runtime 1650: 11,521, the red the baseline's.
