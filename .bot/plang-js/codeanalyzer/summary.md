# codeanalyzer, plang-js

**Version:** v8. **Verdict: FAIL** on `cb018a5b8` (stage 2a, after the auditor); next is the coder.

**What this is:** review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and
shows what comes back (`js/plang`, against a stand-in server in the tests). This round: the auditor's A1 to A5 and the
merge of runtime2's wire.

**What was done:** A1 to A5 hold. Two small findings, details in `v8/report.md`:
1. `isPlangs` (`screen/element/this.ts`) and `Message.#send` answer "is this this site's?" differently: a `blob:` link is
   taken, then refused (probed). One member on `Goal`, asked by both; a test that a `blob:` link is not prevented.
2. `Signature.under` is read only by `ReadTests.cs:192`: remove it.

**Code example** (the fix for 1):

```ts
// goal/this.ts — a blob: has this site's origin, so the protocol counts too
get isThisSite(): boolean { return this.url.protocol === location.protocol && this.url.origin === location.origin; }
```

**Before:** v1 failed stage 1, v2 passed it, v3 to v6 failed stage 2a, v7 passed it.
