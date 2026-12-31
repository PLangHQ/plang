# Stage 2, run 2, the rest: the four fixes

The brief: `../../architect/plan/brief-stage-2-run-2b.md`. No member was added to the locked core. The surface golden moves by `code`'s overrides (104) and `error.id` (105). No decider pin moved.

## 1. A redirect ends the request's goal (103)

Seen red first, with a client that follows nothing: ten places to say it, each asked twice (`AnswerTests.ARedirect_EndsTheRequestsGoal`).

- `response.redirect` is a return out of every goal (`Returned`, as `goal.return`) and cancels the event it is said in (`Handled`, as `on.cancel`).
- The answer ends in the same moment, so nothing can be written to the 302, not by work started in parallel either. Cookies said before it go with it.
- The request starts no page's goal once its answer has ended. This is the check that holds when the redirect was said inside an event on one of the guard's own steps, where the cancel stops at that step.

Two things outside the module would have undone it, and are changed:

- **`on.cache`** kept the answer of a guard that redirects. The second visitor would have got the kept answer, no redirect, and the page. An answer that stops more than its own action is not kept now, a cancel's too.
- **`on.error`** with the recovery first and a retry after it ran the action again after the redirect, and went on when that worked. A recovery that returns out of the goal ends it now.

**Where steps still run after a redirect:** when it is said in work started in parallel, or in an event *after* a step. The visitor has the 302 and nothing more can be written, but the goal that is running goes on. `goal.return` is the same there.

## 2. A received page is asked as its text (104)

On a received html page, against a text, as they were:

| Asked | Was | Now |
|---|---|---|
| `contains` | false, always | as text has it: whatever the case; an empty text is in every page |
| `equals` | an error, "'code' and 'text' values cannot be compared"; false between two equal pages | the characters, whatever the case |
| `starts with`, `ends with`, `is empty` | right | the same |

`<` and `>` on a page are an error still.

## 3. `%error.id%` (105)

Readable, as `message` is. A C# test saves it in the error channel's goal and finds the visitor's number.

## 4. The rule for a name

`type/answer/name/this.cs`, asked by the header and the cookie, each with its own message.

## 5. Found by the gate: a slow goal could be a 500 and not a 503

The first gate, on `e5c93db0f`, had `RequestTimeout.test.goal` red (500 where 503 is right). It was run 2's fault, in `type/request/this.cs`: when the time is up the goal is cut, and one that ended before the time was seen to be up answered with its own cancel. Now a goal is late when its time was up as it ended, whichever is seen first.

It doesn't show on a quiet machine. I put a 50 ms pause between the cut and the signal: five tests red without the fix, none with it. The pause is gone; `AGoalCutByItsTime_IsAlwaysA503` stays, but it guards the race only on a loaded machine.

## Found, not mine to change: a cancel can be lost

```plang
Guard
- cancel it
- set %x% = 1
```

With a step after it, `on.cancel` cancels nothing: **the page's goal runs.** The step loop (`goal/step/list/this.cs:50`) stops on a failure, a return and an exit, not on a cancel, so the last step's answer takes its place. As the last step it works (`ACancelledRequest_NeverStartsItsGoal`). It is older than the branch and true for every event, so it is in the backlog and for the architect to rule on: a guard that cancels early is open today.

## Smells checked on the diff

Fork, second answer, stray helper, stored twice, creative name, verb+noun, flat copy. New names: `answer.Redirect`, `answer.HasEnded`, `answer.name` with `IsAllowed`, `request.Redirect`.
