# codeanalyzer: encryption

**Version:** v15, decision 65 on `encryption` (dd79384b3, read at 7e480f127). **Verdict: PASS**, ready to merge.

## What this is
What the app signs is opened first, so it is signed in the form every later read of it holds. It closes v14's find: a plain number another app signed couldn't be encrypted, or read back once used and saved.

## What was done
Review only: `v15/report.md`. Read `identity.Signed` against send, save, `encrypt`, store rows and snapshots; one mutation (12 red). Known and left with decision 62: senders that write no kind, and unread json sent on.

## Code example
```csharp
if (settled.Signature == null && settled.Error == null && view is not { Keeps: true }
    && settled.Peek() is source { IsBuilt: true })
    await settled.Value();
```
