# test-designer: as-decimal

**Version:** v1

**What this is:** `as` gives the kind it names, whatever the value was before, or an error.

**What was done:**
- `PLang.Tests/Modules/App/Modules/variable/AsKindTests.cs` (rows 8-12): 22 cases, 17 red before the code.
  Green guards: row 12 (4 cases) and a schema's decimal field given a variable's double.
- `test/plan/as-decimal/` (rows 1-7), for the builder to build. Not yet built, so not yet run.

**Example:**

```csharp
var goal = await Read(App, await Pr("3.10", As("price", "777.25", Decimal)));   // the .pr with the number's own characters
```

**Outside the table, for the architect:** `image/gif` declared `image/png` stays gif with no word (image's own `Create`
answers itself; only a strict declaration checks). `status` declares no kinds.

**Next:** coder, after `kept-values`.
