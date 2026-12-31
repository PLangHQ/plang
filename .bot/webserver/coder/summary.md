# webserver, coder

**Version:** v19, stage 8: how far up a step ends. Details in `v19/result.md`. Earlier stages: long running v17 and v18, the internet v15 and v16, files v11 to v14, incoming and the answer v3 to v10.

**What this is.** `return`, `end goal`, `cancel it` and `redirect` all end the goals they are in; they differ only in how far up. Before, `cancel it` marked its answer and the guard's next steps still ran, and a guard deep in other goals could be lost on the way up. Now it ends everything up to the event, and the page doesn't run. A guard may also just say a status.

```plang
Configure
- add route "/admin/%page%", call Admin
- before request "/admin/**", call CheckLogin

CheckLogin
- if %!user.data.ticket% is empty, call Refuse
- write out "this is not reached when Refuse cancels"

Refuse
- set response status 403
- cancel it
```

## What was done

- **Levels are counted down in one place**, `call.Leave`. `cancel it` is a return whose levels are the goals up to the event, and the event's own frame.
- **`cancel it` with no event running** is an error, 400.
- **`before request "/admin/**", cancel it`** needs no goal.
- **A `before request` that ends with 400 or more** ends the request: guards after it and the page don't start, and `after request` still runs.
- **Five file types:** `ico`, `mjs`, `wasm`, `vtt`, `webmanifest`.
- **Slow uploads:** bodies still arriving hold at most half of `request.concurrent`, at least one, so pages always have a turn left.
- **A bug found on the way:** `before %x% is removed, … cancel it` stopped the remove, but its value was lost.

The pattern of the change:

```csharp
// before: Handled went up as it was, and each layer stopped at it or forgot to
cancelled.Handled = true;
// now: a return with its levels, counted down by the frames it leaves
(cancelled.Returned, cancelled.ReturnDepth, cancelled.Handled) = (true, depth, true);
```

## What I settled

- **Before a step, an action or a set, a return's levels count goals only.** `return, 2 levels up` in the guard's goal ends that goal, the step doesn't happen, and the goal the step is in ends.
- **An event may hold a goal call or `cancel it`, nothing else.** Any action at all would have let one held in a variable run without the goal call's list of what it may call.
- **A guard that says 403 and writes nothing** answers with the status, its headers and an empty body.
- **`cancel it` in a goal called as another actor, an llm's tool or a shortcut** is the same 400.
- **`.mjs`** is one more extension of `js`, since two formats can't share a content type.
- **An http answer of `application/manifest+json`** is read as text now, not as json.
- **An upload waits for its place and its turn within one `request.wait`.**
- **Older tests changed:** `OnEventTests.Cancel_AnswersItsValue_MarkedHandled` and `Cancel_WithNoValue_AnswersEmpty_MarkedHandled` run inside an event now, and `EveryFormatTests` lists the new formats.

## What to know before going on

- **Lost levels:** where C# starts a goal beside the step (a template's goal, http's `on chunk`, a terminal's line, an llm's tool call, a setup goal's run), a cancel ends that goal only. In the backlog.
- **From stage 7, still open:** `request.concurrent` is 16, low for an app that calls an llm; I would take 64 (numbers in `v17/result.md`). A page loses a quarter of its answers a second when many wait. Nothing is run on Windows or macOS.
- **Next:** the builder builds the five plang tests (`builder-handoff.md`). Stage 5's tests stand on the branch as red stubs.

**The gate:** `./dev.sh full` on `9f3479f8d7`: C# has 45 reds, all in Modules: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too, and 44 stubs of stage 5 (21 `ErrorPageTests`, 23 `LayoutTests`). plang --test 708: 692 pass, 0 fail, 1 skipped, 15 stale (five for the builder, ten of stage 5's).
