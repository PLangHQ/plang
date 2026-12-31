# security v12: db-stage1 run 7's end

**Verdict: PASS.** Code judged: `2ee40b872`. Next: tester, as the brief has it.

## What was asked

| Asked | Answer |
|---|---|
| 10, the cache key | Fixed. The key has the parts of the data source, each framed with its length. `DataSourceStackTests` 40 of 40. No new way found (the cached call is known, Ingi's) |
| Number 2, `Part`'s error | By reading: the key is that error, nothing is kept under half a key |
| A link put at a user's file or folder while it is open | Run: the write and the read stop with `DatabaseLinked`; the other user's rows are untouched |
| A file with triggers, views or marks of its own | By reading: a reopen makes its connections as a first open does (same `Shut`, same lists), and asks again what setup has run |
| 11, no write is lost | Fixed for one program. `DatabaseMovedTests` 27 of 27. For two programs see 14 |

## 14, low: two programs on one folder, and the file replaced alone

The old connection's journal is emptied so it isn't read into the new file (`connection/list/this.cs`, `Close`). The journal
is shared by name. Run with a second process: it opens the new file and inserts `other`; plang then finds the move and
inserts `plang`. Both are answered as done, and both read `backup,plang`. With the `Checkpoint` call taken out (mutation,
reverted): `backup,other,plang`. Taking it out isn't the fix, since the old journal is then read into the new file in one
program.

Choice for the architect (mine first): say that a database file is replaced with its programs stopped, as for `cp`.

## Seen, no finding

- A read doesn't ask (decided), so a deleted user's rows are answered until a write comes.
- A half-read select in one run doesn't hold up another run that found the file gone: its rows are drained (run, 18 ms).

semgrep is not installed, so it was not run. I did not run the full C# sweep or `plang --test`; the coder's gate is on
`4d094ad1b`, with only `.bot/` after it (21 reds, the stubs and one older).
