# Run 5: the other actions, and a list or a form at once

Brief: `.bot/db-stage1/architect/plan/brief-run-5.md`, decisions 130 to 140.

## Patterns it follows (`Documentation/v0.2/obp-patterns.md`)

- **A type per kind.** Each action's list in `allow/` is a type; so is each way a write answers (`sqlite/write/`: an id, a new or an old one, how many rows).
- **One door.** Every write goes through one method of the database and one of the connection: a row, a form and a list.
- **The value answers.** A row is asked for its field by the path's own code; nothing asks what type it is.

## What SQLite does (seen on the one plang ships, 3.53.3, through C#)

- The first write is the statement's own table, a foreign key's come after with no trigger named, a trigger's name the trigger.
- `on conflict do update … returning id` answers the old id or the new; two rows in the way stop it.
- `json_each`'s `value` is asked about once for each place that reads it.
- An `add column` that is there already asks about nothing, and `drop column` on the marks table does name it here. A rename **to** `plang_setup` doesn't.
- `pragma temp.table_info(x)` names `temp`.
- `snowflake()` with `SQLITE_DIRECTONLY` is refused in a view, a trigger and a default when they are used.
- Foreign keys can be turned off and on by `sqlite3_db_config`.

## Parts

1. **`db/row/list`** what a step writes: its rows, which field each `@name` takes, and what is the same for all. Provider neutral. A field is a path without `!`.
2. **`allow/`** a statement carries the first thing it does beside reading. `delete` and `upsert` may update after it, when no trigger does it. A writing action's SQL that writes nothing is refused (a `select` or an `explain` would answer the count of the statement before).
3. **`sqlite/write/`** insert, upsert, update, and count (delete, execute).
4. **`connection.Run(sql, rows, write)`** prepares once, gives what is the same for every row once, then each row its own.
5. **The structure** `create`, `alter`, `drop` through one method: only in Setup, one transaction, the marks as they were, warnings written last and their failure answered.
6. **`drop`** with foreign keys off, put on again when the connection goes back whatever happened; one where that fails is closed.
7. **An `add column` that fails** is looked at in a database in memory only then, so one that works costs nothing more.
8. `snowflake()` on each connection, from the counter the database is born with.
9. Teaching, four plang goals, goldens.

Tests first where the stubs are; the new ones are written beside the code and each is seen red by breaking what it guards.
