# option-read, part 1: result

Open: null through a variable (decision 17). `data.Value<T>()` is untouched, so an option that may be left out still stops on it. `./dev.sh full` waits for that piece.

## What changed

| Where | What |
|---|---|
| `PLang/app/data/option.cs` | `data.option<T>`: `Fail` keeps the error and throws it, `Given()` takes that stop |
| `PLang/app/data/this.cs`, `this.Result.cs` | a read of a failed data goes through `Fail` again (`Value()`, `Held()`); `Fail` is virtual; the internal `Option<T>()` |
| `PLang.Generators/Emission/Property/Data/this.cs` | the step's row and a setting's are options; `Parse` and `Check` ask with `Given()` |
| `PLang/app/event/clause/this.cs` | a clause that can't be read ends as a missing variable does: the answer, or in the failure's list |
| `on.error`, `on.cache`, `goal.call`, `file.read`, `variable.set`, `loop.foreach`, `llm.query` | `Validate`, `Build`, `Scope` and the cache's key ask without stopping |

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

## Null through a variable, measured

| Step | `data<T>` | `option<T>` |
|---|---|---|
| `http.request Timeout=%n%` | stops, `DurationConversionFailed` | the same |
| `timer.sleep Duration=%n%` | stops, `ValueRequired` | the same |
| `llm.query Temperature=%n%` | goes on, 1 request | stops, `NumberConversionFailed`, 0 requests |
| `llm.query Temperature=%form.temp%`, a field that wasn't sent | goes on, 1 request | stops, `NumberConversionFailed`, 0 requests |

## For the backlog

- An option's error often names neither the option nor the value: "Cannot convert text to number.", "a status is a code (404) or {code, text} — not a text". An unsent field says "Cannot convert number to number."
- By reading, not run: `on error retry %n% times` with no recovery and an `%n%` the build doesn't know is refused at build as doing nothing.
