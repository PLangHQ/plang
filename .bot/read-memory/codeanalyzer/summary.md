# read-memory — codeanalyzer

**Version:** v1

**What this is:** a json file that was read and looked into stayed in memory until the program ended. The coder broke
the cycle: `_opened` (json content's parse) holds weakly, and `source.Open` reads through a copy that holds no table.

**What was done:** reviewed 228955cf0..114f63daa. **FAIL → coder**, small. Details in `v1/report.md`.

- `source.cs:380` `copy._read = null` has no test (removed, 16/16 still green). It is needed: two contexts, neither
  writes, and the opened values stay alive.
- `source.cs:362-367` comment; `ReadIsLetGoTests.cs:223` is not the plan's row 7; two old comment smells.
- No locked-core member added. Bench request part: no growth.

**Code example** (the case without a test):

```csharp
await value.Open(Ctx);
await value.Open(App.actor.list.System.Context);   // this copy would carry Ctx's table
```
