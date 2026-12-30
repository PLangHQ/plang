# webserver, coder

**Version:** v4, stage 2, run 1, round 2: the codeanalyzer's findings (`codeanalyzer/v3/report.md`).

**What this is.** Plang can now answer on the web. `start webserver` opens a port, `add route` says which goal answers an address, and what the goal writes out is the answer. Run 2 adds what a visitor sends, events around a request, limits, and an answer's own status and cookies.

**What the reviewer flagged, and what changed.** All eleven findings are answered (`v4/result.md`). The one that didn't work at all:

```plang
- set %page% = "/given"
- start webserver, port 0, on start call Configure address=%page%, write to %server%
```

answered `Variable %page% is not set`. Its cause was a goal call run in another context, written three times:

```csharp
// before, in start.cs, route/goal and event/call: the step's rows are looked up where the goal runs
new composed.@this(new goal.Call(server) { Name = goal, … }, server) { Property = call.Property, Default = call.Default }.Start(server)

// after, one member on the goal call: read where the step stands, run where it should
await call.Start(await call.Pick(Context, Context.App.goal.list, __action!.Step!.Goal), Context, context)
```

- **Also:** an address with U+FFFE is a 400; `%!user.path%` is written as text; a server that its `on start` goal stops never opens (`WebserverStopped`); the answer's channel is `PLang/app/module/webserver/channel/`; an error says whether a step threw it (`error.IsThrown`, internal).
- **Bytes:** a root birth is 2,066 KB (2,094 as reviewed, 2,040 on the parent). About 20 of the 26 KB are four new item types; about 6 KB has no single cause found.
- **Tests:** a plang test, `test/plan/webserver/module/webserver/start/OnStartIsGiven`, built and green; new C# tests in `StartStopTests`, `NamedByHostTests`, `OutTests` and `AddressTests`.

**The server:** `PLang/app/module/webserver/` and `module/route/`. Only `webserver/code/Kestrel.cs` knows ASP.NET. A request is a third thing an app is made from (`origin/request.cs`).

**For the architect:** the five points in `codeanalyzer/v3/report.md` and those in `v3/result.md` are open.

**Next:** the codeanalyzer again, then security. Run 2 has not been started. The builder has nothing new to build.

**The gate:** `./dev.sh full` on `8fd7c8844` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7390 | 70: 68 stubs of run 2, `AListOfAddresses_TakesOneFromAVariable` (waits for files to be served), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (581 pass, 1 skipped, 16 stale: run 2's, not built yet) |
