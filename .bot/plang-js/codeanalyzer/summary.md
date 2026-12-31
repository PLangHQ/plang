# codeanalyzer, plang-js

**Version:** v5. **Verdict: FAIL** on `19bc487d3` (stage 2a, round 2); next is the coder.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** v4's four findings are fixed. Three remain, all about which errors stay on the page: an event's
failure inside an answer is still wiped by a later line; an error from before the next ask can come back after it;
a part put between the asker and its error makes errors pile up. Details: `v5/report.md`.

**Open, for the architect:** whether a page script's own goal call clears the errors at the page's top; parts into one
`plang-target` landing out of order; a page's `<body>` attributes; the `before` rule and `on.click`.

**Code example** (finding 3): which errors are an asker's is read from the DOM, and held in a list elsewhere.

```ts
// element/this.ts: lost as soon as anything stands between
for (let e = this.neighbor; e?.classList.contains(Error.shown); e = e.nextElementSibling) elements.push(e);
```

**Before:** v1 failed stage 1, v2 passed it, v3 and v4 failed stage 2a.
