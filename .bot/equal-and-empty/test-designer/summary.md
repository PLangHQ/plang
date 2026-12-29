# equal-and-empty — test-designer v2 (part 2A)

**What this is:** what "empty" and "equal" mean, on the values. Tests first; no production code. Part 1 (`\%`) is done and green.

**What was done**
- C# rows 8 and 9: `PLang.Tests/Types/App/EqualEmptyTests/EveryTypeTests.cs`. Rows 10, 11, 12: `EqualAndEmptyEdgeTests.cs`. 87 cases: 17 red, 70 green.
- `EveryFormatTests.cs`: a file of 0 bytes in every format is empty; a new extension fails until listed. Image, code and table formats wait for Ingi (`.csv` answers no today). A `.pr` of 0 bytes has its own case: its own error, never yes or no.
- Decisions 39, 40: a choice is its name, whatever case (`TwoChoicesOfOneName_AreEqual_WhateverCase`).
- Eleven plang tests, one per comment under Part2A in `test/plan/equal-and-empty/start.goal`, with fixtures (json and png files) beside them. Unbuilt.
- Part 1's two tests that left files in the tree now delete them.

**Row 8** asks through the `isempty` operator, so it needs no new member. `table`, `code` and `image` with nothing in them wait for Ingi (`Waiting`); an image with bytes is asked.

**Row 9** covers the types with an `Equals` of their own. A new value type that declares one and isn't listed fails `EveryValueWithItsOwnEquals_IsAskedInRow9`.

```csharp
var answer = await new Operator("isempty").Evaluate(value, null, Ctx);
```

**Next:** the coder implements 2A; then the builder builds the plang tests.
