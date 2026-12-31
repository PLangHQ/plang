# v45: Cover reads what is written inside a path

From `codeanalyzer/v40/report.md`, at ab11341aa.

Pattern: one door. The parser and the hops say which variables are written in a path; `Cover` asks them, on both sides.

1. Tests, seen red first: whole builds from words that hold the variable, for both rows of the report, and the answers that must still be refused.
2. `Cover`: each variable of the step and of the answer, with those written inside its path (a hop's `Inside`, and what the parser finds in its text).
3. The `%variable%` row of `Documentation/v0.2/build-checks.md`.
