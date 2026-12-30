# webserver, builder

**Version:** v1, stage 1 (`architect/plan/brief-stage-1.md`, "Builder").

**What this is.** Plang is to answer on the web. Before the server is built, the builder has to map the plan's words to the new actions.

**What was done**

- Every step measured three times, live, before and after teaching: `v1/result.md`.
- Taught: request events (`before request …` and other ways of saying it), `set layout`, a route's `timeout`, `return status 201`, `on start call` with a port alone. Teaching and `decider.json` only; no words of the plan changed, no C#.
- Every step of the brief's table now builds 3 of 3, except `set user as developer`: there is no `%!user%` yet.
- Unsteady among the rephrasings: `only take signed requests under /admin/**` (2 of 3) and `listen …, then call Configure` (7 of 9).
- `./dev.sh full` on `d37b14926`: one red, the baseline's; plang 566 pass, 1 skipped.
- No `test/` goals added: the plan's tests (`start.goal`) are the test designer's, and most need a server.

**Example** (`os/system/modules/on/event.examples.md`)

```
before request to /account/**, require signature
→ on.event(Event=%!webserver.request["/account/**"].on.start%, When="before",
           Action=goal.call(Name="/system/webserver/RequireSignature"))
```

**For the architect** (details in `v1/result.md`)

1. No database module exists, so the plan's `LoadUser` step can't build.
2. `%!user%` steps wait for the shortcut; measure them again then.
3. `PLang/app/event/on/this.cs:153`: the refusal's fixed example made the writer build `before request` as before every step, with no error. A coder's fix.
4. Stage 2 has to answer at `%!webserver.request…on.start%`.

**After the codeanalyzer's round 1** (FAIL, on `8d4dcb7cd`): both findings were C# and the coder fixed them (`coder/v2/result.md`); nothing was the builder's, so no teaching changed. `route.static`'s `Path` is now `list<route.address>`; the coder measured the route and static route steps again, 3 of 3, and `./dev.sh full` on `f6bdc7f1e` has only the baseline's red. Not built or run again here.

**Next:** codeanalyzer round 2, then security. The builder's changes are wording and examples, no structure.
