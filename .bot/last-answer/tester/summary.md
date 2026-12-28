# tester summary — last-answer

**Version:** v1. **Verdict:** FAIL (one false green).

**What this is.** `%!data%` is the last data given to the goal you're in. The architect asked for three checks ahead of
the whole gate.

**Done.** plang suite 419/420 (1 skipped); rows 35-39 and the branch's guards removed one by one; row 25 run for real.
Details in `v1/result.md`.

**Open.** The assert test is a false green (fix given). Plang tests leave files behind. The whole gate waits for Ingi's
three answers.

**Example** — the fix:
`await Assert.That(_requests[1]).Contains("written in the step");`
