# last-answer

`%!data%` is the last data given to the goal you're in: first what came in, then each answer. A small branch, cut from runtime2 fd2306a4c (`permission-gate` merged).

**Status, 2026-12-28:** the test designer has it (`test.md` beside this file). Nothing waits for Ingi. He has said yes to the mark `[Implied]` on `on.error`'s `Key` (stage 3, point 3; decision 26). The optional argument on an event's `before.Start` is dropped (decision 27).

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
- save %!data% to log.txt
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
| an llm step's validator (`validate with Check`) | `llm/code/OpenAi`, the validation | the answer, as `%response%` | the program's last answer, and it is overwritten |
| an llm step's goal on a tool call (`OnToolCall`), starting and completed | `llm/code/OpenAi` | a dict of what it is handed today (`State`) | the same |
| a tool the model calls | `llm/code/OpenAi`, `Call` | a dict of the model's arguments | the same |
| a request's goal for each chunk, and for progress | `http/code/Default`, `RunCallback` | the chunk, the progress | the same |
| a program's goal for each line (`run git …, on output call X`) | `terminal/type/program`, `OnLine` | the line | the line is written into the program's own `%!data%` |
| a page in PlangOS's shell | `screen/type/screen/display` | a dict of its parameters | the actor's last answer, and it is overwritten |

**The one door: a goal's own frame keeps `!data`** (decision 17). Whoever starts a goal, its answers land in its own frame and never in the caller's; until its first answer it reads the caller's last one, as today; and when it returns, the call's answer is the caller's. So a caller forgotten here can't lose anybody's answer, and the table above is only about what a goal is handed first. It is `Keeper` on the goal's frame (`call/goal/this.cs`), as `isolated` has its own: a behaviour, no new member. A goal a step calls gets it too: `call CheckAll item=%!data%, on error call Fix, then retry` sends the same item again.

**What came in, for an event:**

