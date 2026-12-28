# tester summary — last-answer

**Version:** v2. **Verdict:** PASS.

**What this is.** `%!data%` is the last data given to the goal you're in.

**Done.** v1: the architect's three checks before the gate (found one false green, since fixed). v2: the whole gate on
2f8a7c529 against the parent, and the plang suite live. Details in `v2/result.md`.

**Open.** Nothing for the coder.

**Example** — the v1 fix now in `DataBuildTests.cs`:
`await Assert.That(_requests[1]).Contains("written in the step");`
