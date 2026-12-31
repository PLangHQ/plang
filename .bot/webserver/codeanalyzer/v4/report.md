# webserver stage 2, run 1, round 2: review

**Verdict: FAIL. Next: coder.** Two small fixes, both brought in by this round. The builder has nothing to fix.

Judged `d984eb0b1` (code `8fd7c8844`), diff from `cb3df2a4b`. All 11 findings of v3 are answered.

## Must fix

### 1. `ParameterUnnamed` now prints the variable's value (patterns: the value answers; one door)

`PLang/app/module/goal/call.cs:66`, reached through `goal/step/action/this.Callee.cs` (`Start(goal, caller, context)`)

An event bound with `Action=goal.call(Name="Check", Parameter=%x%)`, where `%x%` holds `made-up-value`:

- with the old form (rows handed on): `write each argument …: [{<the name before =>: %x%}]: %x% alone is one value …`
- now: `… [{<the name before =>: made-up-value}]: made-up-value alone is one value …`

The composed call has no rows any more, so `__action?["Parameter"]` is null and the text falls back to
`value.ToString()`. The developer is told to write the value as the argument, and whatever the variable holds goes to
the error channel. A secret is still masked (`sensitive.ToString` is the mask). Routes and `on start` go the same way.

**Fix.** The fallback takes what was written: `?? Parameter?.Peek().ToString()`. Tried: it says `%x%` again and still
refuses. It needs a test through an event (the one test of `ParameterUnnamed` is a direct call).

### 2. Every sub app and request app now pays for the root's class table

`PLang/app/type/list/Code.cs:21`

`new(-1, 512)` is on every `Code`, and each app's type list makes its own (`type/list/this.cs:42`). A layer's `Code`
reads no class until it loads one. Measured by removing the pre-sizing and running the birth bench again:

| KB | with `(-1, 512)` | without |
|---|---|---|
| sub birth | 39 | 35 |
| root birth | 2,068 | 2,091 |

So it saves 23 KB where the scan fills it, and costs 4 KB (band ±2) in every sub app and request app.

**Fix.** Pre-size only the `Code` the scan fills (the `@this()` constructor's). The other keeps the default.

## Bench

planghost (i5-11300H, 8 cpus), load 2.46. The parent's row `a53873144` is also the lowest on this machine.

| | parent | v3 | now | band |
|---|---|---|---|---|
| sub birth, KB | 35 | 35 | **39** | ±2 (finding 2) |
| root birth, KB | 2,040 | 2,091 | **2,068** | ±25 |
| sub request, KB each | 194 | 180 | 183 | ±3 |
| root request, KB each | 3,126 | 3,194 | **3,162** | ±3 |

Held memory is flat (sub 2.0, 2.1, 2.1; root 2.0, 2.0, 2.0). No rests: this round doesn't touch what a request app
holds. The build and the sweep weren't measured.

The root growth has most of a reason now: the coder measured about 20 KB as four new item types. About 8 KB of the root
birth is left (inside its band), and the root request carries the birth. **Architect:** put that in the branch's
decisions, or say it isn't enough.

## v3's findings

| # | State |
|---|---|
| 1 `on start` parameters | fixed; `OnStart_IsGivenWhatTheStepReads` and `_RunsAsTheActorTheStepNames` are red on the old code |
| 2 U+FFFE | fixed, a 400 |
| 3 `%!user.path%` as json | fixed; also probed in a set, a dict, a template, `file.save`, `.text`, `.url` |
| 4 `stop` in `on start` | fixed, `WebserverStopped` |
| 5 channel in the core | moved to the module; the layout test now also allows `app.module.<name>.channel` |
| 6 bench | above |
| 7 `request.App` | gone. `MakesAnApp` measures allocations instead; with an app made before the 401 its 8 tests go red |
| 8 `error.IsThrown` | fixed; a thrown 409 stays 409 through a sub goal, a re-throw, a parallel call and retries |
| 9 to 11 | fixed |

## For the architect

1. **`on start call X in parallel`** answers success although the setup fails, and the port opens without waiting for it.
   The plan says a failure of `on start` is the step's. It was so in round 1 too and I missed it. I'd refuse `in
   parallel` there.
2. **Two new internal members:** `action.Start(goal, caller, context)` and `error.IsThrown`. Neither type is on the
   locked list as I read it, and neither is among decision 68's four.
3. **Still open from v3:** `app.Settle` and `origin.server` as core additions; route parameters read per request;
   `.query` in no run's brief; a page that starts a server.
4. **Backlog:** a `before` event on `goal.call` sees the whole goal as `%!data.name%` for a held call (an event's, a
   route's). The old form of this round does the same.

## Passes

- **OBP and smells** on the changed code: no new hit. A number in an address as its own segment is the right shape.
- **Builder:** `onstartisgiven.test.pr` says what its steps say; no teaching changed.
- **Gate:** not run again. The coder's on `8fd7c8844`: Modules 70 red (68 run-2 stubs, one waiting for files, one old),
  other suites 0, plang 581 pass, 16 stale, 1 skipped. After it only reports and a comment in `start.goal`.
