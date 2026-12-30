# codeanalyzer: encryption

**Version:** v4, stage 2a (06532d683 to 0a74f17fb). **Verdict: FAIL**, coder next.

## What this is
`encrypt` and `decrypt` for the app itself: a new layer of plang's format beside `signature`, and a file the app encrypted opening where it is read.

## What was done
Review only: `v4/report.md`. Stage 1 (v1 to v3) is closed. Open:
1. Blocking: `sign` on an arrived closed value keeps its mark, so it is written under the app's signature and opens at the next read.
2. A dict or list literal drops the mark, and a dump shows the content.
3. A plain read pays 384 B, 264 of it the unguarded `await Opened`.
4. Identity's two doors differ on a numeric publicKey.

## Code example
```csharp
// data/this.cs: the mark goes when a signature is removed, not when another takes its place
if (value == null) Changed();
else _signature = value;
```
