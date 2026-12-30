# codeanalyzer: encryption

**Version:** v3, f1011ef9b. **Verdict: FAIL** on one small finding, coder next.

## What this is
The app's encryption keys (made, renamed, archived, listed, saved), and names no longer taken from outside. `encrypt` and `decrypt` still refuse.

## What was done
Review only: `v3/report.md`. Everything from v1 and v2 is closed. Left: `Identity.Create`'s dict arm takes an empty publicKey and throws `MissingMethodException` on an object one. One open question for the architect: a saved snapshot holds a key's name (decision 22 against 24).

## Code example
```csharp
// identity/type/identity.cs:197 — a second birth that asks less than the reader does
global::app.type.item.dict.@this record when record.Has("publicKey") && record.Clr("publicKey", typeof(string)) is string key
```
