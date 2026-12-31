# codeanalyzer, plang-js

**Version:** v9. **Verdict: PASS** on `1ac194996` (code `b4d32e67c`, stage 2a); next is the tester.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests). This round: the coder's fixes for v8's
findings.

**What was done:** both findings and the nit are fixed. "Is this address this site's?" is answered once, by the goal;
`Signature.under` is gone; `around` is `closest`. With the protocol half of the answer taken out, the `blob:` rows of
`SendTests` and `GoalTests` go red (reverted). No new finding. Details: `v9/report.md`. The bench ran on a machine at
load 40, so its sweep time says nothing.

**Code example:**

```ts
// goal/this.ts — asked by the element (may plang take this link?) and the message (may this be signed and sent?)
get isThisSites(): boolean { return this.url.protocol === location.protocol && this.url.origin === location.origin; }
```

**Before:** v1 failed stage 1, v2 passed it, v3 to v6 failed stage 2a, v7 passed it, v8 failed the round after the
auditor on two small things.
