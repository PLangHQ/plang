# v19: stage 8, how far up a step ends

Code and tests: `9f3479f8d7`. No member is added to the locked core.

## One place counts levels down

`call.Leave` (`PLang/app/call/this.cs`) is that place. Every frame's answer passes it on the way out:

```csharp
internal data.@this Leave(data.@this result)
{
    if (!result.Returned || !IsGoal && (Event == null || !result.Handled)) return result;
    result.ReturnDepth--;
    if (result.ReturnDepth <= 0) result.Returned = false;
    return result;
}
```

- `return` and `end goal`: the levels the step says, 1 with none said.
- `cancel it`: each goal from the step up to the event, and the event's own frame (`on/cancel.cs`, `Depth`).
- `redirect`: every goal, up to the request.

A goal's frame is a level of every return. An event's frame is a level of a cancel only.

**Where `Handled` is still asked, and why.** It says "answered in the place of what it came before", not how far. The event door (`event/on/before.cs`) asks it, and so does whoever then doesn't do the thing: goal, step, action, set, remove, a list's add, channel, a value made, app start, the request. Each spends it as it takes the answer, so it cancels nothing further out. The step loop no longer asks it.

## Rows

| Rows | Tests | Cases |
|---|---|---|
| 147 to 158 | `event/CancelTests.cs`, and `loop/ForeachChainTests` (the test designer's) | 50 |
| 159 to 163 | `webserver/GuardStatusTests.cs` | 16 |
| 164 | `webserver/FileTypeTests.cs` | 5 |
| 165 to 167 | `webserver/SlowUploadTests.cs` | 8 |

- Three kinds of `before` were missing from row 148 and are added: a value is made, a variable is removed, an action's error is answered.
- **A bug the added row found:** `before %x% is removed, … cancel it` stopped the remove, but the step answered as if nothing was said. It answers the cancel's value now (`variable/remove.cs`).
- **Mutations**, all caught and reverted: 147 (a cancel ends only its own goal) and 156 (a return past an event doesn't cancel) turned 36 of the 50 red; 159 (a guard's status isn't looked at) 9 of the 13 there were; 165 (no places for uploads) both of its cases.

**Tests of the old behaviour, changed with it:**

- `OnEventTests.Cancel_AnswersItsValue_MarkedHandled` and `Cancel_WithNoValue_AnswersEmpty_MarkedHandled`: they run inside an event now, since a cancel outside one is an error.
- `EveryFormatTests`: the list has the new formats.
- The surface golden: binary has two more formats, image one. Only those lines moved.

## Ways past a guard that were tried

A cancel three goals down, in a loop, in an `if`, in an `on error` goal; two guards; an inner event's cancel as a guard's last step; a guard as another actor; a goal in parallel. Each either stops the page or fails the request, but for these two, which stop nothing by the rulings: an inner event's cancel ends only the inner one, and a goal in parallel is inside no event.

**Bound with no goal, only `cancel it` is run.** I first let an event run any action it holds. That would have let an action held in a variable run without the goal call's list of what it may call. So it is `on.cancel` or a goal call; every other is refused, with tests.

## What I settled

- **Before a step, an action or a set, a return's levels count goals only.** `return, 2 levels up` in the guard's goal ends that goal; the step doesn't happen, and the goal the step is in ends.
- **A guard that says 403 and writes nothing** answers with the status, the headers it set and an empty body.
- **`cancel it` in a goal called as another actor, an llm's tool or a shortcut** is the same 400. What the event came before doesn't happen, unless the guard handles the error itself.
- **`.mjs`** is one more extension of `js`: two formats can't have the same content type.
- **An http answer of `application/manifest+json`** is a web manifest now, read as text and not as json.
- **An upload waits for its place and its turn within one `request.wait`**, not one for each.
- **A body that has come whole** when its turn is asked for needs no place.

## Known, not fixed

- A return that passes an inner event and then an outer one is counted one level too many at the outer. It still cancels, so there is no way past.
- A cancel's or a return's levels are lost where C# starts a goal beside the step: a goal called from a template, http's `on chunk` and progress, a terminal's line, an llm's tool call, a setup goal's run. In the backlog.

## New names

`Upload` and `Limit` on the server, `HasEnded` on the body, `_place` in the request, `Depth` in `cancel`, `isAnswered` in goal and step, `isCancel` in the event's call. All internal or private.

## Smells

Checked against the diff: fork, second answer, late stamp, glued name, verb+noun, middleman, stray helper, stored twice. One fewer fork: `Leave` had an override in the goal's frame, and it is gone. One I leave to the codeanalyzer: `isCancel` in `event/call/this.cs` asks for an action by name. The action can't answer it without a new member on the locked core.

## The gate

`./dev.sh full` on `9f3479f8d7`, the last code commit.

| Suite | Total | Red |
|---|---|---|
| Modules | 9,789 | 45 |
| Types | 1,486 | 0 |
| Wire | 726 | 0 |
| Data | 1,024 | 0 |
| Generator | 207 | 0 |
| Runtime | 1,671 | 0 |
| `plang --test` | 708 | 0 fail, 692 pass, 15 stale, 1 skipped |

The reds in Modules:

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too.
- 44 of stage 5's stubs, all "Not implemented": 21 in `ErrorPageTests`, 23 in `LayoutTests`.

The 15 stale have no `.pr` yet: this stage's five, for the builder, and ten of stage 5's.
