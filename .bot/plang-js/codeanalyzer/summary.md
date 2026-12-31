# codeanalyzer, plang-js

**Version:** v4. **Verdict: FAIL** on `4f18b958f` (stage 2a, round 1); next is the coder.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** v3's thirteen findings are fixed. One remains of the same shape as v3's fourth: an error said
before a part that replaces the asker is wiped, unless that part is a whole page. Also errors read in reverse order,
and two guards with silent failures have no test. Details: `v4/report.md`.

**Open, for the architect:** parts into one `plang-target` can land out of order; a page answer's `<body>` attributes
are dropped; the `before` rule and `on.click` the coder raised.

**Code example** (finding 1):

```ts
// only a whole page puts the errors back; a part into #cart, which holds the asker, takes them with it
if (isFirst) { ...; for (const error of first.error) await this.stand(error); }
```

**Before:** v1 failed stage 1, v2 passed it, v3 failed stage 2a.
