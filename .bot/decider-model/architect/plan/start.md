# decider-model

The decider asks with its own model, whatever model the app's llm uses.

**Status:** to be built, 2026-12-28. Off runtime2 9e9dcd63a. The first real chain on planghost: coder, builder, codeanalyzer.

**The lighter way:** small, nothing in the locked core. The coder's own test first, seen red. One review at the end.

## Why

Found by the builder on planghost on its first run with real keys (`.bot/planghost-builder/builder/v1/result.md`): the OpenAI key is pasted into a build, that build succeeds, and every build after it in the same app stops with `HttpError` 400, "Unknown model: gpt-6-luna", at `Decide.goal:22`.

Nobody has seen it here, because the keys come from the environment here and are never saved. A new user has none, so it hits them on their second build. It also hits an app that chooses a model of its own:

```plang
- set %!llm.setting.model% = "gpt-5.4"
- save %!llm.setting%
```

## The cause (read, and it fits the run)

1. A key that is asked for is saved with its whole setting (`PLang/app/module/llm/setting/IKey.cs`, `Asked`), so `llm.setting`'s row holds `Model` too.
2. An option a step leaves out is taken from the settings before the action's own default: the action's row, then its module's (`PLang/app/actor/setting/this.cs`, `Answer`; the order is in `PLang.Generators/Emission/Property/Data/this.cs`, `EmitResolveLocal`).
3. `llm.decider` has an option `Model` (`PLang/app/module/llm/decider.cs`), and so does `llm.setting`. They are two services' models under one name.

## What changes

The decider's key and endpoint are in its own setting already, `PLang/app/module/llm/decider.setting.cs`. **Its model joins them there:** `%!llm.decider.setting.model%`, `jev-latest` when nothing else is said, tagged as `Endpoint` is.

**The option `Model` on `llm.decider` goes.** No step names it. `TypeSafe` takes the model from the setting it already reads, as it takes the endpoint.

The order the settings are asked in stays as it is. It's right for an option that means the same for every action of the module (`cache`).

By pattern: one question, one answer, on the element (which model the decider asks with is the decider's to say), and replaced, never added beside.

## Tests (C#, beside `DeciderSettingTests`)

| # | What | Expected |
|---|---|---|
| 1 | `llm.setting` saved whole with a made-up key, then the decider asks | the request says `jev-latest`; red before the change |
| 2 | `%!llm.setting.model%` set for the run, then the decider asks | `jev-latest`; red before the change |
| 3 | `%!llm.decider.setting.model%` set, then the decider asks | the model that was set |
| 4 | the same setting saved and read back | the same model |

A made-up key only, never a real one, and nothing sent out.

## The builder

- Build `Decide.goal` and `BuildGoal/Start.goal` again (the four `llm.decider` steps), so their `.pr`s no longer hold `model` under `default`. An old `.pr` still runs: only a property is checked against the class, never a default.
- **The proof:** both keys pasted as the instructions say, then the third command, the build with no key. It has to succeed. That is the run that failed.

## Docs

`docs/modules/llm.md`'s table of settings gets the line for the model, and `Documentation/v0.2/code-modules.md` ("Config resolution") and `os/system/builder/BuildGoal/Decide.code.md:35` say where it is now.

## Not here

That a pasted key saves all of its setting, also what nobody chose, is a question of its own, in the backlog.
