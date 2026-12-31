# tester, plang-js

**Version:** v13 (matches the coder's). **Verdict: FAIL** on `aa0e81c4a7`, tests only. Next: coder.

**What this is:** test review of plang.js stage 3a: an answer steers the page (`element`, `event`, `call`, `navigate`), and a page's own code runs before and after what plang.js does.

**What was done:** the plang.js tests run repeatedly (214, 2 skipped for P-384), then the built `.js` broken one behaviour at a time. No source changed. Details: `v13/result.md`, `../test-report.json`.

**To fix:** tests for the two major holes (a failing action stops a submit; a throwing click `before` stops). The five minor ones are cheap: `v13/probes.cs.txt` has a test for each.

**Code example:**

```csharp
// a failing action before a submit: the form is not sent
await page.Press("#send");
await Task.Delay(500);
await Assert.That(string.Join(",", site.Requests.Select(r => r.Path))).IsEqualTo("/bind");
```

**Before:** v10 passed stage 2a.
