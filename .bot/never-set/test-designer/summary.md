# never-set — test-designer summary

**Version:** v1

**What this is:** tests written before the code for "reading a variable that was never set is an error" (`architect/plan/`).

**Done (after Ingi's `set default` ruling, c77978652):** 160 C# tests in `NeverSet*` classes (68 green, 92 red). A null given stays null; a missing field given is a name with no value. E5 turned around, E10 rewritten through an llm query, E11-E13 added.

**Also in this branch:** the old-rule tests turned around, plang tests and words in `test/`. Per row: `tests.md`.

**Findings (rows not as listed):** E6 green, A4/A5 partly green, A9/E3/F8 already stop, F5 also red for a text. A list literal with a missing field loops zero times, silently (in the backlog).

**Next:** plang-builder builds the `.pr` files listed at the end of `tests.md`; coder starts stage 1.

**Example** (a formal step, run as a goal):

```csharp
var result = await Run("output.write(Data=%nme%)");
await Stops(result, "%nme%");   // VariableNotFound, naming it
```
