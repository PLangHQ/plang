# codeanalyzer, plang-js

**Version:** v14

**What this is:** review of plang.js stage 3a (an answer steers the page: `element`, `event`, `navigate`, `call`, before/after).

**What was done:** v10 to v13 are in their reports; v13 passed. The auditor (v14) then failed it: the rest of a slow answer wrote and bound on the page the person had moved to. v14 judged the fix (`c9fcfa9314`): **PASS, next tester**. Two mutations of mine each turned a `LateTests` case red. Two nits, not blocking (`v14/report.md`).

**Open for the architect:** `call` and `error` of an answer whose page is gone; A2 and A3 (auditor v14); security finding 4 (a server's `before click` that calls a goal does not stop a submit button).

**Code example:** a verb that steers the page asks whether its page is still shown, after its last await.

```ts
const selector = app.screen.element.get(await this.word('element', context));
if (answer.isGone) return data;
for (const element of selector.named) element.on.get(on).bind(when, () => this.#run(element, action));
```
