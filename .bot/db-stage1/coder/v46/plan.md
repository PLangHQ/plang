# v46: a variable inside a path the step writes is that path's

From `codeanalyzer/v41/report.md`, at 78f006871.

Pattern: one question, one answer, on the element.

1. Tests, seen red first: the two rows of the report and one with a text key, beside the right answers.
2. `Cover`: the insides of an answer's variable count only when the step doesn't write that path itself.
3. The walk moves to the variable. `Validate` reads its one error.
4. The `%variable%` row of `Documentation/v0.2/build-checks.md` says the limit.
