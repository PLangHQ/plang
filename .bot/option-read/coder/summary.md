# option-read, coder

- **Version:** v1, part 1 (`v1/plan.md`, `v1/result.md`)
- **What this is:** an option the step gave and that can't be read stops the step when the action reads it, instead of the action quietly going on without it. One whose variable is there and holds nothing reads as when the step names none.
- **What was done:** `data.option<T>` (`PLang/app/data/option.cs`), made by the generated code for each option a step or a setting gives. An empty one asks the setting of the action running, then its default, when it is read (`data<T>.Value()`, `PLang/app/data/this.cs`). A clause (`on.error`, `on.cache`, `on.timeout`) runs in a call of its own, `call.clause`, so the action running is the clause while it reads its options. Whoever checks a step and doesn't run it asks with `Given()`. Tests in `PLang.Tests/Modules/App/Modules/option/` and `test/plan/option-read/`.
- **After the review (decisions 37, 38, 40):** test 26 walks the build over every option (`OptionBuildTests`) and guards the quiet asks; four that nothing can make throw are as runtime2 has them; a plain `data<T>` whose setting can't be read answers nothing (test 27). The list is in `v1/result.md`.
- **What is left of part 1:** the architect reads the fix. A run saved inside a recovery's own action can't be resumed, as before this branch: the backlog's (decision 34). Part 2 is not started.

```csharp
var separator = await Separator.Value();              // %by% holds nothing: the setting, else ","
if (await Name.Given() is { Success: false }) …       // a check asks: nothing stops, the error is on the option
```
