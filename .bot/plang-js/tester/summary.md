# tester, plang-js

**Version:** v10 (matches the coder's). **Verdict: PASS** on `2606f25e8`; next is security, which already passed the same code (v3), so the auditor.

**What this is:** test review of plang.js stage 2a after the auditor: form input names that hid DOM members, a `data:` address that ran script, a goal call with no input becoming a GET, two untested guards, and runtime2's new wire for signatures.

**What was done:** the plang.js tests run repeatedly (160, 2 skipped for P-384); the built `.js` broken in two batches. Every fix goes red when broken. The coder's gate on `b4d32e67c` stands. No source changed. Details: `v10/result.md`, `../test-report.json`.

**Open (minor, not blocking):** `replaceChildren`, `prepend`, `before`, `closest` off the prototype are unpinned. v8's smaller holes (`on.submit.after`, textarea, decimal, multiple select) are still untested.

**Code example** (the test that would pin it):

```csharp
const string names = """<input name="before"><input name="prepend"><input name="replaceChildren">""";
site.Answer("/add", await site.Call("before", "#list", await site.Html("<i>x</i>")));
```

**Before:** v8 passed with two holes (`preventDefault`, a last line without a newline), both closed now. v1 to v3 passed stage 1.
