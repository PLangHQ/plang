# Test coverage, stage 3a

One test for a behaviour, in Chromium, the stand-in answering.

| Behaviour | Sense |
|---|---|
| `element`: `show`, `hide`, `focus`, `scroll`, `remove` on one element and on many | green |
| the writes of 2a, now as `element` | green |
| `call` in an answer calls the goal with its properties | green |
| `event`: the click runs its actions, in order | green |
| an event's element removed: the event is gone, also when an element of that id comes back | green |
| `navigate`: the address changes, no request; back asks again | green |
| `navigate` with `replace` adds no history entry | green |
| `navigate` with `step` -1, -2, 1 moves in history; 0 reloads | green |
| `before` returning false stops; returning nothing or anything else goes on (submit, click, goal call, error show) | green / negative |
| `after` runs after | green |

| Failure | Expected |
|---|---|
| a verb there is none of | an error naming it |
| an event on a selector that matches nothing | an error |
| an action that fails | the ones after it don't run; the error shows |
| `navigate` to another origin or protocol | refused |
| a goal that calls itself from its answer | stops at the limit with an error |
| a `call` whose value names an element | an error |
