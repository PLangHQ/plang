# codeanalyzer: signature-bytes

**Version:** v4, stage 2's round (`1a440a0685..3c54e10b97`, `2ea212432c`). **Verdict: FAIL, coder next.** (v3: FAIL; v1 and v2, stage 1: PASS.)

## What this is
A signature covers the signed record's bytes as sent. Stage 2: what plang keeps holds those bytes, inside the app's own
record, which says what is about the value (`!`).

## What was done
Review only: `v4/report.md`. v3's leak is closed. One new finding: `data/reader/this.cs:102` takes a signed layer in any
view that keeps, so a stranger's run (read in the `Snapshot` view) brings a layer nobody checks, and `signing.verify`
answers true on a forged one (probed; the old line refuses it).

## Code example
```csharp
// Snapshot keeps, whoever sent the run
if (typeRef is not { IsNull: false } && (reader.Arrival != null || reader.View.Keeps) && IsSigned(reader))
```
