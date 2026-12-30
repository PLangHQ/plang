# db-stage1, coder: v9 (run 3, `row`)

## What this is

A table's row was a plain `dict`, so `%row.count%` could answer how many entries it had, and a table kept a whole dict for
each row. Now a row is a type of its own, `row`, which inherits `dict`, and a table keeps each row as an array of its
values. The `row` is made when somebody asks for it.

## What a developer sees

- `%row.count%` is the column `count`. With no such column it is an error that names the columns; `%row!count%` is how many there are.
- `set %row.total% = 5`: still a `row`, with one column more in that row alone.
- `set %products[0].total% = 5`, or `add` of a row with new names: the table has the column too, last, empty in the other rows. Whoever had the table before has it as it was.
- `%products[1].totl%` is an error. `%row% is dict` is false, `is row` true. `set %products.total%` stays refused.

## What was done

- `dict/this.cs` lost the word `sealed` and nothing else. The surface golden is re-pinned with decision 104: `row` is new, and `table`'s two `Admit` are gone. None of `dict`'s own lines moved.
- `table/row/this.cs`: `Get`, `Fact`, `Set`, `Copy`, `Clone`, `Create`. `table/row/serializer/Reader.cs` reads it back from plang's format.
- `table/column/list/this.cs` (new, internal): the columns, which never change. A new column makes new columns. It makes the row (`Row`) and lays out what is put in (`Take`).
- `table/this.cs`: rows are arrays, and every way out gives rows. `Admit` and its check for a dict are gone; `item.Rows` answers.
- `list/this.cs`: private seams a kind of list overrides to keep its rows in its own form (`Read`, `Lent`, `Again`, `Taking`, `Each`, `Some`). All are `private protected`, so the locked surface is as it was. `sort` now orders its keys directly instead of through a dictionary.
- SQLite: the queue for rows read ahead is made only when more than the first is read ahead. A plain text is read with one call.

```csharp
// a table keeps [ "Lamp", 20 ]; the row is made at the ask, and an array shorter than the columns is empty past its end
private protected override object? Read(object? slot) => Column.Row((object?[])slot!);
```

## The numbers

planghost, i5-11300H, `Tools/Bench/run.sh`, against 75ab9b1e3. "A foreach" and "sort" are new in the bench; their
"before" is the old code run with the new bench on the same machine.

| | before | now |
|---|---|---|
| 100,000 rows weigh | 48.1 MB (about 500 B a row) | 20.6 MB (about 216 B) |
| select of all of them | 170 ms, 50.1 MB | 106 ms, 22.6 MB |
| a foreach over them, each time | 73 to 75 ms, 103 MB | 84 to 91 ms, 147 MB |
| csv of 20,000 rows | 17.6 ms, 7.9 MB | 6.1 ms, 4.3 MB |
| `where` on it | 15.6 ms, 14.1 MB | 17 to 19 ms, 20.2 MB |
| sort of it | 57 to 59 ms, 14.8 MB | 52 to 54 ms, 20.1 MB |
| one row by its id | 4.4 µs, 1.7 KB | 4.4 µs, 1.9 KB |
| insert | 3.6 µs, 1.0 KB | 3.8 µs, 1.2 KB |
| root birth | 9.84 ms, 2,160 KB | 9.64 ms, 2,147 KB |
| sub app birth | 0.07 ms, 39 KB | 0.07 ms, 41 KB (band ±2) |
| request, sub / root | 215 / 3,620 KB | 211 / 3,611 KB, held memory flat |

**I kept the storage.** The table weighs less than half. What is slower is `foreach` and `where`, for the reason the brief
foresaw: a row is made again each time it is asked for, about 0.13 µs and 440 B a row. A select and one foreach together
are faster than before (about 195 ms against 245); from about the sixth foreach over the same rows the old way wins.

The 0.2 KB more in an insert is, by arithmetic, the bench's own: it makes the values it sends with `Row`, which makes one
array more than the maker it used before.

**One row by its id,** its parts (3.3 µs in a tight loop; the parts are differences between runs, so ±0.1):

| Part | Time |
|---|---|
| SQLite's step, the five values read, reset | 1.2 µs |
| our locks, the open answer kept and let go | 0.4 |
| finding the prepared statement, and binding the id | 0.2 |
| `Prepare` and `Start` as async, so who waits for a busy database holds no thread | 0.2 |
| the table's birth through its type, so `on create` can run | 0.2 |
| the rest of `Run` | 0.2 |
| the row and its `data` | 0.3 to 0.4 |
| the pool, the bench's own values and calls | 0.6 |

The queue was the only part I found with no reason: 88 B less, and no time saved that shows. The one call for a text saves
no time that shows either, but is simpler.

## Settled on the way

- A csv with two headers of one name has that column once, and the last field wins. The value was so before; `!column.list` showed the name twice.
- C# that calls `dict.Set(key, value)` on a row gets a dict that says it is a row. No step was seen to reach it; changing it would change `dict`.

## Smells checked, new names

Checked on the diff: glued name, creative name, naked collection, middleman, stored twice, flat copy, opened box, late
stamp, fork, second answer, verb+noun, and new checks of a value's type (none). `list`'s six seams are the part to look at.
New names: `row`, `column.list`, `Row`, `Take`, `Cells`, `Sentence`, and on `list` `Read`, `Lent`, `Again`, `Taking`, `Each`, `Some`.

## Tests

`RowTests` (new), `SqlRowsTests`, `TableStepTests`, `EveryTypeTests`. A row's bytes are pinned at 150 to 400 (measured 234
and 271; 540 when the row is kept). Four breaks were tried and each turned tests red: a row answering dict's own count, a
copy that is a dict, an array handed to a plain list, a new column that shifts values. The gate: `v9/gate-tests.md`.

## What's left

- **Builder:** the eight goals in `test/plan/db/app/type/table/row/`, and the decider's two moved pins (the two new reds).
- **Backlog, older than the branch:** `item.Clone()` copies the whole app when a dict or list holds a plang value.
- `Setup`, data sources and the actions are later runs.
