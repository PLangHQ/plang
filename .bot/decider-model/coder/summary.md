# decider-model, coder

**Version:** v1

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

## What's left (builder)

- Build `os/system/builder/BuildGoal/Decide.goal` and `BuildGoal/Start.goal` again: their `.pr`s still hold `model` under `default` (four places).
- The proof: both keys pasted, then a build with no key, which has to succeed.
