# webserver, coder

**Version:** v2, stage 1 (`architect/plan/brief-stage-1.md`): words and doubts, and the codeanalyzer's round 1 fixed. No server is built.

**What this is.** Plang is to answer on the web. Before a server is built, this stage gives the builder the actions to choose from, and tries seven things the plan takes for granted.

**What was done**

- Three modules, `webserver`, `route` and `response`, eight actions with options and teaching; each answers `NotBuiltYet`, 501 (`PLang/app/module/`, `os/system/modules/`).
- `/system/webserver/RequireSignature.goal`, which an event calls.
- The seven doubts, run: `v1/result.md`. Two needed a change: a called goal is read again when its file has changed (`goal/list/this.cs`, `Find`), and a route's address has a type of its own (`route.address`).
- The plan and its index are in `test/plan/webserver/`.
- The surface golden is re-pinned with the new modules' actions and types, which the brief orders (decision 69, stage 1). Nothing on the core's own classes moved. The decider's golden is re-pinned with the three module names and `webserver`.

**Settled here, to be said no to if wrong**

- `Port` has no default yet.
- `route.remove` takes no method: it removes the address whatever its method.
- `response.set` is one action, as in the brief. `Expires` belongs to the cookie alone, so `response.status`, `.header` and `.cookie` would be a cleaner shape.
- `delete cookie` isn't in the plan, so it isn't made.
- `OptionStopsTests` passes over an action that answers `NotBuiltYet`; its options come under it by themselves when it is built.

**For the architect**

1. `%!user.identity%` has to be a member of the actor, read only (doubt 4). Is that within decision 68? And should `set %Identity%` be refused?
2. SIGTERM kills plang at once (doubt 6). Taking it as Ctrl+C is belongs in stage 2 or 7.
3. Every goal call now costs one stat: its lookup is 9.3 KB and 23 µs, and was 2.2 KB and 4 µs.
4. An address can't come from a variable (doubt 5).

**After the review (v2, `v2/result.md`)**

- A held goal whose `.pr` is gone is let go, so a goal moved to another file, or the os's behind an app's removed copy, is found. Before: `GoalNotBuilt` until restart.
- `route.static` holds addresses as `route.add` does: `"/img/%id%/**"` is kept as written. Before: `VariableNotFound`.
- One goal call's cost measured with and without the load.

**Next:** the codeanalyzer, round 2.

**Example**

```csharp
// a route's address is a name: %id% in it is the request's, so the step looks for no variable
[PlangType("route.address")]
public sealed class @this : item.@this, ICreate<@this>, IName
```

**The gate:** `./dev.sh full` on `f6bdc7f1e` (what follows it is only this table).

| Suite | Total | Red |
|---|---|---|
| Modules | 7239 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red in the baseline too |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 986, 207, 1680 | 0 |
| plang --test | 567 | 0 (566 pass, 1 skipped, 0 stale) |
