# equal-and-empty: codeanalyzer

**Version:** v1.

**What this is:** the one review of the whole branch: `\%` is a plain `%`; `is empty` and `equals` are the value's own answers; ten assert actions became `assert.compare`.

**What was done:** read against origin/runtime2 at d52dc4bf2, probed and mutated (reverted), benched parent and tip. **PASS**, nine non-blocking findings in `v1/report.md`. `Tools/Bench/record.md` updated. Next: the architect rules the findings; then tester.

**Example of finding 1:** `assert` evaluates `await @operator.Evaluate(left, right, context)` bare, while `if` wraps the same call in a catch that answers `EvaluationError`.
