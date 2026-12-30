# db-stage1, coder: v17 (run 5, the other actions, and a list or a form at once; its two reviews fixed)

## What this is

A plang program has a database (`Setup.goal` makes its tables; run 4 gave `create`, `insert`, `select`). This run gives the
other seven actions, and lets `insert`, `update` and `upsert` take a whole list or a form.

```plang
- insert %products% into products, name=title, price, store=%store.id%, write to %ids%
- update users with %form% where id=%id%, name=fullName
- insert or update users, email=%email%, name=%name%, write to %id%
- execute sql "insert into archive (name) select name from users", write to %moved%
```

## What the second review found, and what changed (v17)

v16 made every new row's id a `data`, so plang's own was judged like a value that leaves the program: 10,000 rows in one step
went from 42.1 to 52.0 MB. Now each is what it is, and nothing asks which:

```csharp
var id = write.IsNew ? await rows.Id(each, context) : null;                      // the row's or the step's: judged
long? snowflake = write.IsNew && id == null ? _handle.id.Next() : null;         // plang's: bound as the number it is
await statement.Bind(rows, each, id, snowflake, context);
```

| planghost, bytes | v15 | v16 | now |
|---|---|---|---|
| 10,000 rows in one step | 42.1 MB | 52.0 MB | 42.1 MB |
| the same, two foreign keys | 61.9 MB | 71.8 MB | 61.9 MB |
| insert, no `Value` | 5.9 KB | 6.5 KB | 5.9 KB |
| insert, a step | 40.7 KB | 41.3 KB | 40.8 KB |
| 10,000 inserts in a loop | 418.7 MB | 424.7 MB | 419.5 MB |

About 80 B an insert step is left over v15. The likely part is the check that the SQL has each `Field` name, which is made
once a step (and not once a row); it wasn't measured apart.

## What the first review found, and what changed (v16)

The codeanalyzer (v15) failed the run on 1; 2 to 5 are shape.

1. **A `Field` name the SQL lacks was dropped and nothing was said**, so a list was saved without that column. Now the step
   stops with `FieldUnread`, before any row, for an empty list and a form too:

```csharp
// before: only the SQL's names were walked, so {"name": "nm", "email": "nm"} under "… set name = @name" was a success
// now, in statement.Bind(rows, isNew, context), once for all the rows
if (rows.Name.FirstOrDefault(each => !Has(each)) is { } name)
    throw new AppException(new Error($"Field has {name}, and the SQL has no @{name}, so it would not be written. …", "FieldUnread", 400));
```

2. **`id.@this next` is gone**: a connection's handle was made with that counter already and now answers `id`, so `Run` takes one
   parameter less. `Field: var property` is `field`.
3. **The field's text is kept beside its code**, and `Path(Code)` is gone.
4. **A new row's id** was a `data` or a `long` in one `object?`; how it is now is above.
5. **`Empty(context, work)`** makes the empty database in memory, for `Create` and `Alter`.

For the architect, from the same review, and not touched:

- **An unused key in `Value` is still ignored.** `delete from users` with `Value={"id": …}` takes every row. Refusing it would
  also refuse a whole `%dict%` with more keys than the SQL uses.
- **A:** no allow list sees `or replace`; `update or replace` deletes the row it conflicts with.
- **B:** 137 counts reads of lists, not which list was read.
- **C:** "has fields" is asked in two questions; a member on `item` would answer it, and that is locked.

## What was done

- **`db/update, delete, upsert, execute, query, alter, drop`**, each handing itself on whole. All are `ISql` (`Sql`, `Value`); the three that take rows are `IRow` (`Row`, `Field`).
- **`db/row/list`** is what a step writes: its rows, and the field each `@name` takes. A field is asked for as `%row.title%` is, its path read once. Nothing asks what type a row is.
- **`code/sqlite/write/`**: what a row answers and what a list does: an id (`insert`), the id the row has (`upsert`), how many (`count`, `update`).
- **`code/sqlite/this.cs`**: one way to read, one to write, one to change what the database is made of. The `Setup` check, the transaction, the check of the marks and the warnings are each written once.
- **`allow/`**: a statement is what it writes first (135). `delete` and `upsert` may update after that, when no trigger or view does it.
- **`snowflake()`** on each connection, from the counter that gives the ids; refused in a view and a trigger.
- **`drop`** runs with foreign keys off. They go on again in one place, when the connection goes back, however the step ended; a connection where that fails is closed.
- **Teaching** for the seven, and `Row` and `Field` in `insert`'s. Four plang tests for the builder (`builder-handoff.md`).

```csharp
// a list, a form and one row's values go the same way
private async Task<data.@this> Write(ISql action, write.@this write)
{
    var rows = await Rows(action);          // read before anybody waits for the place to write
    ...
    return rows.IsList ? await connection.Write(Add, context) : await Add();
}
```

New keys: `OutsideSetup` (was `CreateOutsideSetup`), `NoRowsAffected`, `RowRefused`, `FieldMissing`, `FieldTwice`, `FieldRefused`, `FieldUnread`.

## What one row costs

Measured in v15; the bytes now are in the table above.

planghost, Release, a database in a file, 10,000 rows in one step:

| | Time | Bytes |
|---|---|---|
| SQLite alone, four values, one transaction | 0.9 µs | 0 |
| the row itself: its element, its id, the run | 3.4 µs | 870 B |
| each field more | about 0.9 µs | about 780 B |
| **a row of four fields** | **7.0 µs** | **4.0 KB** |
| the same row as a step in a loop | 94 µs | 42 KB |

A field costs what reading `%row.name%` and judging it as something that leaves the program costs. The judging is what
stops a secret inside a field, so it stays. A table's rows cost the same as dicts. `upsert` with one field is 5.0 µs, `update`
with two 3.9 µs.

A single `insert` and a `select` by id cost what they did in run 4, measured beside run 4's code, three times each:

| | Run 4 | Now |
|---|---|---|
| `insert`, a step | 82 to 85 µs, 41.0 KB | 84 to 86 µs, 40.7 KB |
| `select` by id, a step | 35 to 36 µs, 15.9 KB | 36 to 37 µs, 15.9 KB |

A root app's birth is 2,229 KB (2,198 in run 4).

## Settled here, and worth knowing

- **SQL that changes nothing is refused under an action that changes** (a `select`, an `explain`): it would answer the count of the statement before it.
- **A `delete` under `execute` reads its lists too**; only where a row gets values can a list be one.
- **An empty list runs like any other**: it answers an empty list, or 0 for `update`, and wrong SQL is still told.
- **A `drop` of a table that has triggers is refused.** plang makes none, so that is only so in a file somebody gave.
- **An `add column` that is there already** is found as the brief said, in a database in memory, and only after it has failed. A computed column, or one whose check names another column, isn't recognised and stays an error.
- **A `query` in `Setup`** is marked by the app and not in the database, like any step that changes nothing there.

## Not done

- **`%row% as dict` and `%table% as list` (the brief's 23) are still refused.** A conversion is asked of the type it goes to: `dict` and `list` answer the row and the table as they are, since each is one, and `set` then refuses them for not being the plain type. A `row` or a `table` is never asked, so it needs a change in `dict` and `list`, which are locked.
- **No test shows a connection closed because its foreign keys couldn't be turned on again.** I have no way to make SQLite refuse.

## Smells checked

Verb and noun, creative name, second answer, fork, stray helper, late stamp, clr leak, envelope: none left in the diff that I know of.

## What's left

The review of these fixes, and the four questions for the architect above. The gate is in `v17/gate-tests.md`.
