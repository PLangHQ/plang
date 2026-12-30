# codeanalyzer: encryption

**Version:** v12, the v11 rulings on `encryption-shape` (619ee7f26..23cc8140c). **Verdict: PASS**, 2b goes into `encryption`.

## What this is
The app's signature says "I closed this" or "this is my run" only over what it made itself, and only that opens or goes on.

## What was done
Review only: `v12/report.md`. What a value came encrypted with is under no signature now, so the app's own run goes on after it is encrypted and kept again. One note for the docs: that mark can be taken off a store row without the row failing to verify.

## Code example
```csharp
// wire/kind/plang/writer.cs: the hashed record leaves out its name and its mark
if (!hashed && (View == Snapshot || View == Store) && record.Encryption is { } encryption && ...)
```
