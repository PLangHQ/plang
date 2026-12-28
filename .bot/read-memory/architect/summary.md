# read-memory: the log

The plan is `plan/start.md`. Found by the tester on `json-append`, 2026-12-28, and older than that branch.

| # | Decision | From |
|---|---|---|
| 1 | A branch of its own, after `allow-list` and before `kept-values` | Ingi, 2026-12-28: "Yes, you can put them there" |
| 2 | The cause: the parsed value holds, through its history, the content whose table holds it, for as long as the context lives | the codeanalyzer, run; read by the architect |
| 3 | The locked core gets nothing. The coder picks the cut | the architect, 2026-12-28 |

## Open

- Where it's built: on planghost, with coder and codeanalyzer, or here. Asked, Ingi's to say.
