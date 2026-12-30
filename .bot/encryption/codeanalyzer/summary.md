# codeanalyzer: encryption

**Version:** v11, decision 61 on `encryption-shape` (e26a81587..619ee7f26). **Verdict: FAIL**, coder next.

## What this is
The app's signature says "I closed this" or "this is my run" only over what it made itself, and only that opens or goes on.

## What was done
Review only: `v11/report.md`. The rule holds against the ways round v10. Two block: the app's own run, once encrypted, no longer goes on after it is saved or kept in a row again (regression); and the `SavedRun()` test helper makes a run that can never go on, so its refusals prove nothing. With a real run one test goes red: a run signed with a contract goes on.

## Code example
```csharp
// a run the app took, the one a test of "does not go on" needs
await Ctx.Variable.Set("run", await _app.Snapshot(Ctx));
```
