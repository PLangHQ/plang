# auditor: last-answer

**Version:** v2

**What this is.** `%!data%` becomes the last data given to the goal you're in; an event's goal reads an action's options as it asks for them; the build refuses a calculation nothing uses.

**What was done.** v1 (FAIL) found callback goals sharing the program's `%!data%`, fixed and checked then. v2 is a second verdict on 67aaeae0b, by reading only: no builds or test runs. v1's two points are built. Full report: `v2/report.md`.

**Verdict:** FAIL → coder on B2 alone: a listed `variable.set` skips decision 19's question (`pick/list/this.cs:263`). A ruling that a listed set is trusted makes it a PASS. The stale assertion (B1) was closed by e6198dc42. Then the tester's gate and the codeanalyzer's bench.

**Example**
`var kept = _keeps && _listed.All(l => l.Name != "variable.set") ? … : [];`
With the set listed, `add %price% and %tax%` can be answered by setting `%price%`, unasked.
