# db-stage1, run 5: for the builder

Seven more actions in `db`, and `Row` and `Field` in three. The teaching is in `os/system/modules/db/`.

| Action | Said as | Must hold in the .pr |
|---|---|---|
| `db.update(Sql, Value?, Row?, Field?, Optional)` | `update users, set name=%name% where id=%id%`; `update users with %form% where id=%id%, name=fullName` | the step's `where`, whole; `Optional=true` only for "it is fine if no row changes" |
| `db.delete(Sql, Value?)` | `delete from users where id in %ids%` | the step's `where`, whole; a list is read with `json_each(@ids)` |
| `db.upsert(Sql, Value?, Row?, Field?)` | `insert or update users, email=%email%, name=%name%, write to %id%` | `insert … values (@id, …) on conflict do update set … returning id`: `id` with `@id`, nothing named after `on conflict`, never `insert or replace` |
| `db.execute(Sql, Value?)` | `execute sql "…"`; `copy the name of all rows in the table users into the table archive` | an insert names `id`, its value `snowflake()` with a `select`, unless the step's SQL gives it |
| `db.query(Sql, Value?)` | `query "pragma table_info(users)"` | the step's own SQL; a select in words is `db.select` |
| `db.alter(Sql, Value?)` | `add column phone to users`, `rename column phone in users to mobile`, `drop column fax in users` | one change; no `current_timestamp` default |
| `db.drop(Sql, Value?)` | `drop table old_users` | `if exists` only when the step says it |
| `db.insert(…, Row?, Field?)` | `insert %products% into products, name=title, price, store=%store.id%`; `insert %form% into users, only name, email` | `Row=%products%`, `Field={"name": "title", "price": "price"}`, `Value={"store": "%store.id%"}`; a name is in one of the two; `id` in neither |

In all: no `%variable%` in `Sql`; every value is `@name` there. `write to` is a `variable.set` of its own.

What the run says when it was built wrong: `SqlVariable`, `SqlIdMissing`, `SqlValueMissing`, `SqlListUnread` (a list the SQL
doesn't read), `FieldMissing` (`Row` with no `Field`), `FieldTwice` (a name in `Field` and `Value`), `FieldUnread` (a name in `Field` that the SQL lacks), `RowRefused` (`Field`
with no `Row`, or a `Row` that is no list and no form), `NoRowsAffected`, `SqlRefused`, `OutsideSetup`. The build checks none
of this yet (run 6).

## To build, thirteen tests

- Mine, new: `update/AFormChangesARow`, `delete/InAList`, `setup/ColumnsChange`, `execute/EachRowItsOwnId`.
- `update/RowsChanged`, `delete/RowsTaken`, `insert/ListAndForm`, `upsert/SameIdBothTimes`, `query/OtherSql`, `setup/AlreadyThereGoesOn`.
- `app/type/table/`: `ADotIsAColumn`, `TheTablesOwn`, `ListStepsTakeIt`.

All under `test/plan/db/`. `start.goal` there has four new lines. `select/ContainsInWords` gets your step that looks for `Apple`.

Closest to go wrong: `insert or replace` built as `db.insert`; `setup/ColumnsChange`'s `drop column` built as `db.drop`; the
copy in words built as `db.insert`.
