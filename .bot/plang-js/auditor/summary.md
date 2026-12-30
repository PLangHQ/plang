# auditor, plang-js

**Version:** v2 (matches the coder's). **Verdict: FAIL**, one small fix; next is the coder.

**What this is:** the audit of plang.js stage 1, the browser side that reads, writes and signs a Data.

**What was done:** read the other reviews and traced the seams (plang.js against plang's wire code, the number kinds against the readers, the cdp change against its callers, the build). Wire binary: 799, 0 fail. Details: `v2/report.md`.

**Open:** `number/long` now refuses `"42\n"` through the value reader, which it read before (`PLang/app/type/item/number/kind/long/this.cs:13`). Deferred: two untested catch filters; the compiler build is unrun off linux-x64.

**Code example** (the fix):

```csharp
return long.TryParse(r.String(), System.Globalization.NumberStyles.Integer,
    System.Globalization.CultureInfo.InvariantCulture, out var value)
```
