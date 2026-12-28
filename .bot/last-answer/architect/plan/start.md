# last-answer

`%!data%` is the last data given to the goal you're in: first what came in, then each answer. A small branch, cut from runtime2 once `permission-gate` is merged.

**Status, 2026-12-28:** a draft, by reading. Nobody has it. Open: the questions at the end.

## Why

Three things go wrong today:

1. **An event changes the program's `%!data%`.** Read a file, save it, and have an event before the save that calls a goal: the file is saved empty (run, `schema` row 27).
2. **A retry after `on error call Fix` sends what Fix answered,** not what the first try sent (run, `schema` row 28).
3. **An event's goal starts with the program's last answer,** which has nothing to do with the event.

Ingi, 2026-12-26 (`schema` 203): `%!data%` is the last data returned to the goal you're in, and an event doesn't influence it. Ingi, 2026-12-27: "Yes on !data", that it is what came in, first in an event's goal.

## What the developer sees

```plang
Start
- before saving a file, call Check
- read a.txt
- save %!data% to b.txt

Check
- write out %!data%
```

- `b.txt` holds what `a.txt` holds, whatever Check does.
- The first `%!data%` in Check is what came in. After Check's own steps it's their last answer, as in any goal.

```plang
- ask llm %!data%, on error call Fix, then retry
```

- The retry sends what the first try sent.

## Stage 1: a goal that something else calls has a `%!data%` of its own

Plang does this already for a line from a running program, a message from a browser and a click on a screen: `module/on/code/Gate.cs`, `Gate.Call`, pushes a frame that keeps the name `!data`, holding what came in, and what the goal writes to `%!data%` lands in that frame and goes with it (`call/this.cs`, `Keeper`). Nobody but these does it. The same frame is the answer for the rest, so nothing new is made:

| Who calls the goal | Where | First `%!data%` | Today |
|---|---|---|---|
| an event | `event/call/this.cs`, `Start` | what came in (question 1) | the program's last answer, and it is overwritten |
| a recovery (`on error call Fix`) | `module/on/error.cs`, `Catch` | what the failed action found, so a retry finds it too | the same, and it is overwritten |
| a channel's goal | `channel/type/goal/this.cs`, `Call` | the message, as `%message%` | the writer's last answer. `io-channels.md` says it's the message |
| the permission handler | `module/permission/code/Default.cs` | what it was called with (question 2) | what was there |

A recovery that succeeds is the step's answer, so `%!data%` after the step is Fix's answer, as today: the action leaves it (`goal/step/action/this.cs`, `Leave`).

A goal that a step calls isn't changed: it reads the caller's last answer first, and its own last answer is the caller's when it returns.

**OBP.** One door: the frame that keeps a name is `call.Push(names, …)`, and all four go through it. To look at when it's built: whether the name `!data` and what it holds is said in four places or by the frame, which is born for a call. No flag, no copy put back afterwards.

**Locked core.** Behaviour only, in events and in the call memory. No new member by this reading.

## Stage 2: a write never waits for itself

`write out %r.exists%`, where the path needs a permission and an event writes a line out while the permission is asked: the app stops for good (run by security, `permission-gate` 72). `channel/type/stream/this.cs`, `Write`, holds the stream while the value is encoded, on the word that the value was opened just above. A value that names a variable isn't: it is read inside the write, and what that runs waits for the same stream.

What a value runs when it's read is run before the stream is held. A file's content still streams and is never held whole. Behaviour only; `channel` is locked.

## Stage 3: the build's checks

No check reads a word of the step's text; each reads the answer's code.

1. **`%!data%` first in a block is refused,** unless the step names it (Ingi, "7. Yes"). Nothing came before it there. The count: 4 of 856 blocks have it, all 4 wrong. A recovery's block is one of these: after stage 1 its `%!data%` is what the failed action found, which the step didn't mean either.
2. **An assert of a value written in the step** (`isTrue`, `isFalse`, `isNull`, `isNotNull`) is refused: it answers the same in every run. The count: 1 of 215, and that one was wrong.
3. **The check of `Key`** refused a right answer, `Key="NotFound"` for "ignore if not found", since the step doesn't write that word. To be traced first.
4. **An answer nobody takes** (question 3).

## Left out

- A step-called goal's `%!data%` as a dict of its parameters: it knows their names.
- `write out %!event%` ends `ValueTooDeep`: its own line in the backlog, unless stage 1's tests meet it.
- Claims in other words that build wrong: needs the decider, not a check. Stays in the backlog.

## Tests

`test/plan/last-answer/`, one plang test for each line under "What the developer sees", in words. `S827` and `S828` in `SchemaDataTests` are written and skipped; they are let run with stage 1. `test.md` comes with the plan's go.

## Questions

1. Before something happens there is often no value yet (before a goal, a step, an action). Is `%!data%` then the thing itself: for a save, the save with its path and value? The architect's suggestion: yes; the value when there is one, else what the event runs for (`%!event!item%`).
2. When a goal is called with several things (the permission handler: identity, verb, path, folder), is `%!data%` a dict of them? Suggestion: yes.
3. Should the build refuse a calculation when nobody uses the answer? Asked 2026-12-27. Suggestion: yes.
