# auditor, plang-js

**Version:** v14 (matches the coder's). **Verdict: FAIL**; next is coder.

**What this is:** the audit of plang.js stage 3a, where an answer steers the page (`element`, `event`, `call`, `navigate`)
and a page's own code runs before and after what plang.js does.

**What was done:** read the other three reviews, traced the seams, probed one in Chromium (temporary test, removed), ran
the plang.js tests (219: 217 passed, 2 skipped). Details: `v14/report.md`.

**Open, pre-merge:** A1, a late answer's writes and event bindings land on the page the person moved to.
**Deferred:** A2 events on `body` run on every later page; A3 a submit guard on a form that stays the browser's is skipped
silently; security 4 to be settled before 3b. From v10: B1 to B3 (2b).

**Code example** (A1): only the page asks whether the person has gone on.

```ts
// page/this.ts: asked
if (isFirst ? this.isPast(first) : first !== this.#shown) return;
// type/item/event/this.ts: not asked; binds on whatever page is there
for (const element of app.screen.element.get(selector).named) element.on.get(on).bind(when, run);
```
