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

**A body inside a held action** (decision 15): what a recovery runs is the recovery's, its bodies too, so an unlisted action
there is asked about (`Recovery`); in a callback's or an event's body it is refused. A held `goal.call` is let through.

## Stage 2: a call to a goal that isn't there (done)

- `goal/step/action/this.Callee.cs` `Called`: one walk that answers each name called and what finding it answers. `Callee`
  keeps the goals.
- `goal/this.Callee.cs` `Missed`: a file's own calls whose goal isn't there (`GoalNotFound`, `GoalNameClimbs`), its private
  goals' too.
- `build.unreached` warns each, before `Unreached` is asked:
  `'Start' in /Start.goal step 2 calls SendMial: goal 'SendMial' was not found in /: …`
- A setup goal's calls aren't asked, since the walk leaves setup goals out.

## Stage 3: a null takes an `add` and a member write (done)

- `variable/list/this.cs` `Ensure`: a name that holds null gets its birth through `Replace`.
- `variable/code/this.cs` `Ensure`: a path (`%user.cart%`) writes its birth only over the binding it was read from, and reads
  again when that is newer. Before, a row added between the read and the write was lost.
- A member kept beside a text goes when the variable is set to null. One saved beside a null (before this change) stays
  beside it; the dict's own member is read first.
- Tests: `NullBirthTests` (Data), `AnAddToACallersNull_…` in `TaskTests`.

## What's left
- The builder's line: `FixSteps` only on `on.error(Key="StepsRefused", …)` (decision 18). Until it is in,
  `ADeciderDownWhileItConfirms_EndsTheBuild_TheWriterAskedOnce` is red.
- The codeanalyzer's read of the write-back move; `dev.sh full` is the tester's.

## `Read` split (done)
`goal/step/this.Judge.cs`: a step reads its line (`Read`) and judges its code (`Judge`: refusals, questions, warnings).
`step.list.Read` splits the answer, goes through the steps in order and gathers. It keeps answering the questions, the scope
walk and the freeze: they need the read's answers, its scratch store and the build's own context.

## The codeanalyzer's v1 on stage 1 (done)
`Place.Inside` names what was a null (refused, never asked), `questions` is typed, and these are pinned, each seen red under a
mutation: the number's half (0.5, 0.49), the held action's 0.89, a left-out action whose module is certain, an unlisted
action in a body, and a query beside an open question (not written back until it is answered).

## The tester's v1 (done, but for the builder's line)
A query with nowhere to write its answer (`sort [3, 1, 2]`, no destination) ended the build as `NoWriteBackTarget`: the
step kept its code, so the retry's line was set aside. Shown by a whole build, red first.
- `goal/step/this.Route.cs`: the write-back, moved from `build/code/Default.cs` to the step.
- `step.list.Read` asks it of each step that stands, once no question is left. One that can't is refused like any other:
  open again, its reason in `step.Error` (cause `NoWriteBackTarget`), named in `Details["steps"]`, key `StepsRefused`,
  together with the other steps' refusals, since the writer is asked again only once.
- A step's warnings are added after that, so a refused step leaves none.

**A step with no code always says why** (decision 19). `Read` gives a step left open by its questions an `Error` too
(`StepUnconfirmed`, the questions' messages as its causes); the read with the answers clears or replaces it. So a decider
that goes down while the retry is confirmed leaves the step broken with that reason, the other steps saved, and the build
ends `StepsBroken` with the decider's error among its causes. Before, it ended `GoalInvalid`: "the compiled step has no
actions".

Tests: `RefusedAnswerBuildTests` (a decider's yes, a decider down in the first and in the second confirm, the query's three
cases) and `NullBirthTests.ANullALoopIsAt_IsBornOnTheItem_TheRowsStayNull`.
