# webserver, coder

**Version:** v5, stage 2, run 1, round 3: the codeanalyzer's two findings (`codeanalyzer/v4/report.md`).

**What this is.** Plang can now answer on the web. `start webserver` opens a port, `add route` says which goal answers an address, and what the goal writes out is the answer. Run 2 adds what a visitor sends, events around a request, limits, and an answer's own status and cookies.

**What the reviewer flagged, and what changed.** Both came with the round before.

1. A goal call given one value with no name is refused, and the error told what the variable held:

```csharp
// before: an event's, a route's and on start's call have no rows, so this fell back to the value
var text = __action?["Parameter"]?.Value?.RawText ?? value.ToString();
// after: the parameter says what the step wrote, %x%
var text = Parameter!.Peek().ToString();
```

2. Every app's type list had room for 512 classes, 4 KB each. Only the one that reads them all has it now (`PLang/app/type/list/Code.cs`, `this.cs`). A sub app's birth is 35 KB again, a root's 2,066 KB.

**The round before (v4):** `on start call X size=%size%` is given what the step reads, through one member, `action.Start(goal, caller, context)`; ten smaller ones are in `v4/result.md`.

**The server:** `PLang/app/module/webserver/` and `module/route/`. Only `webserver/code/Kestrel.cs` knows ASP.NET. The answer's channel is `module/webserver/channel/`. A request is a third thing an app is made from (`origin/request.cs`).

**For the architect:** the points in `codeanalyzer/v4/report.md` and in `v3/result.md` are open.

**Next:** the codeanalyzer again, then security. Run 2 has not been started. The builder has nothing to build.

**The gate:** `./dev.sh full` on `c8c116565` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7391 | 70: 68 stubs of run 2, `AListOfAddresses_TakesOneFromAVariable` (waits for files to be served), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (581 pass, 1 skipped, 16 stale: run 2's, not built yet) |
