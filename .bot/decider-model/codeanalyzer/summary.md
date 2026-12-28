# decider-model, codeanalyzer

**Version:** v1. **Verdict: FAIL**, coder next.

## What this is
The decider asks with its own model (`%!llm.decider.setting.model%`), so a saved or set `llm.setting.model` no longer
reaches it.

## What was done
Reviewed the whole branch (`v1/report.md`). Production code is right. Tests 1 and 2 seen red against the old option.
Test 4 (`ASavedModel_IsReadBack`) stays green when `Model` is not persisted: it reads from the same app, in memory.
Also small stale paths in `Decide.code.md` and `code-modules.md`. All mutations and probes reverted; only `.bot/` and
the bench rows are committed.

## Code example
```csharp
// read back from disk: a new root on the same folder
await using var again = global::PLang.Tests.Root.App(folder).TestSigning();
var read = await again.actor.list.System.Context.Setting.Get<decider.setting>();
```
