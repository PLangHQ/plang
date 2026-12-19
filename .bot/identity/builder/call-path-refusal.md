# `call /abs/path` refused by the writer's check: ours or not (identity)

Build: `plang build --build.setting='{"files":["plan/app-systems/start.goal"],"cache":"skip"}'` from test/, same decider key, 3 runs each.

| commit | run 1 | run 2 | run 3 |
|---|---|---|---|
| df202b80b (before 123) | IfReturnReturns, LoopItemEndsWithTheLoop, RenderTakesNamedArguments, BodyWritesReachTheCaller (+ on.error RetryOnce) | same 4 | same 4 |
| e3de1233f (identity) | NowIsReadFresh, IfReturn, LoopItem, Render, BodyWrites | LoopItem, Render, BodyWrites | IfReturn, Render |

Refusal "X is in the step but not in your answer: copy it exactly" is on both sides, on the same steps. NOT ours (decisions 123-125, 127). It varies per run (a retry sometimes fixes it). TypedListHoldsItsType and NowIsReadFresh refused once each, on the later commit only; 3 runs each cannot say that is more than variance.

## 5 whys (captures: dbg run on e3de1233f, Properties writer)
1. Why refused? `Validate.Cover` (PLang/app/goal/step/this.Validate.cs:88-92) reads the step's bare path `/module/loop/foreach/LoopItemEndsWithTheLoop` and asks whether one of the answer's values holds it; the answer was `loop.foreach(Collection=%item%)`, which holds none of it (and invents %item%).
2. Why did the writer answer loop.foreach? The writer's user block shows the step as `[2] - call /module/loop/foreach/LoopItemEndsWithTheLoop => decider: loop.foreach 0.98 (module loop 0.98) => formal: loop.foreach(Collection)`: the starting line is already loop.foreach.
3. Why did the decider say loop.foreach 0.98 for a `call`? The step text carries the folder words `loop/foreach` (and `ui/render`, `condition/if`): the decider reads the path's folder names as a module and action. Same step shapes: `ui.render 0.92 (module ui)`, `condition.if 0.75`, `loop.foreach 0.75`.
4. Why does the path carry those words? The test goals are filed at the path of what they test (`module/loop/foreach/…`), and the step calls them by absolute path, so the leading `call` loses to the path's words; goal.call is only 0.59-0.68 `possible` for those steps. A `call /app/type/list/…` step is decided goal.call 0.99 (no module named `app`).
5. Why is it not caught by teaching? The decider's goal.call teaching has no word that a bare path after `call` is the called goal's name whatever its folders are called (goal.call description/notes: not touched on this branch). Builder finding: decider teaching, same family as "a module word in a name copies the name's module".

The retry often fixes it: the second answer is `goal.call(Name="/module/loop/foreach/LoopItemEndsWithTheLoop")` (capture line 5722 of dbg.err), which holds the path. A step still broken after the retry is the refusal.

No .goal rephrased. Next (if the architect wants it): a teaching line in os/system/modules/goal/call.notes.md, measured, under the teaching-edit rule.

## Teaching line in goal/call.notes.md — measured, no gain, not shipped
Added to call.notes.md: "the token after `call` is the goal's name whatever its folders are called" (placeholders `/a/loop/foreach/X`). plan/app-systems/start.goal, 3 runs: before (e3de1233f) 5, 3, 2 = 10 refused steps; after 2, 4, 4 = 10. No change, so reverted; no fixture moved, nothing re-pinned.
Why it can't help: call.notes.md goes to the writer for the actions the decider listed, but the starting line is already `loop.foreach(Collection)` from the decider's stage 1 (module choice by path words). The writer's first answer follows its starting line; only the retry corrects it. The fix is in what the decider reads (goal.call description / the module question), or in core (a `call` step's path is never read for a module).
