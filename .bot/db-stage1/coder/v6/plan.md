# Run 2 of stage 1: SQLite gives rows, fast (`architect/plan/brief-run-2.md`)

Baseline: `../baseline-failures.txt` and `../v5/gate-tests.md` (146 red in C#: 145 stubs, one older; plang 0 fail). Nothing
but `.bot/` has changed since.

Patterns: one door (`Take`, `Run`); a type per kind, decided at birth (`Held`, and one that is filled as it's asked); the
first asker loads it; a birth fact (a connection's holder); whoever numbers it finds it (a kept statement knows its columns).

## The shape

```
module/db/code/sqlite/
  this.cs                  the database: in memory, or in the file at a place
  connection/this.cs       what Take hands out: one holder's, dead once disposed
  connection/handle/       SQLite's open connection: its settings, the list in force, what may stop a statement
  connection/list/         the pool: the handles nobody holds
  statement/this.cs        one prepared statement: its SQL, its list, its columns, its parameters
  statement/list/          the ones a connection keeps
  statement/answer/        a statement's rows, while they are read
```

1. **One holder.** `Take` makes a `connection` each time, over a handle from the pool. The handle knows its holder, and
   everything it does is asked by a holder under the handle's own lock. Disposed, it's nobody's.
2. **A file.** `new database(place, context)`: each connection opens it without leave to make it; `Make()` makes it, so a
   read can't. The three files beside it are asked about, and all four looked at right before SQLite opens them.
3. **The bench's part `db`,** recorded on run 1's code before anything else is changed.
4. **Values.** `Run(sql, value, allow, context)`: `value` is a dict, bound by name. The declared type says what comes back.
5. **Kept statements,** by SQL and list. A list is a record, so two are the same when all that is in them is. When one is
   wanted again while its last answer is open, that answer is asked for one more row: a select that finds one row by its id
   is then done, and is used again.
6. **`Held` that is filled as it's asked:** a subclass of `Held`, over a plain `IEnumerator<object?>`. `list` reads its rows
   through `Held` only. The rows' errors are the enumerator's to throw, every time they're asked for.
7. **Shared names and places:** `dict`'s constructor (102). A csv is parsed straight into its rows.
8. **Stopping:** SQLite's progress handler looks at the token of the context that runs it. Tried against `interrupt`.
9. **One writer:** a database has one place to write, waited for with `await`. Another program's lock is tried again after a
   short wait, and gives `DatabaseBusy` in the end.
10. **Measured again,** and `where` on 20,000 rows.

## Tests

`SqlConnectionTests` (1, 2, 8, 9), `SqlStatementTests` (4, 5, 19e), `SqlRowsTests` (6, 7, 19f), the tester's two gaps in
`SqlAllowListTests`. The stubs stay as they are.

## Risks

- Two locks: the rows' (two that ask at once) and the handle's (one statement at a time). The rows' is always taken first,
  and a handle never asks for a row's.
- A database in memory has no snapshot for readers, as a file in WAL has. To be tried: what a writer on another connection
  meets while an answer is open.
