# tester, plang-js

**Version:** v2 (matches the coder's). **Verdict: PASS** on `c5449929f`; next is the auditor.

**What this is:** test review of plang.js stage 1, the browser side that reads, writes and signs a Data in plang's format.

**What was done:** the plang.js tests run and repeated, the built `.js` mutated, browser/plang agreement probed, the changed C# files' coverage taken. No source changed. Details: `v2/result.md`, `../test-report.json`.

**Open (not blocking):** no test for a written-back signature's `expires`/`contracts`, nor for `browser.stop` on a dead pipe; smaller gaps in the report.

**Code example** (the missing test's shape):

```csharp
var more = sent.Replace("\"identity\"", "\"expires\":\"2030-01-01T00:00:00.0000000+00:00\",\"contracts\":[\"C0\"],\"identity\"");
var back = await page.Text("return await plang.write(plang.read(a0))", more);
await Assert.That(Wire.Same(more, back)).IsTrue();
```
