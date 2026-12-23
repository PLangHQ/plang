# build-checks

Two fixes to how a build judges the writer's answer (Ingi's yes, 2026-12-23: cleanup-errors, decision 15), and one to what a null does, so that `clear %cart%` can be taught as a set to null (Ingi, 2026-12-23: decisions 8 and 9 here). The branch is cut from `cleanup-errors` when that one is done.

## Why

This step, from plang's own permission code, builds right 2 times of 3 on Luna:

```
- on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry
```

The writer's first answer is right: `permission.request` in the recovery. The decider hadn't listed that action, so the build refuses it: "only goal.call may be held without being listed". The writer takes the way out it was told about and writes `goal.call(Name="RequestPermission")`, a goal that doesn't exist. The build accepts that without a word.

So two things are wrong: the build refuses a right answer without asking, and it doesn't notice a call to nothing.

Of the 96 builds the builder kept, a refusal turned a right first answer wrong in 2: this one, and `clear %x%, write to %y%`.

## What changes for the developer

| | Today | After |
|---|---|---|
| The step above | right 2 of 3, silently wrong otherwise | right every time |
| `call SendMial` | builds with no warning, fails when it runs | the build says: `'Start' step 2 calls SendMial: goal 'SendMial' was not found in /` |
| A build where nothing is refused | | the same, no extra call |
| `clear %cart%` | set to null, removed, or a broken step, by chance | `%cart%` is null, whatever it held |
| `add "apple" to %cart%`, `%cart%` null | "'cart' is a null, not a list" | `["apple"]` |
| `set %stock.apple% = 2`, `%stock%` null | says ok, `%stock%` stays null | `{apple: 2}` |

## Stage 1: ask before refusing

**The rule:** before a build refuses an answer because of what the decider said about ONE action, it asks the decider plainly about that action. A yes (0.9 or more, `Near`) and the answer stands as written. A no and the refusal stands.

Two cases ask:
1. The answer **holds or uses** an action that is in the catalog but not listed.
2. The answer **leaves out** an action that is certain only because a settled module's share was taken away (`Part`). Its score comes from a forced choice among one module's actions: list.query got 0.94 there, and 0.06 when asked plainly.

The decider's answers, asked live by the builder, 5 times each (`.bot/cleanup-errors/builder/ask-the-decider.md`): the right action 0.97; a real wrong one 0.03-0.04; a made-up one 0.03-0.04.

**One place asks, not two.** The build already asks the decider about a number the words don't write as a digit: `goal.step.list`'s match answers `UnwrittenNumber`, `BuildGoal/Start.goal`'s `ConfirmNumbers` asks, and match reads the same answer again with `Confirmed`. A match answers one error, so a second key beside it could not ask about a number and an action in the same goal. So the number's question becomes one kind of question:

- `unconfirmed` (`goal/step/list/this.cs`) holds questions: a number (as today) or an action. Each knows its step, its id, its words, and what a no says. A type per kind, one shape; no `if number … else action`.
- The error's key is `Unconfirmed`, its `Details.questions` the list.
- `ConfirmNumbers` becomes `Confirm`, and the two confirm templates write each question by its own words.
- **The retry ends.** Today a number the decider denies can go round: `ConfirmNumbers` → `FixSteps` → `ConfirmNumbers` …, a writer call each lap, for as long as the writer repeats itself. `Confirm` holds no recovery of its own: it asks and reads the answer again. `Compile` recovers a refusal from it with `FixSteps`; `FixSteps` calls the same `Confirm` and recovers nothing, so a second no is the step's refusal and the step is left broken. No flag says which read is the last.
- **Two places ask:** the step's main work, and a recovery. They have words the decider was measured on. An action held anywhere else (an option's call, an event's, a body) is refused as today, without naming `goal.call`.
- `Agree` (`goal/step/pick/list/this.cs:209`) answers its questions beside its refusals and warnings, and reads `Confirmed` as the numbers do.

**The refusal's words after a no:** "`permission.give` isn't one of step 0's actions (on.event, on.error)", as `Unlisted` says today. It no longer names `goal.call`. A held `goal.call` stays allowed without being listed. A line that doesn't parse says only why it doesn't: today it adds "X isn't one of step N's actions" (the `Unlisted(named)` loop in `goal/step/list/this.cs`), which tells the writer to drop an action that may be right.

