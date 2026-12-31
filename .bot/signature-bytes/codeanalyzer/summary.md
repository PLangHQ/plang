# codeanalyzer: signature-bytes

**Version:** v3, stage 2, what plang keeps (`d2f655e86e..58eb6dc538`). **Verdict: FAIL, coder next.** (v1 and v2, stage 1: PASS.)

## What this is
A signature covers the signed record's bytes as sent. Stage 2: a store row, a value closed with the app's own key and a
`.plang` file hold those bytes, inside the app's own record, which says what is about the value (`!`).

## What was done
Review only: `v3/report.md`. To fix:
1. A normal file's own signature sent as `%x!sender%` carries the `!` notes (confirmed by probe). Coder.
2. Two refusals have no test (beside a layer; two signatures then a layer). Coder or test designer.
3. to 5. Names, a nonce compared by text, small readability.

Bench: request and held memory unchanged. A signed row costs much less to read and save, and holds its record's bytes.

## Code example
```csharp
// the view comes from the arrival, and a file is read in Out: so the file's signature "crosses"
View = ReferenceEquals(view ?? arrival?.View, View.Store) ? View.Store : View.Out;
```
