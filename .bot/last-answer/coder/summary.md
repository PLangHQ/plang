# last-answer: coder

**Version:** v1 (stages 1 to 3, the review fixes, decisions 16 to 28)

**What this is.** `%!data%` is the last data given to the goal you're in: first what came in, then each answer. A goal run by an event starts with what the event is about (an action's options, what a goal was called with), a recovery with what it recovers from.

**Done**
- **Whose it is:** a goal's frame keeps `!data` (`Keeper` in `call/goal/this.cs`), whoever starts the goal. Each caller hands over what comes first: an event, a recovery, a channel, a permission question, an llm validator, a tool, a tool call, a request's chunk and progress, a program's line, the PlangOS shell page. `%chunk%` and `%progress%` stay the program's variables.
- **Never saved:** every frame holds it in a private slot (`_answer` in `call/this.cs`), apart from the program's variables, so a snapshot and `%!call.scope.parameter%` never show it. After a resume a read of it is the ordinary "not set" error. `%!event!data%` is read from the slot of the event's frame.
- **An action's options, before it** (25): `goal/step/action/option.cs`, an internal value holding the action and its frame. An option is worked out when it is read, that one alone, with the step's variables; read whole it is a dict of them all. The action reads its own after its before events, so what the event's goal sets reaches it.
- **An event that runs on its own** (30) gets the options as they are when it starts (`event/call/this.cs`), none opened. It asks the `Parallel` its step wrote; one that only a setting turns on is not seen, and such an event reads them live.
- **`Key`** (26): `on.error`'s `Key` is marked `[Implied]` (`property.IsImplied`). A text there that the step's words don't hold is asked of the decider (`question/text/this.cs`) and refused only on a no.
- **A failure is on the action's frame whoever caused it** (28): recorded once, at the end of `Attempt`.
- **`remove`:** a variable is removed from where a set of it lands (`Variable.Remove`).
- **A plang channel** settles what is written before it holds the stream.
- **What the build refuses:** `%!data%` first in a block when the step doesn't name it (`Unanswered`); an assert of a written value (`module/assert/Unvarying.cs`); a calculation nothing uses (`[Calculation]`, `Unused`).
- **The set that refusal asks for** is put to the decider by the variable it writes (`question/variable/this.cs`).
- **The `.patch` files under `.bot`** are removed and ignored (Ingi).

**Dropped:** the argument on `event.on.before.Start` (27): a before event costs 176 bytes more than an after one, so it isn't needed.

**Open**
- A question that waits inside a recovery can't be resumed (`ActionNotFound`). The same on runtime2; it is in the backlog for `two-answers`.

**Next:** the builder measures `Key` and builds row 71; the tester's gate. The plang tests have not been run by the coder since stage 1.

**Example**
`before each file.save, call Check`, and Check reads `%!data.path%`: only `Path` is worked out for it. `delete 'gone.txt', ignore if not found` answered `on.error(Key="NotFound", Ignore=true)` asks the decider whether the words give that key.
