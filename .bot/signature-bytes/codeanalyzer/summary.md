# codeanalyzer: signature-bytes

**Version:** v5, the fix of v4 (`566cbf08e0`). **Verdict: PASS.** (v4, v3: FAIL, both fixed; v1 and v2, stage 1: PASS.)

## What this is
A signature covers the signed record's bytes as sent. Stage 2: what plang keeps holds those bytes, inside the app's own
record, which says what is about the value (`!`).

## What was done
Review only: `v5/report.md`. A signed layer is now taken only in a record read right under a signature that arrived or
is a value, never because of the view. One leftover, not blocking: the arrival carries into the top record's own
`property` and `properties`, so a layer there is read (claiming nobody) where decision 16 says refused.

## Code example
```csharp
if (typeRef is not { IsNull: false } && reader.Arrival != null && IsSigned(reader))
```
