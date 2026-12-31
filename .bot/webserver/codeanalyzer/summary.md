# codeanalyzer: webserver

**Version:** v16. **Verdict: FAIL. Next: coder.** Judged `5878df1170`. Nothing for the builder.

**What this is:** stage 7 of webserver, long running: the `on start` goal is taken again when it changes, the server and
each route count what they answer, and only so many requests run at once. Stages 4 and 6 passed (v13, v15).

**What was done:** read the server's files, ran the plan's plang tests (46 of 46), broke rows 112, 113, 132, 134, 139
and 141 (each red, reverted), probed three suspects, benched birth and request.

**To fix** (details in `v16/report.md`):

1. `route/this.cs` `Follow`: the `_next` chain keeps every replaced route when the setup has the address.
2. `route/list/this.cs` `Get`: `["/order"]` gives the POST when the GET is the setup's.
3. `request/this.Data.cs:474`: a swallowed read-ahead error drops the bytes already read.
4. Small: percentiles over 6 minutes, allocation in `metric.Now`, `turn.list.Limit` takes `int`, the name `named`.

**Open:** the load test's `file` figure was half the coder's under a loaded machine, not settled. Root birth +48 KB.

**The pattern of the first fix:** the numbers are the address's, handed on whole, never found through the old object:

```csharp
// before: before._next = this;   // the old one keeps the new one, and so on
// after:  _number = before._number;   // both count into one holder; the old one can go
```
