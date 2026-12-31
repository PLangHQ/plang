# webserver, coder

**Version:** v7, stage 2, run 2, the rest of it (`architect/plan/brief-stage-2-run-2b.md`). The whole run is v6 and v7.

**What this is.** Plang answers on the web. Run 1 opened the port and let a goal answer an address. Run 2 adds what a visitor sends, how much and for how long, the answer's status, headers, cookies and redirect, what a visitor is told of an error, and goals that run before and after a request.

```plang
Configure
- add route "/admin/user", call ShowUser
- before request to /admin/**, call Guard

Guard
- redirect to "/login"
```

`ShowUser` never starts, and the visitor gets a 302 with nothing in it.

**What v7 changed.** The details are in `v7/result.md`.

- A redirect ends the request's goal, and the answer with it (103). `on.cache` and `on.error` each had a way to undo that, and are changed.
- `code` (a received html page) answers `contains` and `equals` as a text does (104).
- `%error.id%` can be read (105).
- What a header's and a cookie's name may be is one rule: `type/answer/name/this.cs`.
- A goal its time cut could answer 500 in place of 503 on a loaded machine. The gate found it.

```csharp
// response.redirect: a return out of every goal, and what cancels the event it is said in
(result.Returned, result.ReturnDepth, result.Handled) = (true, int.MaxValue, true);
```

**How it is built.**

- `PLang/app/module/webserver/type/request/`: one request, from what came in to its answer's end. `this.cs` runs it and holds its time; `this.Data.cs` reads what was sent, when it is first asked for; `body/` counts the bytes as they come and as they unpack; `pattern/` is what an event is bound to.
- `type/answer/this.cs`: the one place an answer's head and bytes go through. The head goes with the first write, and is refused after it.
- `PLang/app/module/response/`: `set`, `cookie` and `redirect`, three steps over that one place.
- `code/Kestrel.cs` is still the only file that knows ASP.NET.
- `PLang/app/type/item/setting/this.cs`: a setting that holds another gives it its own defaults (F13).
- `PLang/app/module/ui/code/Fluid.cs`: a rendered page is a text of its template's kind, so it goes out as html.

**The gate:** `./dev.sh full` on `b295ffe5f` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 7436 | 2: `AListOfAddresses_TakesOneFromAVariable` (waits for stage 4), `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1326, 714, 990, 207, 1681 | 0 |
| plang --test | 599 | 0 (597 pass, 1 skipped, 1 stale: `FromAGuard`, for the builder) |

`ATimeoutsDeadline_IsTakenOff_AfterTheSleepItWasFor` was green in both gates of v7.

**For the architect:** `on.cancel` with a step after it cancels nothing, so a guard that cancels early lets the page through (`v7/result.md`, last section; the backlog).

**Next:** the builder (`builder-handoff.md`), then the codeanalyzer with the bench, and security.
