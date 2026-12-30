# webserver stage 2, run 1: review

**Verdict: FAIL. Next: coder.** The builder has nothing to fix.

Judged `cb3df2a4b`, diff from `daa6c732f`. Probes were throwaway C# tests, deleted. One announced mutation on
`module/webserver/start.cs`, reverted.

The shape is mostly right: a type per kind for a route's segments (pattern 2), one `path` that the route and
`%!user.path%` both ask, and no place that asks "is this a request?". One documented behaviour doesn't work.

## Must fix

### 1. `on start call X size=%size%` fails (patterns 7, 12)

`PLang/app/module/webserver/start.cs:59-70`

A goal that does `set %mine% = "7"`, then `start webserver, …, on start call Configure size=%mine%`, answers
`Variable %mine% is not set`, and no server starts. A literal (`size="9"`) works.

- **Cause.** The composed call is given `Property = call.Property`, the step's rows as written, and it reads those.
  The `Parameter` that `Configure` sets on the seed is never read (`event/call/this.cs:71` says so: "the seed holds
  the name alone"). So `%mine%` is read in the server's app.
- **Dead code.** Lines 59-61 and 65 do nothing: with them deleted, the literal case is unchanged. `goal.call.Bind`
  was widened to `internal` for them.
- The plan shows it ("What it needs is given: `on start call ConfigureWebserver size=%size%`"). No C# or plang test
  passes a parameter.
- **Root fix.** Running a held goal call in another context is written three times (`start.cs`,
  `type/route/goal/this.cs`, `event/call/this.cs`). One member on the call, which settles the parameters where the
  step says, would replace the copies.
- **The fix must still hold:** a variable the step doesn't pass is not there in `on start`; `size=%missing%` is the
  step's error. Needs a plang test.

### 2. An address with `%EF%BF%BE` is a 500, not a 400

`type/path/this.cs`, `Decoded`: `text.Normalize()` throws `ArgumentException` on U+FFFE. Only `AppException` is
caught, so a stranger gets a 500 and writes an entry on the `error` channel. The plan says an address that can't be
made into a path is a 400. Refuse it in `Decoded`.

### 3. `write out %!user.path%` sends json

It answers `Content-Type: application/json`, body `"/p/x"` with quotes. The request channel picks json for any value
that isn't a leaf (`channel/type/request/this.cs:35`), and `webserver.path` doesn't say it is one. `IsLeaf => true`.

### 4. `stop webserver` in the `on start` goal is ignored

The step succeeds, and the server then opens and stays. `type/webserver/this.cs`, `Stop`: `_task` is still null, so
it answers Ok and does nothing. It also wraps its body in an `if` (return early).

### 5. The request's channel is in the core

`PLang/app/channel/type/request/this.cs`. The plan's table of parts puts `channel` under `app/module/webserver/`, and
`channel` is locked: a new type there needs Ingi's yes, and decision 68 has none. Move it to the module. It is also
the answer's channel, not a request.

### 6. Bench: two numbers outside their bands

planghost (i5-11300H, 8 cpus), this row against `a53873144`, which is also the lowest on this machine for both:

| | before | now | band |
|---|---|---|---|
| root birth, KB | 2,040 | 2,091 (+51) | ±25 |
| root request, KB each | 3,126 | 3,194 (+68) | ±3 |

Sub birth is unchanged (35 KB), a sub request app is down (194 → 180 KB), held memory is flat (2.0, 2.1, 2.1, and 1.9
after the rest). Build: 22.7 s clean, 7.3 s incremental. Load 2.69.

No decision explains the growth. The coder guessed at the type list for the birth and didn't name the request. Break
both down; each part goes or gets its reason.

For the plan's "Cost": a web request with no port allocates 128 KB and takes 2.2 ms (Debug build, 1,000 requests), under
the bench's sub request app.

## Smaller, same round

| # | Where | What |
|---|---|---|
| 7 | `type/request/this.cs:27,69` | `request.App` is read only by tests ("No runtime code for tests"). |
| 8 | `type/request/this.cs`, `Status` | `error.Action is { Module.Name: "error", Name: "throw" }`: the server asks an error what it is by two names. The error should answer it (pattern 12). If that needs a member on the locked core, ask. |
| 9 | `type/route/this.cs`, `route/add.cs` | The route takes and holds `string method, bool isUnsigned`; an owner doesn't take CLR primitives (pattern 8). |
| 10 | names | creative: `Configure(context server)`, `Made(answer)`, `path._server` (an address), `route/goal._from`; `var read` in `goal/list` `Decode`, which item 5 of the brief asked to rename. |
| 11 | `type/route/segment/value` | `IsEndless` is a stray helper about a number. |

## Not tested

- The guard that stops `stop webserver` in a page's own goal from waiting for itself (`Stop`, `Here(asker)`): no test
  names it.
- A running server named by its host (`to "localhost:8080"`): it works (probed), but no test has it.
- `WebserverStopped`.

## For the architect

1. **Core additions beyond the four:** `app.Settle` went from `private` to `internal`; and there is a fourth origin
   kind, `origin.server`, where 68 approved a third (`request`). Both look needed. Yes or no?
2. **A route's parameters are read at each request** (the coder's choice). So a table of routes,
   `add route %page.url%, call /page/Show id=%page.id%` in a `foreach`, registers fine and answers 500 to every
   visitor. Read at the request, or at the step?
3. **`%!user.path.query%` isn't there** (`/q?page=2` → 500). The plan shows it, and neither run's brief lists it.
4. **A page that starts a server** never finishes its request, so `stop` waits the whole `stop.wait` (31 s probed).
5. **Older, in a file the run touched:** `app.WireConsoleChannels` is a one-line middleman. `app`'s members are locked,
   so it is left.

## Passes

- **Shape smells:** yes: creative name (10), opened box (9), stray helper (11). No: glued name, naked collection,
  middleman (`origin/server` forwards because the interface asks for it), cross-file lock, stored twice, split
  lifecycle, flat copy, raw hand-off, broken seal, clr leak, late stamp, envelope, fork, eager placement, second
  answer, verb+noun.
- **The brief's questions.** The request origin overrides only what differs (user, identity, cache, channels), and
  nothing asks "is this a request". A server's end cuts its requests' apps and a server started under them. Nothing
  but `path` reads the address as it came in.
- **Probed and fine:** bad `port`, `host`, `certificate`, `size`, `timeout` and `%missing%` options stop the step;
  a taken port is `PortTaken`; number values refuse `1,5`, `0x10`, `NaN`.
- **The 14 `.pr` files:** each step's actions say what its words say.
- **Read:** the new files, `origin/`, `actor/this.cs`, `actor/setting`, `goal/list`, `goal/call`, `app/this.cs` whole.
  Only the changed hunks of `type/item/list`, `type/item/signature`, `module/code` and `event/on`. `Tools/ObpScan` not
  run.
- **Gate:** not run again. The builder's on `e149d8559`: Modules 70 red (68 run-2 stubs, one waiting for files, one
  old), other suites 0, plang 580 pass, 16 stale, 1 skipped.
