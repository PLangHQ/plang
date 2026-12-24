# never-set — test-designer summary

**Version:** v1

**What this is:** tests written before the code for "reading a variable that was never set is an error" (`architect/plan/`).

**Done (after the architect's review, 1d9358de5):** 155 C# tests in `NeverSet*` classes (64 green, 91 red), plus E10 in GoalCallTests (red). J4 is green (the red was the test's), E7 removed, C3b/E8/E9 added. E11 waits for Ingi.

**Also in this branch:** the old-rule tests turned around, plang tests and words in `test/`. Per row: `tests.md`.

**Findings (rows not as listed):** E6 green, A4/A5 partly green, A9/E3/F8 already stop, F5 also red for a text. A list literal with a missing field loops zero times, silently (in the backlog).

**Next:** plang-builder builds the `.pr` files listed at the end of `tests.md`; coder starts stage 1.

**Example** (a formal step, run as a goal):

```csharp
var result = await Run("output.write(Data=%nme%)");
await Stops(result, "%nme%");   // VariableNotFound, naming it
```
