# security, plang-js

**Version:** v6. **Verdict: PASS** on `f12486360f`: next is the auditor.

**What this is:** review of plang.js stage 3a: an answer steers the page (element verbs, events with action lists,
navigate, goal calls), and page code runs before and after.

**What was done:** v4 reviewed the stage, v5 a rename and tests. v6 judged the fix for auditor A1 (a slow answer wrote
and bound on the next page): `page.shows` / `answer.isGone`, asked by writes to a selector, by `event` and by
`navigate` (`v6/result.md`, `../security-report.json`). A1 is closed.

**Open:**
- 4 (medium, with the architect): a `before` on a click that waits for the network does not stop a submit button, and one
  server-bound event keeps the page's own synchronous guard from running. Settle before 3b.
- 5 (low): bindings pile up; one on `body` or `html` outlives its page.
- 6 (low): the depth limit covers calls, not `navigate step` loops.
- 7 (low, by reading): until the next page is drawn, a left answer's lines still land.
- 1 stays accepted. For 2b / `webserver` 3: a signed GET is no consent, replay is unsettled, others' html needs `name`
  stripped as well as scripts.

**Code example** (the guard, asked after the last await):

```ts
// type/item/event/this.ts
const selector = app.screen.element.get(await this.word('element', context));
if (answer.isGone) return data;
for (const element of selector.named) element.on.get(on).bind(when, () => this.#run(element, action));
```
