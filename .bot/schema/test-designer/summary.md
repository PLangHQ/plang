# test-designer — schema — v1

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are stage 1's tests, red before any code.

**Done:** the stage 4 list (`stage4.md`). 123 C# tests (110 red, 13 green), run with runtime2 and `sensitive` merged in, in `PLang.Tests/Modules/App/Modules/schema/`; 6 plang tests and their index in `test/plan/schema/`. Rows, findings and readings: `tests.md`.

**Stage 2:** 118 tests, all red, with rows 4a and 4b (`SchemaRuleTests`, `SchemaShapeTests`, `SchemaRefTests`, on `SchemaRuleFixture`), and one plang test. How each row was read: `tests.md`.

**Since:** the coder has implemented stage 1 and is in stage 2. Rows 4b and 6a added (22452147e). The plang tests are rewritten in words, 19 of them, P1 to P19 (decision 62, 65cad7ad6); P7, P18 and P19 are red until their features.

**Latest (9d5ad6484):** rows 6b-6d, 19b-19d, 45, 45ad, 45ae and P16b, and the plang tests' changes (P1-P20). Red until their fixes: 6b (additionalProperties), 6c, 6d's null-held pair, 19b (five kinds), 19d's same bytes, 45/45u's missing name (71), 45ad's kinds (70), 45ae's two whole values in one text (older than schema), 64's PlangsOwnNull case.

**Next:** plang-builder builds the `.pr`s; check any step it maps differently from its words. Check each stage 2 part's rows when the coder commits it. A test that needs a secret makes up its own value.

**Pattern:** a step in formal, run as a goal's, then the variable or error is read back.

```csharp
await Made($"{{{Sent}, \"age\": \"42\"}}");
await Assert.That(await Type("form.age")).IsEqualTo("number");
```
