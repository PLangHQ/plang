# The review of v8 (codeanalyzer v7, fail, on `e43450d3e`)

1. A failed step's error is lost when an event after it redirects or returns out: 200, empty, nothing on the `error` channel (`event/on/after.cs`).
2. Two parts of a request that can't be read: the first one's error answers 500, since only the last refusal was kept.

v6's four findings are closed. For the architect: the decisions row on run 2's bytes isn't written yet.
