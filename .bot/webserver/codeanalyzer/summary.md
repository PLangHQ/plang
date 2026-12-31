# codeanalyzer: webserver

**Version:** v11. **Verdict: PASS. Next: tester.** Judged 036c9c614.

**What this is:** stage 4 of webserver, files: `route.static`, one place that sends a file (static route and
`write out file`), events on a file's address, and what stage 2 left.

**Done:** v10 failed it (a `:` in a name served a goal; the request's time not given back; two kinds of file in one
type; a file made ready in two places). fa6d3453f closes all four. Bench flat against the runtime2 merge.

**Example of the pattern:** `type/route/static/file` overrides what differs (`IsTimed`, `IsWhole`, `Allowed`, `Head`,
`Has`, `Fits`); `request.Send(file, context)` takes no flag.

**Left (small, next stage's coder):** `answer.Cut` aborts an answer already ended; `request` has two `Send`s.
Details in `v11/report.md`.
