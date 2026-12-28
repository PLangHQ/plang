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
- The first `%!data%` in Check is what came in: the save's properties, its path and its value. After Check's own steps it's their last answer, as in any goal.

```plang
Start
- set output channel as LogIt
- write out "hello"

LogIt
- append %!data% to log.txt
```

- `log.txt` holds `hello`.

```plang
- ask llm %!data%, on error call Fix, then retry
```

- The retry sends what the first try sent.

## Stage 1: a goal that something else calls has a `%!data%` of its own

Plang does this already for a line from a running program, a message from a browser and a click on a screen: `module/on/code/Gate.cs`, `Gate.Call`, pushes a frame that keeps the name `!data`, holding what came in, and what the goal writes to `%!data%` lands in that frame and goes with it (`call/this.cs`, `Keeper`). Nobody but these does it. The same frame is the answer for the rest, so nothing new is made:

| Who calls the goal | Where | First `%!data%` | Today |
|---|---|---|---|
| an event | `event/call/this.cs`, `Start` | what came in (below) | the program's last answer, and it is overwritten |
| a recovery (`on error call Fix`) | `module/on/error.cs`, `Catch` | what the failed action found, so a retry finds it too | the same, and it is overwritten |
| a channel's goal | `channel/type/goal/this.cs`, `Call` | the message | the writer's last answer; the message is `%message%`. `io-channels.md` says already that it's `%!data%` |
| the permission handler | `module/permission/code/Default.cs` | a dict of what it was called with: identity, verb, path, folder. The names stay | what was there |

**What came in, for an event:**

- **Before an action: all the action's properties,** a dict (Ingi, 2026-12-28: "it should be all the properties for the action"). Before a save: `%!data.path%`, `%!data.value%`, and one the step left out has its default. It is made when it's first read, so an event that never asks pays nothing.
- **A property that is a variable is read where the step is, never in the event's goal.** `save %!data% to b.txt` has `Value=%!data%`: read in the event's goal it would be the dict itself, round and round. A binding settles it before the frame is pushed, as a channel does with its message; a file it names stays unread.
- **A secret in it** is shown as `****`, as in anything written out.
- **After an action:** its answer. A failure is `%!error%`, as today.
- **Before a set, a channel's write, a type's create:** the value on its way in, as the event is handed it today.
- **Before a goal:** what the goal was called with, a dict, by the same rule. **Before a step:** the step. The architect's, to be shown to Ingi with the plan.

**The channel's `%message%` becomes `%!data%`** (Ingi, 2026-12-28: "I think we should change the channel message to !data"). `%message%` goes; nothing is called two things. The goal's first step replaces `%!data%` like any other step does, so a goal that needs the message later starts by keeping it: `set %message% = %!data%`. Who reads it today: `BuilderChannel.goal`, three plang tests under `test/channel/` and `test/module/channel/`, some C# channel tests, and `io-channels.md:242`. A failure's place, `%where.goal%` and `%where.step%`, is read by no goal: to look at whether the error answers that itself, so `%where%` goes too.

A recovery that succeeds is the step's answer, so `%!data%` after the step is Fix's answer, as today: the action leaves it (`goal/step/action/this.cs`, `Leave`).

A goal that a step calls isn't changed: it reads the caller's last answer first, and its own last answer is the caller's when it returns.

**OBP.** One door: the frame that keeps a name is `call.Push(names, …)`, and all four go through it. To look at when it's built: whether the name `!data` and what it holds is said in four places or by the frame, which is born for a call. No flag, no copy put back afterwards.

**Locked core.** Behaviour only, in events and in the call memory. No new member by this reading.

**Several variables from it, in one step** (Ingi, 2026-12-28): `- set %value%=%!data.value%, %path%=%!data.path%` as a goal's first step. Two things to it:

- It builds as one set for each variable already, in order: 20 of 20 over four wordings, with no teaching (the builder, 2026-12-28; each step alone in its goal). No step like it is in the repo, so it gets a plang test with values of its own: `- set %name% = "Ann", %age% = 5`.
- **`%!data%` changes only when an action answers something** (Ingi's option, 2026-12-28: "%!data% only changes when an action isn't void (just Task)"; he hasn't said yes to its price below). It is one rule for every action, and replaces the architect's exception for `set`, which he wasn't happy with. A set, a clear, a sleep, a `write out` answer nothing, so what was in `%!data%` stays, and the line above works as written.
  - **How an action says it answers nothing.** Not a plain C# `Task`: an action has to be able to hand back an error or a question that waits. Its answer holds nothing, `Context.Ok()`, and its signature says so, so the catalog reads "returns nothing" and the builder knows it. To be shaped with the coder. Open there: a call answers what its goal answered, and a write to a goal channel what that goal answered, so for those it's known only at run; and an answer that is empty (the first of an empty list) is an answer, not nothing.
  - **Today** a set answers what it set, and the action's `Leave` writes any success into `%!data%` (`goal/step/action/this.cs`).
  - **The count, over the 659 built files:** one test reads `%!data%` right after a `set` or a `write out` that gave nothing of its own (`test/app/stepresult`).
  - **The price: what a goal answers.** `docs/modules/goal.md`: "Goals return their last step's result". A goal that ends with `add %a% and %b%, write to %result%` still answers the sum, when a goal's answer is the last answer in it. One that ends with `set %result% = 42` alone would answer nothing, and has to say `return %result%`. One test does that (`ComputeAnswer.goal`); 286 goals end with a set, nearly all of them called by nobody who takes an answer.

## Stage 2: a write never waits for itself

`write out %r.exists%`, where the path needs a permission and an event writes a line out while the permission is asked: the app stops for good (run by security, `permission-gate` 72). `channel/type/stream/this.cs`, `Write`, holds the stream while the value is encoded, on the word that the value was opened just above. A value that names a variable isn't: it is read inside the write, and what that runs waits for the same stream.

What a value runs when it's read is run before the stream is held. A file's content still streams and is never held whole. Behaviour only; `channel` is locked.

## Stage 3: the build's checks

No check reads a word of the step's text; each reads the answer's code.

1. **`%!data%` first in a block is refused,** unless the step names it (Ingi, "7. Yes"). Nothing came before it there. The count: 4 of 856 blocks have it, all 4 wrong. A recovery's block is one of these: after stage 1 its `%!data%` is what the failed action found, which the step didn't mean either.
2. **An assert of a value written in the step** (`isTrue`, `isFalse`, `isNull`, `isNotNull`) is refused: it answers the same in every run. The count: 1 of 215, and that one was wrong.
3. **The check of `Key`** refused a right answer, `Key="NotFound"` for "ignore if not found", since the step doesn't write that word. To be traced first.
4. **An answer nobody takes** (the question at the end).

## Left out

- A step-called goal's `%!data%` as a dict of its parameters: it knows their names.
- `write out %!event%` ends `ValueTooDeep`: its own line in the backlog, unless stage 1's tests meet it.
- Claims in other words that build wrong: needs the decider, not a check. Stays in the backlog.

## Tests

`test/plan/last-answer/`, one plang test for each line under "What the developer sees", in words. `S827` and `S828` in `SchemaDataTests` are written and skipped; they are let run with stage 1. `test.md` comes with the plan's go.

## Questions

1. Should the build refuse a calculation when nobody uses the answer? Asked 2026-12-27. Suggestion: yes.
