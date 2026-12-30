# codeanalyzer: encryption

**Version:** v1, stage 1 at 53d2a79ed. **Verdict: FAIL**, coder next.

## What this is
The app's encryption keys (made, renamed, archived, listed, saved), and names no longer taken from outside. `encrypt` and `decrypt` still refuse.

## What was done
Review only: `v1/report.md`, bench rows in `Tools/Bench/record.md`. Fix before stage 2: findings 1 and 2 (the key's birth and reader). Finding 3 needs the architect's call, finding 5 possibly Ingi's yes. 4, 6, 7, 8 are small.

## Code example
Finding 1, what `Identity` does and `encryption.key` doesn't: a record without its public half is declined.
```csharp
global::app.type.item.dict.@this record when record.Has("publicKey") && ...
```
