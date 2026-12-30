# codeanalyzer: encryption

**Version:** v9, the signature layers on `encryption-shape` (13d8322db, decisions 51 to 57). **Verdict: FAIL**, coder next.

## What this is
Signatures lie over each other: `%x!signature.list%` is who signed, `%x!sender%` who sent it, and a send signs over what is there.

## What was done
Review only: `v9/report.md`. Three block: a `sign` step (or `encrypt` then `decrypt`) on the app's own file sent in by another makes it open as the app's own after a save; the sender check in `Secret.Opens` has no test; a root request is 16 to 21 KB more with no reason given. Decision 57 and the order of the check are held by tests.

## Code example
```csharp
// tried for finding 1, in identity.Signed, before `over` is asked: the foreign sender stays under
if (over != null && settled.Signature is { Sender: { } from } all && !from.Identity.Equals(this) && guarded)
    settled.Signature = all.Under(from).From(from);
```
