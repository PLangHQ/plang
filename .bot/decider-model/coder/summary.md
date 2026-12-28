# decider-model, coder

**Version:** v2 (tests and docs only; the production code is v1's)

## What this is

A build asks a decision service ("the decider") which actions each step uses. It asked with llm's model instead of its own as soon as llm's setting was saved or set, because `llm.decider` had an option `Model` and an option a step leaves out is looked up in the module's setting, `llm.setting`, which has a `Model` too. So the second build after pasting an OpenAI key stopped with 400, "Unknown model: gpt-6-luna".

## What was done

- `Model` is in the decider's own setting (`PLang/app/module/llm/decider.setting.cs`), `jev-latest`, tagged as `Endpoint`. The option is gone from `PLang/app/module/llm/decider.cs`; `code/TypeSafe.cs` reads the setting it already had. The order settings are asked in is unchanged.
- Four tests in `PLang.Tests/Modules/App/Modules/llm/DeciderSettingTests.cs`, all red before the change. The decider is now asked there as a step's action (`Ctx.Action(...).Start`): `new decider(Ctx)` never asks the settings for an option, so it did not show the bug.
- What the option's going took with it, not named in the plan: its line in `os/system/modules/llm/decider.notes.md`, and two pins: the surface golden (`action llm.decider` loses `Model : text`, architect decision 1) and `pick_golden.json` (the writer's prompt no longer offers `Model` for `llm.decider`; nothing else moved).
- Docs: `docs/modules/llm.md`, `Documentation/v0.2/code-modules.md`, `os/system/builder/BuildGoal/Decide.code.md` (whose path to `decider.cs` was also out of date).
- Checked once with a temporary test: a decider row saved on disk by the class before it had a model still reads, with its key, and its model is `jev-latest`.

## Code example

```plang
- set %!llm.setting.model% = "gpt-5.4"            / the llm's; a build still asks the decider with jev-latest
- set %!llm.decider.setting.model% = "jev-x"      / the decider's
```

## v2, after the codeanalyzer's review

- **The saved-model test guarded nothing:** it read from the same app, in memory. `ASavedModel_IsReadBack` and `ASavedKey_IsReadBack` now save in an app on disk and read in a new app on the same folder. Both seen red with `Store` taken off `Model` and `Key` (`received "jev-latest"`), then reverted. The key is compared outside the assert, so a red never prints the environment's real one.

```csharp
await using (var first = global::PLang.Tests.Root.App(folder).TestSigning()) { /* change, save */ }
await using var again = global::PLang.Tests.Root.App(folder).TestSigning();
await check(await again.actor.list.System.Context.Setting.Get<decider.setting>());
```

- **`Decide.code.md`:** the three paths, the step table and line numbers, stage 3, and how `%decider%` is read (json parses to a dict).
- **`code-modules.md`:** `TypeSafe.cs:26`; the llm paragraphs on tools, conversation, cache and parallel tools say what `OpenAi.cs` does. The line on parallel tools in `docs/modules/llm.md` too.

## `./dev.sh full` on this tree

| Suite | Total | Red |
|---|---|---|
| Modules | 6701 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root, known) |
| Types | 1112 | 0 |
| Wire | 698 | 0 |
| Data | 987 | 0 |
| Generator | 205 | 0 |
| Runtime | 1650 | 0 |
| plang | 467 | 0 (466 pass, 1 skipped, as the baseline) |

## What's left

- The codeanalyzer's second look. The builder's part is done (`../builder/v1/result.md`); v2 touches no `.goal` and no `.pr`.
- Seen, not touched: the `IBuilder` section of `code-modules.md` names `app/module/builder/`, which is `app/module/build/`.
