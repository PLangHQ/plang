# v22: a per-user data source's events build, and fire

Nothing in codeanalyzer v40 is the builder's; its finding is v21's, fixed by the coder. It also corrects me: the
per-user hop was never skipped by `on/event.cs`, so my "second point" in v21 was wrong.

## Measured, five builds each
| Step | Result |
|---|---|
| `after insert into orders in data source users/%user.id%` | 5/5 |
| `after status in orders in data source users/%user.id% is updated` | 5/5 |
| both in Icelandic | 10/10 |
| `after insert into %table%`, `before delete from %table%` | 10/10 `%!db.table[%table%]…`, with `EventUnreached` |

No teaching changed. In two of the five `%table%` builds the writer first wrote `table["table"]`, was refused, and
got it right.

Run from words: an event on `users/%user.id%`, then an insert as user 7 and one as user 8. The goal ran for both,
which is decision 203.

## For the architect's backlog
`after insert into ordres in data source users/%user.id%` (a misspelling) is saved as `orders`, 5/5: three times after
the build refused `ordres`, twice at once. Db steps take a near name from the tables the same way, on purpose. For a
`before delete` guard it means a misspelled table is guarded under its nearest name with no word.

The first run with the keys ended `MissingLlmKey` as expected, the second saved `CheckKeys`. The scratch app is
deleted.
