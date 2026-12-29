# codeanalyzer, option-read

**Version:** v2 (part 2, `3bc7b6274..2978ec510`). Verdict: FAIL. The fixes (`bc129dfcc..0280b0c75`) then **PASS**; see the last section of `v2/report.md`. Next: the coder's full run. The list below is the FAIL's, closed by decisions 56 to 58.
v1 (part 1): FAIL on one missing test, fixed (decisions 37 to 41).

## What this is
An option a step gave that can't be read stops the step when the action reads it (`data.option<T>`). An empty one reads as when the step names none: the action's setting, else its default.

## What was done
Review only, no production change. Findings, and the hash each run was on: `v2/report.md`.

- **F1:** `permission.give` `Expires` empty, with a saved setting: a run-only permission with an end; `Always` with an end accepted.
- **F2:** an empty `Actor`, `Template`, `Signature`, `Verbs` or `Expires` with no setting is refused (`ValueRequired`).
- **F3:** `terminal.start`'s empty `Input` is not its setting.
- **F4:** a permission question is asked before some options that then stop the step. The architect weighs it.
- **F5, F6:** the timer test passes for the wrong reason; test 11 can't see `llm.query`'s change; `permission.give`'s `Always.Given()` is unreachable.
- Bench adds nothing; the 12 plang tests pass.

## Code example
The root of F1 and F2, "was it given" asked apart from "does it hold something":

```csharp
private async Task<bool> HasEnd() => … !(await Expires.Held()).IsNull;   // never asks the setting
… me.Sign(given, View.Store, Expires, …)                                 // reads Value(), which does
```
