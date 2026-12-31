# codeanalyzer: signature-bytes

**Version:** v2, stage 1, the bytes (c7f88c1869). **Verdict: PASS.** (v1, the first piece: PASS.)

## What this is
A signature covers the signed record's bytes as sent: they are hashed, sent and hashed again, never rewritten to check.

## What was done
Review only: `v2/report.md`. Two findings: the secret check in a signature's own write has no test (coder, before stage 2); "do the bytes cross in this view" is asked three times. Bench: request bytes unchanged. Signing costs fewer bytes; a signed value holds its record.

## Code example
```csharp
if (under == null && crosses) { /* write once */ record = stream.ToArray(); digest = hash.Of(record, kind); }
else digest = under?.Top.Digest(kind) ?? await settled.Digest(view!, kind, context);
```
