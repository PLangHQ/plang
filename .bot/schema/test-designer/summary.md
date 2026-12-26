# test-designer — schema — v1

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are the tests that
say what "done" is, written before the code.

**Done (99bac7233):** every row of the architect's `test.md`, stages 1 to 8, up to decision 92, has a test, but those
named below. C# in `PLang.Tests/Modules/App/Modules/schema/` (classes `Schema*`) and `.../builder/` (`SchemaBuildTests`,
and row 19 in `RefusedAnswerBuildTests`). Plang in `test/plan/schema/`, P1 to P32. Stage 1 and the rows' history:
`tests.md`. Stage 4's existing tests that pin the old answer: `stage4.md`.

**Since (decisions 92 to 95, e980c2105):** part 3 is in and stage 2 is green but 7a (needs stage 5's store). Rows
12g, 12h, 8a, 8b are added; stage 3's tests follow decision 95.

**Since (decisions 96 to 98, b75a0e686):** stage 3 is in. Rows 12i to 12s (`SchemaWholeTests`), 9b, 6a, 8c, 8d, 16b,
P26's new words and P33 are written; 45t's cases are stage 3's rows now. 12m to 12p are green, each seen red by
breaking its line.

**Red, waiting for code:** 9b, 12g to 12j, 12q, 12r, 6a's joined list, 8c, 8d's object case, 16b's choices, 7a; stages
4 (`SchemaMissingTests`), 5 (`SchemaStoredTests`), 6 (`SchemaLlmTests`), 7
(`SchemaSensitiveTests`), 8 (`SchemaBuildTests`). `WaitsForIngi_S35a_*` waits for Ingi (52).

**Can't be written as worded:** a plang test can't see `****` (P31; C# S701 does). The plang tests P22 to P32 aren't
built: plang-builder builds each stage's when its code is in.

**Stage 4's old answers (80) are changed** (`stage4.md`): E4, E5, E6, E11, E13 moved to a schema's field and are
green; IfHandler's two, A17, F9, C3b and `MissingIsEmpty` are red until stage 4. Decision 100 waits for Ingi: leave
12e, 12h, 8d and stage 5's 13.

**Next:**
- When the coder commits a part: check its rows are green for their own reasons; 75's and 45ag stay green.

**Gotchas:**
- `SchemaPartsTests` (17a, 17b) and `SchemaChoiceTests` (12d) can eat the machine's memory: run them with
  `DOTNET_GCHeapHardLimit=0x80000000`.
- Two apps in a C# test share a store only after `AsOneTest()`, then `Another()` (`NeverSetFixture`).
- A `Text(path)` of null is also an error: use `ReadsEmpty`.
- A row refused as "is no word plang takes" can pass a test that only looks for the word.
- S219 times each run against an ordinary input of an eighth the size, never a fixed bound.

**Pattern:** a step in formal, run as a goal's, then the variable or error is read back.

```csharp
await Made($"{{{Sent}, \"age\": \"42\"}}");
await Assert.That(await Type("form.age")).IsEqualTo("number");
```
