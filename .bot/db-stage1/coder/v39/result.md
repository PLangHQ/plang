# v39: what SQLite's preupdate hook does

Test: `PreupdateTests` (47 cases, green) with its connection `Told`, both in `PLang.Tests/Modules/App/Modules/db/`, commit c383938e9. SQLite 3.53.3, built with
`ENABLE_PREUPDATE_HOOK`. No production code, no full run (as the task said). The connection is a raw one, not plang's: extended codes, foreign
keys on, an authorizer that says yes, and WAL with `synchronous=normal` where it's on disk.

**Two rows don't hold: `delete` with no `where` (as expected), and the values.**

| What | Holds | What it showed |
|---|---|---|
| a row that goes with another | yes | `on delete cascade`, `on delete set null` and `on update cascade` are all told of, with how deep: 0 for the statement's own rows, 1 for the order, 2 for its line |
| `delete from t` with no `where`, prepared before the hook | **no** | told of nothing, and the table is emptied; the same for a table `without rowid`. Prepared while the hook is set, it tells of each row, also after the hook has been off and on again. With `where true` or `returning`, and for every insert, update, upsert and replace tried, a statement prepared before the hook tells |
| values: a computed column that is stored | yes | the select's value, before and after |
| values: a computed column that is **not** stored | **no** | no value at all, neither before nor after: SQLite answers 25 (out of range). The columns behind it keep their place |
| values: a `real` with a whole number in it | **in part** | right in an update and a delete, before and after. In an **insert** the new value is the integer 5, where a select gives 5.0 |
| values: a column added later with a default | **in part** | the default is there for a row from before, text and whole number. A `real` with a whole-number default is the integer 5 in `old`, until the row is written again |
| values: the table's own number; a text given to a whole-number column | yes | also when the id changes (one update, not a delete and an insert). `'7'` is 7, `'abc'` stays text, as the database keeps it |
| a statement that fails on its third row | yes | two rows are told, then the code (2067). The code isn't enough: `insert or fail` ends with the same one and **keeps** its two rows. Outside a transaction the commit hook tells them apart (asked: kept; not asked: undone); inside one, `sqlite3_changes` (2 or 0). A foreign key that fails at the end (787) has told of every row |
| a commit hook that says no | yes | nothing is saved, the statement ends with **531** (`SQLITE_CONSTRAINT_COMMITHOOK`), the connection is out of the transaction and works after. The same in memory and in a WAL file. With `returning` the rows come first and 531 at the end. An update that finds no row asks the hook too |
| both hooks at once | yes | both are told. The update hook hears of less: not of the row `insert or replace` takes away, nor of a table `without rowid` |

## The cost

planghost, 11th Gen Intel Core i5-11300H, 8 cpus, load about 7.7 (other work on the machine), Debug build. A table of 10,000 rows and 5 columns, the middle of
20 rounds, the span of three runs. Bytes are what .NET allocates, not SQLite's own.

| | 1 row, memory | 1 row, WAL file | 10,000 rows, memory | 10,000 rows, WAL file | bytes |
|---|---|---|---|---|---|
| no hook | 1.0 to 1.1 us | 5.3 us | 1.3 to 1.4 ms | 1.5 ms | 0 |
| a hook that does nothing | 1.1 to 1.2 us | 5.3 to 5.4 us | 1.6 ms | 1.8 ms | 0 |
| a hook that reads and keeps every value, old and new | 2.1 to 2.2 us | 6.8 to 7.1 us | 10.9 to 11.6 ms | 13.6 to 15.2 ms | 504 a row, 5.0 MB for 10,000 |

So being told costs about 0.03 us a row, and reading and keeping about 1 us and 504 bytes a row with 5 columns. These are plain .NET values; plang's own
will cost more. All rows of a statement are held until it ends.

## What it means for the design (nothing of it built)

1. **`delete` with no `where`:** kept statements from before the first event must be prepared again once the hook is set, or the hook be set before
   anything is prepared. A `delete` prepared with the hook works without it too, so one kept statement is enough. It then goes row by row, which I
   haven't measured.
2. **`real`:** the wrong part is always an integer in a `real` column. plang can make it a decimal by the column's type.
3. **A computed column that isn't stored** is the question. It's what SQLite makes when nobody writes `stored`, and the only kind `alter table … add column` can
   add. The hook can't give it, and the plan's E14 asks for its value in both. The ways I see:
   - **the event's row doesn't have it**, and a step that reads `%!old.total%` is stopped with a message naming the column (say `stored`). My choice: small, and it says so;
   - an event on a table with such a column is refused when it's bound;
   - the temporary trigger, the plan's way back. I haven't tested whether it gives the value.

Not shown here, since the table didn't ask: rows changed by a trigger in somebody else's file (E19).
