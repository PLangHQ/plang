# tester, plang-js

**Version:** v14 (matches the coder's). **Verdict: PASS** on `ea95049e34`. Next: security.

**What this is:** test review of plang.js stage 3a: an answer steers the page (`element`, `event`, `call`, `navigate`), and a page's own code runs before and after what plang.js does.

**What was done:** v13 failed on seven guards that could be removed with every test green. The coder added or tightened a test for each. Each of the seven breaks was made again on the built js and turns a test red. 219 js tests, 217 pass, 2 skipped (P-384). No source changed. Details: `v14/result.md`, `../test-report.json`.

**Code example:**

```csharp
// an action that fails before the submit stops it: the form is not sent
await Assert.That(site.Requests.Count(r => r.Path == "/order")).IsEqualTo(when == "after" ? 1 : 0);
```

**Open, not from the tests:** security's finding 4 (medium), for the architect; `coder/baseline-failures.txt` is missing.