**What the decider is shown** (the builder's reading of this plan):
- Each kind is its own section of the state and prints only when it's asked about. With only numbers the text is byte for byte today's, so the numbers' pin doesn't move.
- An action's section shows the step's words, the action's description, and its module's other actions with a line each: the clear no's came with them in view.
- A question names the action **where the answer puts it**, not only whether the step uses it. The wording, measured by the builder (2026-12-23, 5 asks each, siblings in view): "Step N is `<text>`. Its code is `<the formal>`. In it, `<action>` is <the main work / the recovery that runs when the action fails>. Does the step's sentence ask for `<action>` to do that work there, or does it only mention it?" True: "the sentence asks for `<action>` to do that work there: <its description>". False: "the sentence only names it, or asks for something else in that place".

  | Asked about | "does step N use it" | the new wording |
  |---|---|---|
  | `permission.request` in the recovery (right) | 0.94-0.96 | 0.96-0.97 |
  | `permission.check` in the recovery (only named) | **0.98-0.99** | 0.25-0.30 |
  | `permission.give` in the recovery (wrong) | 0.05-0.06 | 0.46-0.53 |
  | `list.query`, left out of `clear %x%, write to %y%` | 0.03 | 0.05-0.09 |
  | the right action, in Icelandic or in words far from its name | 0.94-0.96 | 0.96-0.97 |

  A wrong action comes closer to the limit (0.53 against 0.9), so only 0.9 or more is a yes.
- An action's question has an id of its own shape, so it never meets a number's.

**Limits.**
- **A wrong yes lets a wrong answer stand.** Asked "does the step use it", `permission.check` gets a yes only because the words name it; the wording above tells a mention from a use. The builder's measuring asks it again on the real state.
- **After a no, the writer sees the names of the listed actions,** whose teaching is already in its conversation. When the right action isn't listed either, nothing shows it, and the writer may still write a goal call. Stage 2's warning is what catches that.
- A yes lets the answer through although the writer never saw that action's teaching. Its options are still read, typed and covered by the other checks.

## Stage 2: a call to a goal that isn't there

After a build, `build.unreached` walks every goal of the app and warns about a private goal nothing reaches. On the way, `action.Callee` (`goal/step/action/this.Callee.cs:17-20`) looks up each goal a call names (`goal.list.Find`), and drops the ones it doesn't find. `Find` already answers why ("goal 'SendMial' was not found in /: …").

So the same pass writes each of those as a warning, with the goal, the step and `Find`'s own words. Never a refusal: a goal may be made while the app runs.

- **Each file's own steps are asked, once, before `Unreached`'s early return.** `Callee` walks on into every goal it reaches, plang's own too, and a test's reach is made from it, so the misses don't come from there: an app isn't warned about plang's goals, nor twice about one call. And `Unreached` answers nothing for a file with one `call %name%`, so a `call SendMial` beside it would never be told.
- **Two of `Find`'s errors warn,** each under its own key: `GoalNotFound` and `GoalNameClimbs` (a `..` in the name). `GoalNotBuilt` doesn't: building one file would warn about every neighbour that isn't built yet.
- A name that is a `%variable%` is left alone, and so is a pattern (`call orders/*`).

## Stage 3: adding to a null

**The rule:** a variable that holds null takes an `add` or a write on a member as one that was never set does: `add` starts a list, `set %x.name%` starts a dict. Only null: an empty text is a text, and `add` to it is refused as today.

What asks today is `Ensure`: "what the variable holds, or, when it holds nothing, the value born there". Its two "holds nothing" checks (`variable/list/this.cs:199`, a whole name; `variable/code/this.cs:99`, a path) ask `IsInitialized`, which a null has. Both also ask whether the value is null.

- **A null's birth is a replace, not a new row.** `GetOrAdd` would hand the null row back. The store's `Replace(name, expected, value)` (`variable/list/this.cs:228`) already does what this needs: it writes only if the name still holds the exact Data that was read, lands in the frame that keeps the name, leaves a task's caller as it was, runs the set's events, and keeps the binding's `!` properties. A lost race answers the newer value. Check that by running it; if something doesn't hold, tell the architect.
- **What sits beside the null.** Today `set %x.apple% = 2` on a null keeps the 2 as a member beside it. After this none is made there. One that is there already (`set %name.lang% = "is"`, then `%name%` set to null) must not hide or double the dict's own member: say what happens.
- Not changed: `foreach` over a null (no rows), `list.remove`, `count` and `contains` on a null (refused), and a write two levels down (`set %x.apple.count% = 2`, refused).

**The teaching** (the builder's): `clear %cart%` is `variable.set(Name=%cart%, Value=null)`. No new action. `variable.clear` takes no name and removes every variable, so it stays for `clear all variables` only; `remove %cart%` stays `variable.remove`.

## Goes away

- "only goal.call may be held without being listed" (`pick/list/this.cs:241-242`)
- the key `UnwrittenNumber` from a match, `Details.numbers`, and the goal `ConfirmNumbers` (each replaced)
- "X isn't one of step N's actions" on a line that doesn't parse

## Patterns

| Pattern | Here |
|---|---|
| One question, one answer | one list of questions, one ask, one `Confirmed` |
| A type per kind, decided at birth | a number's question and an action's question are two types of one |
| The value answers | each question writes its own words and says what a no means |
| Replace, never add beside | `ConfirmNumbers` becomes `Confirm` |
| The first asker loads it | nothing is asked in a build where nothing would be refused |
| One door | a null's birth goes through the store's `Replace`, as every change does |

**The locked core.** Stages 1 and 2 don't touch it: the steps, the picks and the build module aren't in it. Stage 3 changes how variable memory behaves, with Ingi's yes (decisions 8 and 9), and adds no member: `SurfaceTests` doesn't move. If a stage needs something more there, it stops.

## Tests

Red without the change:
1. An answer holding an unlisted catalog action: match answers a question, not a refusal. A yes and the step takes its code; a no and it's refused, with no `goal.call` in the words.
2. The same for an action the answer uses (not held).
3. An action certain only through a settled module, left out: asked; a no and the answer stands; a yes and it's refused as today.
4. An action certain on its own, left out: refused at once, nothing asked.
5. A number and an action in one goal: both asked in one call.
6. A build with nothing to ask makes no decider call.
7. A denied answer the writer repeats ends after one retry: the step is broken, and the writer was asked twice in all. The same for a number.
8. An unlisted action held in an option's call is refused, nothing asked.
9. `call SendMial` (no such goal) warns once; the same inside `on error call …`, inside an `if`, and in a file that also holds `call %name%`. No warning for `call %name%`, `call orders/*`, a neighbour not built yet, a miss inside one of plang's own goals, or a goal in the app's own `/system/` folder that takes an os goal's place.

10. `%cart%` null, then `add`: a list of one; the same for `%user.cart%`. `%stock%` null, then `set %stock.apple% = 2`: `%stock%` is `{apple: 2}`.
11. Two adds at once on a null: both rows are there.
12. A null in a call's parameter or a loop's item: the list is born there, and the caller's variable stays null. The same for a task that reads its caller's null.
13. An event bound on the variable's set runs once for the birth; one that refuses it leaves the null.
14. An empty text, then `add`: refused, as today.
15. In plang, built from the words: `clear %cart%`, `add "apple" to %cart%`, for a cart that was a list, a dict and a text.

`ConfirmTemplateTests` and `BuilderPinTests` (the key and the goal's name) are re-pinned, and their diffs read.

## Measured by the builder, before and after

| Step | Before | Wanted |
|---|---|---|
| the permission step, 10 builds | 2 of 3 | 10 of 10, each compared whole with the committed one |
| `clear %x%, write to %y%` with a list, 8 builds | 0 of 8 | the writer's first answer is never turned wrong by a refusal |
| the 14 other steps in `misbuilds-luna.md`, 3 builds each | 41 of 42 | none worse |
| `clear %cart%` after a list, after a dict, and as a goal's parameter, 5 builds each | `[]` 5 of 5; null 1, removed 2, broken 2; removed 4, `[]` 1 | set to null, 15 of 15 |
| `remove %cart%` and `clear all variables`, 5 builds each | `remove` 5 of 5; the other not measured | right, 10 of 10 |
| the decider asked about `permission.check` in the recovery, where the words only name it, 5 asks | 0.96-0.98 ("does the step use it") | a no |
| the two numbers of the pin (`retry once`, `retry twice over 10 seconds`), alone and beside an action's question, 5 asks each | the pinned scores | the same side of the limit both ways |

And how many asks were made in all, with the time of one real ask on the real state.

## Line

coder → codeanalyzer → builder (the templates, `Confirm`, the numbers) → tester → docs (`build-checks.md`). Merging is Ingi's.
