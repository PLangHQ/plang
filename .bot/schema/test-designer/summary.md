# test-designer — schema — v1

**What this is:** a json schema file becomes a plang type (plan: `.bot/schema/architect/plan/`). These are stage 1's tests, red before any code.

**Done:** the stage 4 list (`stage4.md`). 128 C# tests (116 red, 12 green), run with runtime2 and `sensitive` merged in, in `PLang.Tests/Modules/App/Modules/schema/`; 6 plang tests and their index in `test/plan/schema/`. Rows, findings and readings: `tests.md`.

**Next:** the architect reads the report, then the coder implements stage 1. plang-builder builds the `.pr`s. A test that needs a secret makes up its own value.

**Pattern:** a step in formal, run as a goal's, then the variable or error is read back.

```csharp
await Made($"{{{Sent}, \"age\": \"42\"}}");
await Assert.That(await Type("form.age")).IsEqualTo("number");
```
