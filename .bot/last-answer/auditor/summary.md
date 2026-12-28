# auditor: last-answer

**Version:** v2

**What this is.** `%!data%` becomes the last data given to the goal you're in; an event's goal reads an action's options as it asks for them; the build refuses a calculation nothing uses.

**What was done.** v1 (FAIL) found callback goals sharing the program's `%!data%`, fixed and checked then. v2 is a second verdict on 67aaeae0b, by reading only: no builds or test runs. v1's two points are built. Full report: `v2/report.md`.

**Verdict:** PASS → docs. The stale assertion (B1) was closed by e6198dc42; B2 (a listed `variable.set` isn't asked about) is intended, decision 32. Still to run: the tester's gate and the codeanalyzer's bench.

**Example**
`var kept = _keeps && _listed.All(l => l.Name != "variable.set") ? … : [];`
Only a set the decider didn't list is asked about.
