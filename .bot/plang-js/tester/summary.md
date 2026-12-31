# tester, plang-js

**Version:** v15 (matches the coder's). **Verdict: FAIL** on `53cc66c8fc`. Next: coder (tests only).

**What this is:** test review of plang.js stage 3a's last fix (auditor A1): the rest of a slow answer must not write, bind or move on a page the person went on to.

**What was done:** all 227 js tests pass (2 skipped, P-384); `LateTests` 30/30. Each guard was broken on the built js. The new ones hold, but five breaks stay green; the major one: an answer's own writes on the page it brought are tested nowhere. No source changed. Details: `v15/result.md`, `../test-report.json`; ready tests in `v15/probes.cs.txt`.

**Code example:** the missing test

```csharp
site.Answer("/p", await site.Html("""<p id="price">p</p>"""),
    await site.Element("replace", "#price", await site.Text("p costs 1")));
```

**Open, not from the tests:** security's finding 4; the architect's rule on `call`/`error` of a gone page; `coder/baseline-failures.txt` is missing.
