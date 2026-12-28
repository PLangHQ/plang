# last-answer: coder

**Version:** v1 (stages 1 to 3, and the review fixes)

**What this is.** `%!data%` is the last data given to the goal you're in: first what came in, then each answer. A goal run by an event starts with what the event is about (an action's properties, what a goal was called with), a recovery with what it recovers from.

**Done**
- Stage 1: a frame that keeps the name `!data` holds it (`context.call.Push`); events, recovery, a permission question and called goals use it.
- Stage 2: a plang channel settles what is written before it holds the stream.
- Stage 3, what the build refuses: `%!data%` first in a block, one-line or indented, when the step doesn't name it (`Unanswered`); an assert of a written value (`module/assert/Unvarying.cs`); a calculation nothing uses (`[Calculation]`, `Unused`). A calculation whose next step has no code yet is asked again with it.
- Review: a C# fault while an event's properties are made is the action's failure (8e99b5aa8); a goal's name nobody has looked up reads back from a snapshot (be10b1833).

**Waits for Ingi**
- `event.on.before.Start` taking what makes the Data, so a C# event (debug's) makes nothing. Built and tested, not committed: `held-before-start.diff.txt` here (made on b874dc147's code, so it is applied by hand). It re-pins the surface.
- `on.error`'s `Key` asked of the decider (`[Implied]` on the property). Not built. Three `DataBuildTests` rows are red until then.

**Next:** the builder's measuring of the refusals (20 builds of each kind). If the decider doesn't pick `variable.set`, the check adds it to the step's actions.

**Example**
`divide %price% by 2` answered `math.divide(A=%price%, B=2)` before `write out "b"` is refused; the retry gives `math.divide(…); variable.set(Name=%price%, Value=%!data%)`.
