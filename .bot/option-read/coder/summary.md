# option-read, coder

- **Version:** v1, part 1 (`v1/plan.md`, `v1/result.md`)
- **What this is:** an option the step gave and that can't be read stops the step when the action reads it, instead of the action quietly going on without it.
- **What was done:** `data.option<T>` (`PLang/app/data/option.cs`), made by the generated code for each option a step or a setting gives. Whoever checks a step and doesn't run it asks with `Given()`. A clause that can't be read leaves the step's own error, with why in its list. Tests in `PLang.Tests/Modules/App/Modules/option/` and `test/plan/option-read/`.
- **What is left of part 1:** null through a variable (decision 17), which waits for Ingi's answer on `virtual` for `data<T>.Value()`. Then `./dev.sh full`, once. Part 2 is not started.

```csharp
string name = await Name.Clr<string>("default");      // an action reads: one that can't be read stops the step
if (await Name.Given() is { Success: false }) …       // a check asks: nothing stops, the error is on the option
```
