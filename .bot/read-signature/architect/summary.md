# read-signature — the architect's log

The plan is `plan/start.md`.

**Done, 2026-12-28.** No decision replaces another. What was left goes to `own-names`: the other names a sender's property can answer for, and a `!` property written on a file nothing has used.

| # | Decision | Who |
|---|---|---|
| 1 | Asking who signed a file right after reading it opens the file, so it always answers | Ingi, 2026-12-28: "Yes" |
| 2 | The reference answers, from the content it has decoded; nothing is bound by asking, and `data.Signature` stays as it is in C#, since what is sent, cached and resumed reads it | the architect, 2026-12-28 |
| 3 | Never through the value's history: a changed value names nobody | the architect, 2026-12-28 |
| 4 | `!signature` is never answered by a value's properties: they come from whoever sent it, so Bob could sign a value that says Anna did. `set %x!signature% = …` is refused. Other names stay as they are, since `terminal` keeps a program's error in a property `Error`. Older than the branch, found by reading after security's note | the architect, 2026-12-28 |
