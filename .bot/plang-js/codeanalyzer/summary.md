# codeanalyzer, plang-js

**Version:** v18

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`,
before/after). A click with a `before` that waits is held by the browser and done again after.

**What was done:** coder v18 (`0c1d1daa95`) fixed v17's two findings: a button a `before` disabled is sent with its
name; the click's selector is pinned; an endless ask for a textarea/select in a label is gone. v18 judged `62ee17a884d3fce77fbe7febcf9d1fdfa2a92e5b`:
**FAIL (small), next coder** (`v18/report.md`).
1. major, rare (from stage 2a): a post form never sends its image button.
2. minor: a disabled image button of a get form is sent as `name=value`, not `name.x`/`name.y`.
3. minor: `release` re-disables a button the page's own submit/invalid listener had enabled.

**Open for the architect:** fix now or backlog; C# reads no signed entry (before 3b).

**Code example** (finding 1's place): `form.elements` has no image inputs, so the submitter is never met.

```ts
for (const input of this.#elements) { /* an <input type=image> submitter is not here */ }
```
