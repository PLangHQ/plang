# never-set — test-designer summary

**Version:** v1

**What this is:** tests written before the code for "reading a variable that was never set is an error" (`architect/plan/`).

**Done:** 153 C# tests in `NeverSet*` classes (61 green, 92 red), the old-rule tests turned around, plang tests and words in `test/`. Per row: `tests.md`.

**Findings (rows not as listed):** E7 (a list literal with a missing field loops zero times, silently), J4 (one of two concurrent writes is lost), E6 green, A4/A5 partly green, A9/E3/F8 already stop, F5 also red for a text.

**Next:** plang-builder builds the `.pr` files listed at the end of `tests.md`; coder starts stage 1.

**Example** (a formal step, run as a goal):

```csharp
var result = await Run("output.write(Data=%nme%)");
await Stops(result, "%nme%");   // VariableNotFound, naming it
```
