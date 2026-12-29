# option-read, coder

- **Version:** v1, part 1 (`v1/plan.md`, `v1/result.md`)
- **What this is:** an option the step gave and that can't be read stops the step when the action reads it, instead of the action quietly going on without it. One whose variable is there and holds nothing reads as when the step names none.
- **What was done:** `data.option<T>` (`PLang/app/data/option.cs`), made by the generated code for each option a step or a setting gives. It knows its action, so an empty one finds the action's setting, then its default, when it is read (`data<T>.Value()`). The order is said once, on the action: `Option`, `Fallback`, `Refusal` (`PLang/app/goal/step/action/this.cs`). Whoever checks a step and doesn't run it asks with `Given()`. Tests in `PLang.Tests/Modules/App/Modules/option/` and `test/plan/option-read/`.
- **What is left of part 1:** the builder builds `test/plan/option-read/module/list/split/AnEmptySeparatorIsTheComma` and the index; then `./dev.sh full`, once, on the architect's word; then the codeanalyzer. Part 2 is not started.

```csharp
var separator = await Separator.Value();              // %by% holds nothing: the setting, else ","
if (await Name.Given() is { Success: false }) …       // a check asks: nothing stops, the error is on the option
```
