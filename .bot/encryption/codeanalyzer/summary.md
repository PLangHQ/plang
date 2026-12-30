# codeanalyzer: encryption

**Version:** v10, the fixes to v9 on `encryption-shape` (e26a81587). **Verdict: FAIL**, coder next.

## What this is
Signatures lie over each other: `%x!signature.list%` is who signed, `%x!sender%` who sent it. What the app closed for itself opens by itself only from its own files.

## What was done
Review only: `v10/report.md`. v9's sign and encrypt ways are closed, and its missing test is there. One blocks: another who has the app's encrypted file closes it again for the app; it opens to the old closed value, and a save makes a file that opens as the app's own. A `decrypt` step does the same.

## Code example
```csharp
// data/this.Transport.cs, and plang's Opened: after an open the sender does not lie over the signatures inside,
// so identity.Signed's guard keeps nothing of it
opened.Signature = new list(opened.Signature!.Top, read.Sender);
```
