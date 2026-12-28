# decider-model, codeanalyzer

**Version:** v2. **Verdict: PASS**, tester next.

## What this is
The decider asks with its own model (`%!llm.decider.setting.model%`), so a saved or set `llm.setting.model` no longer
reaches it.

## What was done
v1 failed on a saved-setting test that never read from disk, and stale doc lines (`v1/report.md`). Both are fixed
(`v2/report.md`): the two saved tests go red with `Store` removed, and the doc's references match the source.

## Code example
```csharp
// read back from disk: a new root on the same folder
await using var again = global::PLang.Tests.Root.App(folder).TestSigning();
var read = await again.actor.list.System.Context.Setting.Get<decider.setting>();
```
