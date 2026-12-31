# tester, plang-js

**Version:** v3 (matches the coder's). **Verdict: PASS** on `2288606f0`; next is the auditor.

**What this is:** test review of plang.js stage 1, the browser side that reads, writes and signs a Data in plang's format. v3 covers the auditor's fix: the `long` number kind reads a text with white space around it again.

**What was done:** deletion test on the fix (its two rows go red), the text read compared with what the parent did on 16 inputs (same, and overflow now answers an error instead of throwing), the number and plang.js tests run. The coder's gate on `a00117b1b` stands; no new red names. No source changed. Details: `v3/result.md`, `../test-report.json`.

**Open (not blocking):** no test for a written-back signature's `expires`/`contracts`, nor for `browser.stop` on a dead pipe; smaller gaps in the report.

**Code example** (the test that guards the fix):

```csharp
[Arguments("long", " 42\n", "42")]
public async Task ATextWithSpaceAroundTheNumber_IsRead(string kind, string text, string digits)
```

**Review of v2:** the auditor found the v2 number tests read only json, so a text held as a value was untested. The coder's new test reads through `type.Create(text)`.