- **Before an action: all the action's properties,** a dict (Ingi, 2026-12-28: "it should be all the properties for the action"). Before a save: `%!data.path%`, `%!data.value%`, and one the step left out has its default.
- **A property that is a variable is read where the step is, never in the event's goal.** `save %!data% to b.txt` has `Value=%!data%`: read in the event's goal it would be the dict itself, round and round. So it is bound as a call's parameters are, before the frame is pushed: each property settled, none opened, and a file it names stays unread.
- **Nothing is worked out before the event asks** (Ingi, 2026-12-28; decision 25). An option is worked out when the event's goal reads it, and that one alone: `%!data.path%` leaves the value alone, and an event that never reads `%!data%` costs the step nothing of its options. It is read with the step's variables, as above. A read of `%!data%` whole asks for all of them, so `set %file% = %!data%` keeps them as they are at that moment. An event that isn't waited for gets them as they are when it starts, since its goal runs beside the program and would read later values (decision 30).
- **The action reads its options itself, after its before events,** as today. A variable the event's goal sets is seen by the action. A value that is new at each read (`random`, `%GUID%`, `%Now%`) is a new one for the action (Ingi: "Random shouldn't be giving us the same thing"); a step that wants one value keeps it first: `set %address% = %addresses.random%`, `get %address%`. The docs say both, and that an event can't check such a value in an app someone else wrote.
- **A secret in it** is shown as `****`, as in anything written out.
- **After an action:** its answer. A failure is `%!error%`, as today.
- **Before a set, a channel's write, a type's create:** the value on its way in, as the event is handed it today.
- **Before a goal: all the data that is sent to it** (Ingi, 2026-12-28: "it should contain all the data that is being sent"), a dict of what it was called with, empty when nothing was. **Before a step,** where nothing is sent: the step itself (the architect's).

**The channel's `%message%` becomes `%!data%`** (Ingi, 2026-12-28: "I think we should change the channel message to !data"). `%message%` goes; nothing is called two things. The goal's first step replaces `%!data%` like any other step does, so a goal that needs the message later starts by keeping it: `set %message% = %!data%`. Who reads it today: `BuilderChannel.goal`, three plang tests under `test/channel/` and `test/module/channel/`, some C# channel tests, and `io-channels.md:242`. A failure's place, `%where.goal%` and `%where.step%`, is read by no goal, and the error answers it itself (`%!data.goal.name%`, `%!data.step.text%`), so `%where%` goes too.

A recovery that succeeds is the step's answer, so `%!data%` after the step is Fix's answer, as today: the action leaves it (`goal/step/action/this.cs`, `Leave`).

A goal that a step calls reads the caller's last answer first, and its own last answer is the caller's when it returns, as today. When it fails, the caller's `%!data%` is what it was before the call: it is the last data returned to the goal you're in (Ingi, 2026-12-26), and a failed call returned nothing.

**OBP.** One door: the frame that keeps a name is `call.Push(names, …)`, and all of them go through it. The names each goal reads today (`%response%`, `%chunk%`, a tool's arguments) stay, in the same frame. To look at when it's built: whether the name `!data` and what it holds is said in four places or by the frame, which is born for a call. No flag, no copy put back afterwards.

**Locked core.** Behaviour only, in events and in the call memory. No new member by this reading.

**Several variables from it, in one step** (Ingi, 2026-12-28): `- set %value%=%!data.value%, %path%=%!data.path%` as a goal's first step. Two things to it:

- It builds as one set for each variable already, in order: 20 of 20 over four wordings, with no teaching (the builder, 2026-12-28; each step alone in its goal). No step like it is in the repo, so it gets a plang test with values of its own: `- set %name% = "Ann", %age% = 5`.
- **Every action's answer overwrites `%!data%`, a set's too** (Ingi, 2026-12-28: "we can't do only void, so all !data is overwritten each time"). A set returns the data it stored, so after `set %x% = 5`, `%!data%` is 5, as today. Two ways round it were talked over and dropped: a set that leaves `%!data%` alone, and only an action that isn't void changing it.
- **So a goal that needs what came in more than once keeps it first:** `- set %file% = %!data%`, then `%file.path%` and `%file.value%` all through the goal. The line above builds, but its second `%!data%` is the value just set. The docs and the teaching of `on.event` show the way to write it, and it gets a plang test.

## Stage 2: a write never waits for itself

`write out %r.exists%`, where the path needs a permission and an event writes a line out while the permission is asked: the app stops for good (run by security, `permission-gate` 72). `channel/type/stream/this.cs`, `Write`, holds the stream while the value is encoded, on the word that the value was opened just above. A value that names a variable isn't: it is read inside the write, and what that runs waits for the same stream.

What a value runs when it's read is run before the stream is held. Behaviour only; `channel` is locked. A file written to a channel is held whole in memory today (run: 33.6 MB for a binary file of 32, 134 for a text file), which the architect had wrong. This branch must not make it worse; making it stream is in the backlog.

## Stage 3: the build's checks

No check reads a word of the step's text; each reads the answer's code.

1. **`%!data%` first in a block is refused,** unless the step names it (Ingi, "7. Yes"). Nothing came before it there. The count: 4 of 856 blocks have it, all 4 wrong. A recovery's block is one of these: after stage 1 its `%!data%` is what the failed action found, which the step didn't mean either.
2. **An assert of a value written in the step** (`isTrue`, `isFalse`, `isNull`, `isNotNull`) is refused: it answers the same in every run. The count: 1 of 215, and that one was wrong.
3. **The check of `Key`** refused a right answer, `Key="NotFound"` for "ignore if not found", since the step doesn't write that word; the writer then left the key out, and the step carried on past every error. `on.error`'s `Key` says with a mark, `[Implied]`, that a step may give it in other words (Ingi, 2026-12-28; decision 26), and a text there isn't refused as invented. It isn't asked of the decider either: the writer never invents one, 0 of 354 (decision 31). The writer is taught the common keys as plang spells them: `NotFound`, `PermissionDenied`, `Timeout`. What is left is that the decider lists `on.error` for such a step: the builder teaches it what the clause is for, and measures 20 builds each in English and Icelandic.
4. **A calculation nobody uses the answer of is refused** (Ingi, 2026-12-28: "Yes"). `divide %price% by 2` built as `math.divide` alone does nothing, and builds today without a word.
   - **What is asked:** does the next action that runs read `%!data%`, in the same step or first in the next one. The build asks it already inside one step, for `sort` (`Route`, `ReadsData`). It counts as used too when the calculation is the last of its goal, since the caller gets it; when the next action calls a goal, which may read it; and when the action has an `on error` of its own, since its failure is what the step is after.
   - **Which actions:** those that change nothing and only answer say so themselves, with a mark beside `[Question]` on the class, asked through the catalog's action. The math actions, the questions (`file.exists`, `variable.exists`, `list.contains`), the list actions that only read, `crypto.hash`. Not `signing.verify`, which is asked for its failure, nor `sort` and the others the build writes back. Ingi's yes covers the mark, which is on the locked catalog. .NET has one that says just this, `System.Diagnostics.Contracts.Pure`: the coder says whether it serves before a new one is made.
   - **What the refusal says:** what the step calculates is used by nothing; if the step changes a variable, write the set that keeps it. It must not make the writer change a variable the step only reads (`add %price% and %tax%`): the builder measures it, 20 builds of each kind, before the branch goes on.
   - **The count,** over the 659 built files: 187 such answers, and none of them would be refused wrongly. (Five `signing.verify` and one compare with an `on error` are the ones asked for their failure.)

## What `permission-gate` left

Its tester found that five of the looks right before something opens by name have no test, and four smaller guards neither (`permission-gate` 80, rows 35 to 39). Tests alone. The C# suite may have grown slower with that branch: the codeanalyzer measures it, and the tests that race a link are cut to the tries they need.

## Left out

- A step-called goal's `%!data%` as a dict of its parameters: it knows their names.
- `write out %!event%` ends `ValueTooDeep`: its own line in the backlog, unless stage 1's tests meet it.
- Claims in other words that build wrong: needs the decider, not a check. Stays in the backlog.

## Tests

`test/plan/last-answer/`, one plang test for each line under "What the developer sees", in words. `S827` and `S828` in `SchemaDataTests` are written and skipped; they are let run with stage 1. The rows are in `test.md`.

