# security, plang-js

**Version:** v4. **Verdict: PASS** on `f54c857304`: next is the auditor. Finding 4 (medium) also goes to the coder.

**What this is:** review of plang.js stage 3a: an answer now steers the page (element verbs, events with action lists, navigate, goal calls), and page code runs before and after.

**What was done:** semgrep, a read of the js/plang code, and a temporary browser probe (removed). Details: `v4/result.md`, `../security-report.json`.

**Open:**
- 4 (medium): a `before` on a click that waits for the network does not stop a submit button; one server-bound event also keeps the page's own synchronous guard from running. The fix's shape is the architect's.
- 5 (low): bindings pile up, so one click can send several times.
- 6 (low): the depth limit covers calls, not `navigate step` loops.
- 1 stays accepted (received signature unchecked). For 2b / `webserver` 3: a signed GET is no consent, replay is unsettled, others' html needs `name` stripped as well as scripts.

**Code example** (why finding 4 happens):

```ts
// event/on/this.ts: a promise is waited for, and stop() is then too late for the browser's own action
if ((answer instanceof Promise ? await answer : answer) !== false) continue;
stop();   // event.preventDefault(), after the form was sent
```
