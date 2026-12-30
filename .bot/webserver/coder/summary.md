# webserver, coder

**Version:** v3, stage 2, run 1 (`architect/plan/brief-stage-2.md`): a server that starts, answers a GET by running a goal, and stops.

**What this is.** Plang can now answer on the web. `start webserver` opens a port, `add route` says which goal answers an address, and what the goal writes out is the answer. Run 2 adds what a visitor sends, events around a request, limits, and an answer's own status and cookies.

**What was done**

- **The server:** `PLang/app/module/webserver/` and `module/route/`. Only `webserver/code/Kestrel.cs` knows ASP.NET. The answer's channel is `app/channel/type/request/this.cs`.
- **In the core, by decision 68, with the surface golden re-pinned:** a request is a third thing an app is made from (`origin/request.cs`), an actor has a read-only `identity`, and a setting a sub app hasn't got is its maker's.
- **Beside it:** a held goal asks the disk at most once a second (78), a goal that isn't built is refused (79), and SIGTERM ends a run as Ctrl+C does (91).
- **Tests:** run 1's rows have bodies, on a real port where they need one (`PLang.Tests/Modules/App/Modules/webserver/`). `OutTests` is new.
- **Cost:** a root app's birth takes 46 KB more (2,039 to 2,085 KB), none of it from ASP.NET. A sub app's is unchanged.

**Settled here, to be said no to if wrong:** the list is in `v3/result.md`. The one that matters most: an error nobody threw is a 500 to the visitor, whatever status it has in plang.

**For the architect:** five points in `v3/result.md`. Two to know first:

1. `AListOfAddresses_TakesOneFromAVariable` stays red until files are served: it wants both addresses to answer, and the brief keeps `route.static` at `NotBuiltYet`.
2. A machine that runs plang now needs the ASP.NET runtime, not only .NET's.

**Next:** the builder builds run 1's plang tests (`builder-handoff.md`); then the codeanalyzer and security. Run 2 has not been started.

**Example**

```plang
Start
- start webserver, port 8080, on start call Configure, write to %server%

Configure
- add route "/product/%id%(number)", call ShowProduct

ShowProduct
- write out "product %id%"
```

**The gate:** `./dev.sh full` on `5d6c8113a` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7379 | 70: 68 stubs of run 2, point 1 above, and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 597 | 0 (566 pass, 1 skipped, 30 stale: not built yet) |
