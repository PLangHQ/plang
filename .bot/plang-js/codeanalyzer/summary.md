# codeanalyzer, plang-js

**Version:** v6. **Verdict: FAIL** on `ba25a9f2f` (stage 2a, round 3); next is the coder.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** v5's three findings are fixed: the errors are now one list, `app.screen.error`. Two things that
worked before moved: an error that an answer's script takes off the page stays gone, and the back button no longer
clears an error whose asker is gone. Details: `v6/report.md`.

**Code example** (finding 1):

```ts
this.app.screen.error.stand(message.first);
await writer.run();
this.app.screen.error.stand(message.first);   // missing: a script may have taken it off
```

**Open, for the architect:** an error sent as the `value` of an element call is not in the list; parts into one
`plang-target` landing out of order; a page's `<body>` attributes; the `before` rule and `on.click`.

**Before:** v1 failed stage 1, v2 passed it, v3, v4 and v5 failed stage 2a.
