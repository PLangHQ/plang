# Asking the decider about an action the writer holds that isn't listed — a trace (cleanup-errors; read the code, my kept builds, and 15 live decider runs; nothing changed)

## 1. Where it fits

- The refusal is made in `Agree` (`goal/step/pick/list/this.cs:209`): a held action (`Held(...)`, line 241) that is not in `_listed` and is not `goal.call` is refused with `step i holds X, which is not listed; only goal.call may be held without being listed`. An action in the code's own list (`used`) that isn't listed is refused by `Unlisted` (line 258): `X isn't one of step i's actions (...)`. `build.match` (`goal/step/list/this.cs:277`) collects each step's refusals and raises them as one error (`StepsRefused`, `Details.steps`).
- The goal side is `os/system/builder/BuildGoal/Start.goal` `Compile`, line 39: `build.match(Goal, Answer) on.error(...) on.error(Recovery=[goal.call(Name="FixSteps")])`. `FixSteps` (lines 45–49) sends ONE message into the writer's own conversation (`Conversation={continue: %answer%}`): `Steps N were refused: <the refusal text>. Answer again only these steps, one line each, starting with its [i], in formal.`, then `build.match` again with the new answer.
- What the retry sees of an action that wasn't listed: nothing but the refusal's words. Prompt C (`properties.template`) renders every LISTED action once with its signature, description, notes and examples; an unlisted action's teaching was never in the conversation, and the refusal does not add it. The only thing the refusal names is `goal.call`, as the way out (the retry in my kept build wrote `goal.call(Name="RequestPermission")`).
- The precedent is in the same file: `ConfirmNumbers` (lines 55–60). The `UnwrittenNumber` refusal has its own error key; its recovery goal renders a template with one yes/no per number (`confirm.template`), asks `llm.decider`, and calls `build.match(..., Confirmed=%confirmed%)` with the SAME answer; a no falls to `FixSteps`. The same shape fits here: Agree raises a key of its own for a held (or used) action that is in the catalog but not listed; a recovery goal `ConfirmActions` renders a template with one yes/no per (step, action), asks the decider, and re-reads the same answer with `Confirmed`. On a yes the writer's answer passes as it is (no retry, no second writer call). On a no the refusal stands and goes to `FixSteps` in words that do not name `goal.call` as the way out. So "listed for the retry with its teaching" is only needed if the retry is still wanted; on a yes there is no retry.
- Who: the goal, the template and the wording are mine; the new key, `Details` and `Confirmed` letting the held action count as listed are C# (the coder).

## 2. What is asked

- No decider question today takes one named action for one step in general. The shapes that exist: stage 1, a yes/no per COMMON action (`Does step i use `X`?`, texts from `decider.json`; permission.request is not common); stage 2 `Branch` (a yes/no for one condition branch action), `Use` (a yes/no for a module), `Action` (a choice among a module's actions), `Option`. A one-action yes/no is the `Branch` template with another subject.
- Asked live: a scratch app (not the tree) with `llm.decider State=…, Question=…`, 5 runs. State = the intro of `decider.state.template` + the step + the actions of the module with their descriptions (an approximation of stage 2's state, smaller than the real one). Question = `Step 0 is `…`. Does step 0 use the plang action `permission.request`?` with true/false texts built from the action's description, like `Branch`.
- Step 0 = `on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry` (5 runs each):

| action asked | score, 5 runs | what it is |
|---|---|---|
| `permission.request` | 0.97 0.97 0.97 0.97 0.97 | the right one: a clear yes |
| `permission.give` | 0.03 0.04 0.04 0.04 0.03 | a real, wrong one: a clear no |
| `permission.prompt` (made up, close, with a made-up description) | 0.03–0.04 | an invented one: a clear no |
| `permission.check` | 0.96–0.98 | named in the words (the event's source), not what the step does: a yes the writer shouldn't need |
| `variable.remove` for `clear %cart%` | 0.05–0.06 | no |
| `variable.clear` for `clear %cart%` | 0.71 0.73 0.74 0.75 0.71 | a maybe, below 0.9 (its description "remove all variables" and the decider still leans yes) |

- So it says yes clearly to the right action and no clearly to wrong or invented ones. Two cautions: a yes at 0.97 for an action the words only mention (`permission.check`) means the question must be asked about a HELD action only, never "list every yes"; and a lean at 0.7 needs a threshold (0.9, as `Near`).
- The kept builds hold no invented unlisted action: the only unlisted held action in 96 kept builds is the right one (`permission.request`), so the "no" side is tested with a real wrong one and a made-up one, not a kept answer.

## 3. Held or not held

- Kept builds (96): held and unlisted: 1 (`permission.request`, right); not held and unlisted (`Unlisted`): 0. From the backlog: the permission event's 2/5 wrong were the held kind. So the held kind is the one seen, and always the writer being right. The not-held kind can be the same refusal (the code's own action not in the decider's list); I have no kept example of it being right or wrong. One rule for both is simpler (an action the catalog has and the decider didn't list: ask it); the evidence only covers held.

## 4. Cost

- A build with no refusal: none (nothing is asked until Agree refuses).
- A build with one: one decider call, one question per unlisted action. Measured: the whole scratch app (startup 0.7 s, 6 questions, a short state) ran in 3.5 s, so the call is about 2.5 s; with a real state (the module's actions in full) estimate 2–4 s. On a yes the retry (a writer call, 2–7 s, $0.0003–0.001 in my builds) is not made, so a yes costs about what the retry did, and a no costs the call and then the retry as today.

## 5. F1 (the settled-module rule)

- The same question answers it. Asked live for `clear %x%, write to %y%` with %x% a list (5 runs): `list.query` 0.06 0.06 0.06 0.06 0.07; `list.remove` 0.08 0.08 0.08 0.09 0.08; `variable.set` 0.09–0.12 (my criteria text left out the write-to); `variable.clear` 0.51–0.59. In the module's action choice (stage 2) the same actions scored list.query 0.93–0.96, because that question is a forced choice among the module's actions; a one-action yes/no is not forced.
- But it is its own trigger: F1's action is LISTED and certain (by `Part`), and Agree refuses its absence. The fix is: before Agree refuses for a left-out action that is certain only because `Part` raised it (a `Through` action with a settled module), ask it yes/no, and a no drops it. That is the same machinery (one named action for one step) with another trigger, a small additional condition in Agree. If the plan wants one change, leave F1 out; the question doesn't depend on it.

## A smaller way

None smaller for the held case that doesn't teach the writer a wrong exit. Of the two parts, the cheapest one is the wording: even before any question, the refusal "only goal.call may be held without being listed" taught `goal.call` as the exit; saying only "X isn't one of step i's actions" with no exit is a one-line change to the message in `Agree` (line 242), the coder's, and needs no question.
