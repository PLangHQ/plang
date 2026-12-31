# v19: stage 8, how far up a step ends

On `e0bbb0b9cb`. The baseline is v18's gate on `c6c2738bfc`: one C# red, `ATeachingFileThatCantBeRead_…`, and plang 692 of 693, 1 skipped. New since then: the stubs of rows 147 to 167 and five plang tests not built.

| Part | Pattern | What is done |
|---|---|---|
| Levels | one door | a frame counts a return down as it leaves, in one place (`call.Leave`). A goal's frame is a level of every return; an event's frame is the last level of a cancel |
| `cancel it` | a birth fact | a return whose levels are the goals from the step up to the event's frame, and that frame. None there, or a task's, a tool's or a shortcut's frame first: an error, 400 |
| An event before | one question, one answer | a return that goes past the event is an answer in its place. Whoever takes the answer spends `Handled`, so it never goes further out as another event's cancel |
| Bound with no goal | one door | an event runs the action it holds, a goal call or another |
| A guard's status | behaviour on the owner | the request starts what is before it one at a time, and stops at a status of 400 or more |
| File types | | `ico`, `wasm`, `vtt`, `webmanifest`; `.mjs` is javascript, one more extension of `js` |
| Slow uploads | one type, used twice | a second `turn.list`: places for bodies still arriving, half of `request.concurrent`, taken before the turn, within the same wait |

Before a step, a return's levels count goals only: `return, 2 levels up` in the guard's goal ends that goal, the step doesn't happen, and the goal the step is in ends.

Tests first, each seen red. Mutations for rows 147, 156, 159 and 165.
