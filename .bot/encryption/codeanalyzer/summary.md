# codeanalyzer: encryption

**Version:** v2, stage 1's fixes at ce7d8faa1. **Verdict: FAIL**, coder next.

## What this is
The app's encryption keys (made, renamed, archived, listed, saved), and names no longer taken from outside. `encrypt` and `decrypt` still refuse.

## What was done
Review only: `v2/report.md`. v1's findings are closed. Two small ones left: a `null` publicKey throws a `NullReferenceException` (key and identity), and a key held by name can't be read back once saved.

## Code example
Finding 1, the init both types share:
```csharp
init => _publicKey = value.Replace('+', '-').Replace('/', '_').TrimEnd('=');   // value is null when the record says so
```
