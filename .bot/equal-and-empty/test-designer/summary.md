# equal-and-empty — test-designer v2 (part 2A)

**What this is:** what "empty" and "equal" mean, on the values. Tests first; no production code. Part 1 (`\%`) is done and green.

**What was done**
- C# rows 8 and 9: `PLang.Tests/Types/App/EqualEmptyTests/EveryTypeTests.cs`. Rows 10, 11, 12: `EqualAndEmptyEdgeTests.cs`. 83 cases: 16 red, 67 green.
- Eleven plang tests, one per comment under Part2A in `test/plan/equal-and-empty/start.goal`, with fixtures (json and png files) beside them. Unbuilt.
- Part 1's two tests that left files in the tree now delete them.

**Row 8** asks through the `isempty` operator, so it needs no new member. `table`, `code` and `image` with nothing in them wait for Ingi (`Waiting`); an image with bytes is asked.

**Row 9** covers the types with an `Equals` of their own. A new value type that declares one and isn't listed fails `EveryValueWithItsOwnEquals_IsAskedInRow9`.

```csharp
var answer = await new Operator("isempty").Evaluate(value, null, Ctx);
```

**Next:** the coder implements 2A; then the builder builds the plang tests.
