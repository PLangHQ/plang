# webserver, stage 2, run 1, round 2

The code is `8fd7c8844`.

## What changed, by the review's numbers

| # | What | Where |
|---|---|---|
| 1 | A goal call that a step holds is run in one place, `action.Start(goal, caller, context)`: parameters are read in `caller`, the goal runs in `context`. The event, the route and the server's `on start` each had a copy; all three are gone, and `goal.call.Bind` is private again. | `goal/step/action/this.Callee.cs` |
| 2 | An address with U+FFFE is a 400. | `type/path/this.cs` |
| 3 | `write out %!user.path%` is `text/plain`, `/p/x`. | the same |
| 4 | A server that its `on start` goal stops never opens; the step answers `WebserverStopped`, 409. | `type/webserver/this.cs` |
| 5 | The answer's channel is `module/webserver/channel/`. | moved |
| 6 | See "What a birth costs". | `type/list/Code.cs` |
| 7 | `request.App` is gone. The tests read the answer. | `type/request/this.cs` |
| 8 | `error.IsThrown`, set by `throw` on the error it makes. | `error/this.cs` |
| 9 | A route takes and holds the method and `unsigned` as plang's values. | `type/route/`, `route/add.cs` |
| 10 | `Make`, `_address`, `_goal`, `file`, `Configure(context)`. | |
| 11 | A number in an address is its own segment, `segment/value/number`, which refuses what no other kind holds. | |

**The cause of 1** was one step further in than the review had it. The composed call checked that the step's rows could be read before it used the parameters it had been given, and it checked in the server's app. So they are now given to it with no rows beside them.

## What a birth costs

Release, `DOTNET_TieredPGO=0`, planghost (i5-11300H, 8 cpus), under a load of about 45 to 55. Bytes repeat within a few KB; the times say nothing under that load.

| KB | Parent (`daa6c732f`) | As reviewed | Now |
|---|---|---|---|
| root birth | 2,040 | 2,094 | **2,066** |
| root request | 3,192 (200 requests) | 3,231 (500) | **3,173** (500) |

- **Four new item types, 20 KB:** `webserver.path` and the server's three classes of settings, about 5 KB each, which a root reads once into its type list. Measured by copying them onto the parent. They stay: they are what a goal reads and sets.
- **The type list's class table, about 28 KB, gone.** It started empty and doubled as it filled, copying every entry each time, and the new classes pushed it over one more doubling. It now starts with room for 512.
- **About 6 KB is left with no single cause found.** `webserver` itself is one more item type and would be most of it; I did not measure that one alone.
- **The request** makes a root app each time, so what grew there was the birth inside it. It is now below the parent, though the two were measured over different numbers of requests, and a longer run gives a lower number. These are not rows for `record.md`: that is the review's to run.

## Tests

- **Plang, new:** `test/plan/webserver/module/webserver/start/OnStartIsGiven`, with its line in `start.goal`. Built by the builder in a throwaway app at the same path, because `test/.data` can't build here, and copied unedited. The `.pr` says what the steps say. Red on the old code (`Variable %page% is not set`), green now.
- The first run with the keys went as the instructions say: `MissingLlmKey`, then a saved build. The second command also needed `--app.setting.create=true`; without it the answer is `NoAppFound`.
- **C#, new:** what `on start` is given, doesn't see, and refuses; the actor it names; a server its setup stops; a page that stops its own server; a route for a stopped server; a server named by its host; U+FFFE; the path as text; an error thrown on again is still a 500.
- `StartStopTests` was run on the old code too. Three were red there, as they should be: `OnStart_IsGivenWhatTheStepReads`, `OnStart_RunsAsTheActorTheStepNames`, `AServerItsOnStartGoalStops_NeverOpens`.
- `ChannelKindLayoutTests` now also lets a module hold its own channel, at `app.module.<name>.channel`.

## To say no to if wrong

- **`IsThrown` is a new internal member on `error`.** `error` isn't on the locked list by name, and the member is internal, so I did not ask first. The review said to ask if it touched the locked core.
- **A server its own `on start` goal stops is an error at the step,** not a silent Ok: the step asked for a server and there is none.
- **An error a step throws on (`throw %!error%`) is a 500,** as it was. Only one a step makes itself speaks to the visitor.

## For the architect

The review's five points are untouched. Point 2 (a route's parameters are read at each request) now hangs on one argument: `route/goal` calls `Start(goal, context, context)`.

## The gate

`heavy ./dev.sh full` on `8fd7c8844`. After it, only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 7390 | 70 |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (581 pass, 1 skipped, 16 stale: run 2's, no `.pr` yet) |

The 70 are the same as last round's: run 2's 68 stubs, by name in `v3/result.md`, `AListOfAddresses_TakesOneFromAVariable` and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`. The surface golden did not move.

`ANumberInThePath.test.goal` leaves `number-ran.txt` beside it in the tree. It deletes it before it starts, so nothing is hidden by it; I removed the file and left the test as it is.
