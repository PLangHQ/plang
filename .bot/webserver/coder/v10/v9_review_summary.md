# The review of v9 (codeanalyzer v8, fail, on `165d23d67`)

1. `Content-Type: text/plain; charset=utf-7` throws what `Read` doesn't catch (`type/request/this.Data.cs`). The kept read faults, `End` throws, and `after request` and the `error` channel are skipped.
2. No test holds the `AppException` arm of the same catch, nor its cause in `list`.

v7's two findings are closed. For the architect: the decisions row on run 2's bytes isn't written yet.
