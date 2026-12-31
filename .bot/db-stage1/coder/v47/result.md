# v47: what was changed

## 23: `insert or replace` and a `before update`

| With a `before update` on the table, or on any column | Is |
|---|---|
| `insert or replace`, `replace into`, `update or replace`, and an insert into a table declared `on conflict replace`, where a row is in the way | stopped, `UpdateGuarded`, nothing saved, and the error says insert or update |
| the same with a new row | goes through |
| a `delete` | goes through |
| a table whose key to itself cascades: a replace of a row, with rows under it or none | stopped |
| the same table: a new row, and a delete that takes the rows under it | goes through |
| rows that go by a foreign key, or are changed by one, since a row of another table was replaced | go through; the event runs for the changed ones |
| a file's own trigger that replaces a row | stopped |
| a file's own trigger that deletes one | goes through |

**How the two are told apart** (`code/sqlite/hook/this.cs`, `IsReplaced`): SQLite says how far in a row goes (`sqlite3_preupdate_depth`).
At the statement's own level only a delete takes a row out for good, so in any other statement the row makes room. Further in it is a foreign key, which
never replaces, or a trigger.

**It is stopped each time,** also when the `before update` has run for the step (`update or replace`): it ran for another row.

**One case stops too much:** a file's own trigger that both deletes rows of the table and writes rows in it. SQLite doesn't say which of the two a row went
by, so it is stopped. An app can't make a trigger, so it takes a file somebody else made.

## 24: `rowid`

`rowid`, `_rowid_` and `oid` are the column that is the table's number (`statement.Touch`). The database says which that is (`schema.column.IsRowid`), so it
holds for a file with another name for it than `id`. A `.pr` says it too: `"update": ["id"]`, where it said nothing.

## 25: not fixed

It is more than a few lines. The rows are kept as C# strings, and there both texts are the same. The bytes would have to be compared as SQLite tells of the
row, and the answer kept for each column beside the row, since an event on a column asks later. A shorter way, to count a text with U+FFFD in it as changed,
would start events for texts nobody changed. It takes a text that is no UTF-8 before and after, and only an `after update` is missed.

## Also

- `origin/runtime2` had nothing new to take in.
- **For docs:** the new key `UpdateGuarded`, beside `DeleteGuarded`.
- With no event on the table a step costs what it did: nothing of this is asked. A step that inserts into or updates a table with only a `before update` on it
  is now told of its rows, which it wasn't.
- A build asks SQLite one question more for each table. Not measured.

New names: `Guard` on the hook's table (for `IsGuarded`), `IsReplaced` on the hook, `IsRun` on the step's events (split from `IsBefore`), `IsRowid` on a
column's schema, all in the module db. No locked surface is touched. Smells checked on the diff: fork, second answer, stored twice, stray helper, creative
name. No hit.

Tests in `EventTests`: 14 cases are new. Ten were red before the fix; the other four hold what must go through.
