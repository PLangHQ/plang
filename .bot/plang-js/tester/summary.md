# tester, plang-js

**Version:** v8 (matches the coder's). **Verdict: PASS** on `2f97ffd5b`; next is security (already PASS on the same code).

**What this is:** test review of plang.js stage 2a, the browser side that sends a page's links and forms as signed Data and shows what comes back, against a stand-in server.

**What was done:** the 145 plang.js tests 12 times in a row (green, also under load); the built `.js` broken in a batch with a canary; the survivors probed against the real build. No source changed. The coder's gate on `e730b8d13` stands. Details: `v8/result.md`, `../test-report.json`.

**Open (not blocking, worth closing before 2b):** nothing tests that a page's own `preventDefault()` stops the send, or that a last line without a newline is shown. Smaller: a click inside a link, `on.submit.after`, textarea, decimal and multiple-select inputs.

**Code example** (the kind of test that is missing):

```csharp
await page.Evaluate("document.querySelector('#mine').addEventListener('click', e => e.preventDefault()); document.querySelector('#mine').click()");
await Assert.That(site.Requests.Count).IsEqualTo(0);   // after a plain link as control
```

**Before:** v1 to v3 passed stage 1.
