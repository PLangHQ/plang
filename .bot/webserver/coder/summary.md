# webserver, coder

**Version:** v10, the answer to the codeanalyzer's third review of stage 2, run 2. The whole run is v6 to v10.

**What this is.** Plang answers on the web. Run 1 opened the port and let a goal answer an address. Run 2 adds what a visitor sends, how much and for how long, the answer's status, headers, cookies and redirect, what a visitor is told of an error, and goals that run before and after a request.

```plang
Configure
- add route "/admin/user", call ShowUser
- before request to /admin/**, call Guard

Guard
- redirect to "/login"
```

`ShowUser` never starts, and the visitor gets a 302 with nothing in it.

**What the reviewer flagged, and what changed.** The details are in `v10/result.md`; the earlier reviews' are in `v8/result.md` and `v9/result.md`.

- **A body in utf-7 made a request skip what runs after it, and nobody was told.** Reading a body now always answers: what doesn't read is the visitor's 400, and anything else that goes wrong is a 500 with its number, on the `error` channel (`type/request/this.Data.cs`).
- **One arm of that catch had no test.** Each arm has a case that goes red without it.

```csharp
// after the catches of what a visitor can get wrong
catch (System.Exception ex) when (ex is not (System.OutOfMemoryException or System.StackOverflowException))
{
    return context.Error(global::app.error.@this.FromException(ex));
}
```

**How it is built.**

- `PLang/app/module/webserver/type/request/`: one request, from what came in to its answer's end. `this.cs` runs it and holds its time; `this.Data.cs` reads what was sent, when it is first asked for; `body/` counts the bytes as they come and as they unpack; `pattern/` is what an event is bound to.
- `type/path/this.cs`: the one place an address is settled, a visitor's and a pattern's.
- `type/answer/this.cs`: the one place an answer's head and bytes go through. The head goes with the first write, and is refused after it.
- `PLang/app/module/response/`: `set`, `cookie` and `redirect`, three steps over that one place.
- `setting/request/this.cs`: what a request may send and take, 16 kb and 30 seconds when nothing is set (F13).
- `code/Kestrel.cs` is still the only file that knows ASP.NET.
- `PLang/app/module/ui/code/Fluid.cs`: a rendered page is a text of its template's kind, so it goes out as html.

**The gate:** `./dev.sh full` on `9f97602dd` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7460 | 2: `AListOfAddresses_TakesOneFromAVariable` (waits for stage 4), `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1326, 714, 990, 207, 1681 | 0 |
| plang --test | 599 | 0 (598 pass, 1 skipped) |

`ATimeoutsDeadline_IsTakenOff_AfterTheSleepItWasFor` was green.

**For the architect**

- The row for the decisions on run 2's bytes (`v8/result.md`, 4).
- `return … 2 levels up` in an event after a step now leaves the goal the step is in; in an event before one it is still dropped (`v8/result.md`, 1). An error it returns past is told on the `error` channel, never handled.
- In the backlog: a `[Default]` in a setting inside a setting is never given, and `on.cancel` with a step after it cancels nothing.

**Next:** the codeanalyzer, with the bench's request and birth, then security. The builder has nothing to build: no step, action or teaching changed.
