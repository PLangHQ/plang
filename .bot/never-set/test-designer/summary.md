# never-set — test-designer summary

**Version:** v1

**What this is:** tests written before the code for "reading a variable that was never set is an error" (`architect/plan/`).

**Done:** 204 C# tests in `NeverSet*` classes, all green at 19bb2b316, with the rows the three reviews found (A13-A21, G6-G9, J9-J11, K7, K8). plang suite: 341 pass, 0 fail, 1 skipped at 7f3296188. The final review passed; the tester is on it.

**Also in this branch:** the old-rule tests turned around, plang tests and words in `test/`. Per row: `tests.md`.

**Findings (rows not as listed):** E6 green, A4/A5 partly green, A9/E3/F8 already stop, F5 also red for a text. A list literal with a missing field loops zero times, silently (in the backlog).

**Next:** nothing open for test-designer. The older counts in `tests.md` are kept as history.

**Example** (a formal step, run as a goal):

```csharp
var result = await Run("output.write(Data=%nme%)");
await Stops(result, "%nme%");   // VariableNotFound, naming it
```
