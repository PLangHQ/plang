# auditor: last-answer

**Version:** v1

**What this is.** `%!data%` becomes the last data given to the goal you're in: what came in first, then each answer. The build also refuses calculations nothing uses.

**What was done.** Audit beside security, in `v1/report.md`. Found by reading that callback goals shared the program's `%!data%` (a retry sent the callback's answer) and that decision 17 broke `Remove` in the build's walk; both fixed by the coder and checked. Probe in `v1/probe.cs.txt`.

**Verdict:** FAIL → coder: decision 19 isn't built; `on.event` teaching missing. Waiting for Ingi: decision 15, `[Implied]`, `before.Start`'s argument (H1 in the report). Tester still to run; codeanalyzer to read 16-18.

**Example**
`llm.query(… %!data%, OnValidateResponse=Check); on.error(RetryCount=1)`: before, request 2 held Check's answer; now it holds what request 1 held.
