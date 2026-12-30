# codeanalyzer: encryption

**Version:** v5, 2a's fixes. **Verdict: FAIL** on one thing, coder next.

## What this is
`encrypt` and `decrypt` for the app itself (stage 2a), and the fixes to the v4 review.

## What was done
Review only: `v5/report.md`. Stage 1 is closed, and v4's signing, literal, plain-read and identity findings are mended. Open:
1. Blocking: a literal copies a Data for each variable (`Settle`), about 420 B each. `Follow` in its place is cheaper than before the fix (tried, sweep green but the standing root one).
2. Not blocking: `Identity.Read` births three identities for a record; `encryption.Key` hides `item.Key`.

The root request's 14 KB in v4 was one noisy run; three runs each show no difference.

## Code example
```csharp
// type/item/dict/this.cs and list/this.cs
if (entry.IsVariable) entry = await entry.Follow(data.Context);   // was: await entry.Settle()
```
