# read-signature — the architect's log

The plan is `plan/start.md`.

| # | Decision | Who |
|---|---|---|
| 1 | Asking who signed a file right after reading it opens the file, so it always answers | Ingi, 2026-12-28: "Yes" |
| 2 | The reference answers, from the content it has decoded; nothing is bound by asking, and `data.Signature` stays as it is in C#, since what is sent, cached and resumed reads it | the architect, 2026-12-28 |
| 3 | Never through the value's history: a changed value names nobody | the architect, 2026-12-28 |
