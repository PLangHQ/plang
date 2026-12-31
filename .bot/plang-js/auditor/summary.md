# auditor, plang-js

**Version:** v10 (matches the coder's). **Verdict: PASS**; next is docs.

**What this is:** the audit of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests).

**What was done:** checked the fixes for v8's A1-A5 and the wire the runtime2 merge brought, probed in Chromium that plang
accepts the browser's signature over 16 kinds of input (temporary tests, removed), ran the plang.js tests (158 passed,
2 skipped, 0 failed). Details: `v10/report.md`.

**Open, deferred:** B1 a signed answer the page sends on loses its earlier signatures (decide in 2b); B2 only a plain text
is pinned as accepted by plang; B3 four prototype verbs without an input-name test.

**Code example** (B1):

```ts
const answer = await app.goal['/a'].call();   // signed by the server
await app.goal['/b'].call(answer);            // goes out under the page's signature alone
```

**Before:** v8 failed (input names over DOM members, `data:` address); both fixed.
