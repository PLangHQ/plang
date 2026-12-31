# auditor, plang-js

**Version:** v3 (matches the coder's). **Verdict: PASS** on `1202c37b7`; next is docs.

**What this is:** the audit of plang.js stage 1, the browser side that reads, writes and signs a Data in plang's format.

**What was done:** v2 failed on one regression (the `long` kind refused `"42\n"`). v3 checked the fix, ran its test class (27 / 0) and measured the build bench the codeanalyzer still owed (clean 25.8 s, incremental 6.8 s, planghost, no earlier row there to compare; the compile plang.js adds is 0.13 s). Details: `v3/report.md`.

**Open (not blocking):** two untested catch filters, the tester's gaps, the compiler step unrun off linux-x64; stage 2 must publish `js/plang`.

**Code example** (the fix):

```csharp
return long.TryParse(r.String(), System.Globalization.NumberStyles.Integer,
    System.Globalization.CultureInfo.InvariantCulture, out var value)
```

**Review of v2:** the coder answered the one finding in `a00117b1b`.
