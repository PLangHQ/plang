# codeanalyzer, plang-js

**Version:** v16

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`,
before/after), after coder v16 did `architect/plan/brief-coder-3a-fix.md`: a click waits for its befores, the server's
events are bound once and go with their page, a past navigation answer lands nothing.

**What was done:** v14 passed. v16 judged `0b0bdfaebf`: **FAIL, next coder** (`v16/report.md`).
1. major: `Click.release()` asks whether the *hit* node is connected; a `before` that rewrites the button's label drops
   the submit silently (probed).
2. major, older (stage 1): a signed entry of a list is read as a dict, so a signed `call` in an `event` never runs and
   its signature is written over the page (probed).
3. minor: `hold`'s `defaultPrevented` guard, the `requestSubmit` branch, `Form`/`Page.isNavigation` can be removed with
   all js tests green.

**Open for the architect:** whether finding 2 is fixed now or written into 3b; a server's `after click` writes on the
page the click brought (N3); `call`/`error` of a gone answer.

**Code example** (finding 1's fix): hold what the browser acts on, not the node under the pointer.

```ts
const hit = event.composedPath()[0];
this.#acts = hit instanceof Element ? closest.call(hit, 'button, input, a, area, label, summary') ?? hit : hit;
```
