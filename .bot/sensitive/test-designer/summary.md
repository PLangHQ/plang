# sensitive — test designer

**Version:** v1

**What this is.** A secret (`sensitive`) is used as `****`: `verify` says true for every password, and a stored one can
leave the app as its real characters. The plan is `.bot/sensitive/architect/plan/start.md`.

**Done.** Red tests for stages 0, 1a, 1d, 1c and 1b: `PLang.Tests/Modules/App/Modules/sensitive/` (186 tests, 121 red),
each tagged `[Category]`. The rows, what is red and what must stay green: `tests.md`, with what was found out about a
signed secret in the store.

**Left.** The goal tests in `test/plan/sensitive/` have no `.pr`: plang-builder builds them, then they are run. 1b and
stage 2 wait for Ingi.

**Example.** A step is formal, run as a goal's; a stop must not hold the secret:

```csharp
await Secret("password");
var result = await Run("condition.if(Left=%password%, Operator=\"contains\", Right=\"123\") { … }");
await StopsKeeping(result);
```
