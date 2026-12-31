# codeanalyzer, plang-js

**Version:** v7. **Verdict: PASS** on `2733dd3d0` (stage 2a, round 4); next is the tester.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** v6's two findings are fixed: an answer's errors stand again after each whole line
(`channel/type/message/this.ts`), and who asks is an element, the page's own code too (`app.screen.script`), with back
and forward as `Page.follow`. Details: `v7/report.md`.

**Code example:**

```ts
finally { this.app.screen.error.stand(this.first); }   // Message.#arrived: the one place every line passes
```

**Not counted:** `screen.script` reads as a `<script>` element; `Page.land`'s earlier `stand` has no test.

**Open, for the architect:** an `after` of a call in the answer can't take plang's error away; an element call's error
value is not in the list; parts landing out of order in one `plang-target`; a page's `<body>` attributes; what a `before`
answers; `on.click`.

**Before:** v1 failed stage 1, v2 passed it, v3 to v6 failed stage 2a.
