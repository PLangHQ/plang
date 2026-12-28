# read-memory — codeanalyzer

**Version:** v2

**What this is:** a json file that was read and looked into stayed in memory until the program ended. The coder broke
the cycle: `_opened` (json content's parse) holds weakly, and `source.Open` reads through a copy that holds no table.

**What was done:** v1 reviewed 228955cf0..114f63daa (FAIL, small: one line without a test). v2 reviewed
114f63daa..30a6ea54c: **PASS → tester**. Details in `v2/report.md`.

- Both new or changed tests were seen red without the line they pin; 17/17 on the tip.
- Left, not blocking: `source.cs:7, 9, 110, 126` cite `Mint` and `Ready`, which no longer exist (older).
- The full run is still owed before the branch lands. No locked-core member added.

**Code example** (what the v1 gap needed):

```csharp
await value.Open(Ctx);
await value.Open(App.actor.list.System.Context);   // without copy._read = null this copy carries Ctx's table
```
