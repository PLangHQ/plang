# webserver, coder

**Version:** v6, stage 2, run 2 (`architect/plan/brief-stage-2-run-2.md`).

**What this is.** Plang answers on the web. Run 1 opened the port and let a goal answer an address. Run 2 adds what a visitor sends, how much and for how long, the answer's status, headers, cookies and redirect, what a visitor is told of an error, and goals that run before and after a request.

```plang
Configure
- add route "/order/%id%", POST, no signature, call ShowOrder
- before request to /order/**, call Guard

ShowOrder
- set cookie "seen" to %id%, expires in 30 days
- write out "%!user.data.name%"
```

**How it is built.**

- `PLang/app/module/webserver/type/request/`: one request, from what came in to its answer's end. `this.cs` runs it and holds its time; `this.Data.cs` reads what was sent, when it is first asked for; `body/` counts the bytes as they come and as they unpack; `pattern/` is what an event is bound to.
- `type/answer/this.cs`: the one place an answer's head and bytes go through. The head goes with the first write, and is refused after it:

```csharp
if (_ended || _kind != null)
    return context.Error(new global::app.error.@this(
        "the answer's status, headers and cookies went with the first thing written out: say them before it", "AnswerStarted", 409));
```

- `PLang/app/module/response/`: `set`, `cookie` (new) and `redirect`, three steps over that one place.
- `code/Kestrel.cs` is still the only file that knows ASP.NET.
- `PLang/app/type/item/setting/this.cs`: a setting that holds another now gives it its own defaults (F13: `request.size` was empty, not 16 kB).
- `PLang/app/module/ui/code/Fluid.cs`: a rendered page is a text of its template's kind, so it goes out as html.

**What I settled myself,** and what the tests found: `v6/result.md`.

**The gate:** `./dev.sh full` on `d27b8e6e2` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7422 | 3, below |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (580 pass, 1 skipped, 17 stale: the 16 with no `.pr`, and `ANumberInThePath`, for the builder) |

- `AListOfAddresses_TakesOneFromAVariable`: waits for stage 4.
- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red in the baseline too.
- `ATimeoutsDeadline_IsTakenOff_AfterTheSleepItWasFor`: red once, in the gate. It was green in the sweep before it, in five runs alone, and in the whole Modules suite run again on the same binaries (2 red of 7422, the two above). It gives a 10 ms sleep a 200 ms deadline, which I think a loaded machine can miss; I haven't proved that, and I didn't touch the test.

**Next:** the builder (`builder-handoff.md`), then the codeanalyzer, with the bench.

**With Ingi, untouched:** where a route's own parameters are read; `origin.server` and `app.Settle` on the core.
