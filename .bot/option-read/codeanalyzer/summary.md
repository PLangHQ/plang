# codeanalyzer, option-read

**Version:** v1 (the one review of part 1, `d26355f4e..3bc7b6274`). Verdict: FAIL.

## What this is
An option a step gave that can't be read now stops the step when the action reads it (`data.option<T>`). One whose variable is empty reads as the action's setting, else its default. A clause (`on.error`, `on.cache`, `on.timeout`) runs in a call of its own (`call.clause`).

## What was done
Review only, no production code changed. Full findings: `v1/report.md`.

- **F1, blocking:** no test walks the build over options naming variables nothing has set. With `Given()` reverted, `variable.set` `Default` and `file.read` `Type` throw out of the build walk and the sweep stays green. The coder adds that test.
- **F2:** a plain `data<T>` answers the default with a setting's error on it.
- **F3 (for part 2):** an empty option's `Peek()` is null where `Value()` finds the setting (`channel.set`, `on.cache` `Key`).
- F4 small, F5 older smells in touched files.
- Bench on planghost: branch equals base.

Next: the architect rules on each finding.

## Code example
The pattern F2 and F3 are about, one question with two answers:

```csharp
if (await Read(await Context.Setting.Get(action, Name)) is { IsNull: false } setting) return setting;
// F2, suggested: if (!Success) return null;
```
