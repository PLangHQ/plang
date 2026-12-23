# build-checks: the coder

**Version:** v1. Plan: `../architect/plan/start.md` (stages 1-3).

## Baseline (before the first change, 45dfb1863)

- C#: the known red only, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root reads a mode-0 file).
- plang: 335 total, 334 pass, 0 fail, 1 skipped, 0 stale.

## Stage 1: ask before refusing (the C#, done)

**What this is.** Before a build refuses the writer's answer because of what the decider said about ONE action, it asks
the decider plainly about that action. A question is an answer: `build.match` answers a list of the questions still open
(empty: none), and an error from it means refused.

**What was done**
- `goal/step/question/this.cs`: a question. It holds what it is about and says what its answer means (`Refused`).
  - `question/number`: was `goal/step/unwritten`. Stands at 0.5 or more.
  - `question/action`: an action, with its `Place`. In `Main` or `Recovery` it stands at 0.9 or more; `Left` (the code
    leaves it out) stands under 0.5. A question with no answer refuses.
- `goal/step/pick/list/this.cs` `Agree`: answers its questions beside its refusals and warnings.
- `goal/step/list/this.cs` `Read`: numbers and actions in one list; answers `data<list>`.
- `module/build/match.cs`: typed `data<list>`.
- Gone: the error `UnwrittenNumber` (it is still the key of a refused number's cause), `Details.numbers`, "only goal.call
  may be held", and "X isn't one of step N's actions" on a line that doesn't parse.

**What a template reads on a question**

| Name | Holds |
|---|---|
| `Kind` | `"Number"` or `"Action"` |
| `Id` | `s0_on.error.RetryCount=1`, `s0_@main.x.y`, `s0_@recovery.x.y`, `s0_@left.x.y` |
| `Step` | the step's index |
| `Text` | the step as written |
| `Code` | the step's line in the answer, formal |
| `Action` | `module.action` |
| `Place` | an action's: `"Main"`, `"Recovery"`, `"Left"` |
| `Property`, `Value` | a number's |

**What a run showed** (`RefusedAnswerBuildTests`: a whole build by the builder's own goals, decider and writer mocked)
- Before: a denied number written again ended the build as `UnwrittenNumber`, nothing saved, as the plan read it. It did
  not go round: the writer was asked twice, since a clause doesn't answer a failure inside its own recovery.
- The plan's goals (`Match`, `Confirm`, `FixSteps` once) were tried in a throwaway copy: the build ends `StepsBroken`, the
  step alone is broken, the writer was asked twice.

**Red until the builder's goals are in:** the two cases of `ADeniedAnswerWrittenAgain_LeavesItsStepBroken_AndTheOthersBuilt`.
With today's goals a step with an open question isn't saved: the goal is refused (`GoalInvalid`).

**Unchanged, seen on the way:** an unlisted action in the body of an action that is itself held (a recovery's
`condition.if { … }`) isn't checked against the list.

## What's left
- Stage 2: a call to a goal that isn't there is a warning.
- Stage 3: a null takes an `add` and a member write.
