# codeanalyzer: encryption

**Version:** v7, stage 4 (with a password). **Verdict: FAIL**, coder next.

## What this is
`encrypt %x% with password %pw%`: a key worked out by Argon2id, two at a time, with `%!crypto.setting.password%` for the numbers.

## What was done
Review only: `v7/report.md`. Earlier stages are closed. Open:
1. Blocking: the places are remade when `parallel` differs, so two settings taking turns have no limit. One count of those at work, each waiting on its own number (tried, reverted).
2. Blocking: a root request +31 KB, 25 of it the nested password setting's defaults, built whether or not a password is used.
3. Not blocking: a key's `Contracts` asks its view; `encrypt` with no algorithm asks for the crypto setting twice.

## Code example
```csharp
// module/key/code/Default.cs, today: another number, a fresh set of places
if (_place is { } place && place.count == count) return place.semaphore;
var semaphore = new SemaphoreSlim(count);
```
