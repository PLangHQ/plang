# codeanalyzer: webserver

**Version:** v17. **Verdict: PASS.** Judged `1fc75ea2ef`. Nothing for the coder or the builder.

**What this is:** stage 7 of webserver, long running: the `on start` goal is taken again when it changes, the server and
each route count what they answer, and only so many requests run at once. Stages 4 and 6 passed (v13, v15). Stage 7
failed once (v16) and passes now.

**What was done:** checked v16's findings in the code, ran the plan's plang tests (46 of 46), benched birth, request and
the load test on a quiet machine. Details in `v17/report.md`.

**Open, for the architect:** root birth is 48 KB over stage 6 and no decision says so (136 covers stage 6 only).

**The pattern of the fix:** what outlives an object is owned by the thing that stays, not handed along from old to new:

```csharp
// before: before._next = this;      every route replaced was held by the one before it
// now:    Place = before.Place;     both count in one place, and the old route can go
```
