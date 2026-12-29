# option-read, coder

- **Version:** v1, parts 1 and 2 (`v1/plan.md`, `v1/result.md`, `v1/part-2.md`)
- **What this is:** an option the step gave and that can't be read stops the step when the action reads it, instead of the action quietly going on without it. One whose variable is there and holds nothing reads as when the step names none.
- **Part 1:** `data.option<T>` (`PLang/app/data/option.cs`), made by the generated code for each option a step or a setting gives. An empty one asks the setting of the action running, then its default, when it is read (`data<T>.Value()`, `PLang/app/data/this.cs`). A clause runs in a call of its own, `call.clause`. Whoever checks a step and doesn't run it asks with `Given()`.
- **Part 2:** every action reads its options as their own type and before it does anything (a request, a question, a file); `View.Option` stops on a refused setting; the checks and null guards the read made needless are gone. Commits and what was seen red: `v1/part-2.md`.
- **What is left:** `channel.set` and the generated `Given()` wait, uncommitted, for Ingi's yes to the surface golden (17 lines removed, none added). Then the architect's read, `heavy ./dev.sh full` once on the last commit, and the reviews. Plang tests have not been run on part 2's code.

```csharp
var separator = await Separator.Value();              // %by% holds nothing: the setting, else ","
if (await Name.Given() is { Success: false }) …       // a check asks: nothing stops, the error is on the option
```
