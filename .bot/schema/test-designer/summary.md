# test-designer — schema — v1

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are stage 1's tests, red before any code.

**Done:** 90 C# tests (81 red, 9 green) in `PLang.Tests/Modules/App/Modules/schema/`; 6 plang tests and their index in `test/plan/schema/`. Rows, findings and readings: `tests.md`.

**Next:** the architect answers the findings (first: how the builder writes the short form); plang-builder builds the `.pr`s; the coder implements. The stage 4 list is not started.

**Pattern:** a step in formal, run as a goal's, then the variable or error is read back.

```csharp
await Made($"{{{Sent}, \"age\": \"42\"}}");
await Assert.That(await Type("form.age")).IsEqualTo("number");
```
