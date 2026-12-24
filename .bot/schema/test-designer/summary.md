# test-designer — schema — v1

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are stage 1's tests, red before any code.

**Done:** the stage 4 list (`stage4.md`). 101 C# tests (91 red, 10 green) in `PLang.Tests/Modules/App/Modules/schema/`; 6 plang tests and their index in `test/plan/schema/`. Rows, findings and readings: `tests.md`.

**Next:** plang-builder builds the `.pr`s; the coder implements stage 1. The architect answers the three questions in `stage4.md`.

**Pattern:** a step in formal, run as a goal's, then the variable or error is read back.

```csharp
await Made($"{{{Sent}, \"age\": \"42\"}}");
await Assert.That(await Type("form.age")).IsEqualTo("number");
```
