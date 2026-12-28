# last-answer: coder

**Version:** v1 (stages 1 to 3, the review fixes, decisions 16 to 19 and 21 to 23)

**What this is.** `%!data%` is the last data given to the goal you're in: first what came in, then each answer. A goal run by an event starts with what the event is about (an action's properties, what a goal was called with), a recovery with what it recovers from.

**Done**
- **Whose it is:** a goal's frame keeps `!data` (`Keeper` in `call/goal/this.cs`), whoever starts the goal. Each caller hands over what comes first: an event, a recovery, a channel, a permission question, an llm validator, a tool, a tool call, a request's chunk and progress, a program's line, the PlangOS shell page. `%chunk%` and `%progress%` stay the program's variables.
- **Never saved:** every frame holds it in a private slot (`_answer` in `call/this.cs`), apart from the program's variables, so a snapshot and `%!call.scope.parameter%` never show it. After a resume a read of it is the ordinary "not set" error. `%!event!data%` is read from the slot of the event's frame (`Event` in `call/list/this.cs`), so it isn't saved either; the event and its `item` are.
- **`remove`:** a variable is removed from where a set of it lands (`Variable.Remove`). A goal that removed its own parameter used to keep it and delete its caller's. A removed one stays removed over a snapshot (a bare null in `property/list/this.cs`).
- **A plang channel** settles what is written before it holds the stream.
- **What the build refuses:** `%!data%` first in a block when the step doesn't name it (`Unanswered`); an assert of a written value (`module/assert/Unvarying.cs`); a calculation nothing uses (`[Calculation]`, `Unused`).
- **The set that refusal asks for** is put to the decider by the variable it writes: does the step change `%price%`? (`question/variable/this.cs`, stands at 0.5, the builder's words in `confirm.template`.)
- **Review:** a C# fault while an event's properties are made is the action's failure; a goal's name nobody has looked up reads back from a snapshot.

**Waits for Ingi**
- `event.on.before.Start` taking what makes the Data, so a C# event (debug's) makes nothing. Not committed: `held-before-start.diff.txt` here, made on b874dc147's code, so it is applied by hand. It re-pins the surface. The auditor's H1 to H3 are to be taken with it.
- `on.error`'s `Key` asked of the decider (`[Implied]` on the property). Not built. Three `DataBuildTests` rows are red until then.
- Decision 15: whether the action runs with exactly the values the event was shown. Not built.

**Open**
- A question that waits inside a recovery can't be resumed (`ActionNotFound`). The same on runtime2; it is in the backlog for `two-answers`.

**Measured by the builder** (425b57f0a): 59 of 60 divide steps built with the right set, no variable that is only read was overwritten. A set of a variable the step doesn't name is no longer put to the decider: `Cover` refuses it.

**Next:** the tester's gate. The plang tests have not run since stage 1.

**Example**
`divide %price% by 2` answered `math.divide(A=%price%, B=2)` before `write out "b"` is refused; the retry gives `math.divide(…); variable.set(Name=%price%, Value=%!data%)`, and the decider says the step changes `%price%`. For `add %price% and %tax%` it says no, and the set is refused.
