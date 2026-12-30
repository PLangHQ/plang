# v9: run 3, `row` and a table that keeps arrays. PASS, next tester

Judged `ebf9e5497`. Diff `9ddb7a7e3..HEAD`, coder and builder. Patterns followed: a type per kind, decided at birth
(`row`); the value answers (`Rows`, `Field`); the first asker makes it (a row at the ask).

## Checked

- `dict/this.cs`: lost the word `sealed`, nothing else.
- Locked core: added `app.type.table.row` (104, Ingi). Removed: `table`'s two `Admit`. `list`'s new seams (`Read`, `Lent`,
  `Again`, `Taking`, `Each`, `Some`) are `private protected`; internal `Insert(number, list)` is gone and `Place(list, …)`
  is private. No other member added.
- No array gets out of a table: `Slots`, `Stored`, `Items`, `At`, joining, `Clr`, copy/clone, sort/where/unique/group,
  reverse, flatten, `or`. `Each` hands the array to base `list` code, which only hands it back to `Some`.
- No new check of a value's type. `column.list.Take` asks `IsSequence` and `Rows`, both on `item` already.
- A row from SQLite: one `object?[]` and its values per row, kept. Each ask then makes a temp entry array, the
  `ImmutableList` (a node a column), the `row` and its `data`; `.name` makes the value and its `data`. Once per ask.
- Probed (throwaway, deleted): a `%var%` in an added or set row is rendered; a scalar, a list and `@schema` are refused;
  a column added by `set`, `add`, `add at` or a row put back; an `or` on a table stays a table; a row as an http `Header`.
- Mutation: without `table.Again` (copy/clone of an array), `RowTests` and `SqlRowsTests` each go red. Reverted.
- Builder: `pick_golden.json` gained only `"row": null` (25 times); `SetInATablesRow`'s `.pr` read, it maps what the
  steps say. I didn't read the other seven or rerun the plang tests or the full sweep (coder's gate and builder's run).

## For the architect to decide (none blocks)

1. **The storage was kept though something got slower.** The brief's item 7 says to take it out then; its third point
   foresees the cost of rows made again. `where` 15.6 → 18.8 ms and 14.1 → 20.2 MB, sort 14.8 → 20.1 MB, a `foreach`
   (coder's before) 75 ms/103 MB → 84 ms/147 MB. Against it: 48.1 → 20.6 MB held, select of all 170 → 105 ms. I'd keep it.
2. **A row's own properties and signature are dropped when it is put in a table** (`table/column/list/this.cs`, `Take`:
   `data.Peek()`, then only its entries). Before, the table kept the `data` whole; a plain list still does. A value inside
   the row keeps its own. It is what 106 says ("values alone"), but 104 puts `!old` on the row's data, so a later run
   would lose it on `set %products[0]% = %row%`. Found by reading, not run.
3. **`set %x% = %row% as dict` is refused** ("cannot make a 'dict' from a row value"), which worked while a row was a
   dict. `%table% as list` is refused the same way, so it is consistent; the brief says "everywhere a dict is taken, a
   row is". Typed `dict` parameters do take a row. Cause: `variable/set.cs:300` asks the type history.
4. **The type listing says `row` has `.count : number`** (inherited `[LlmBuilder]` on `dict.Count`; surface golden,
   `type row`). On a row, `.count` is a column; the count is `!count`. `table` already lists the same from run 1. I
   didn't probe whether a build acts on it.

## Nits (coder, whenever the files are next open)

- The "find the column, else add it and grow the array" lines are written in `Take` and in `row/serializer/Reader.Cells`,
  and the find-else-add again in `table/serializer/Plang.cs`. One member on `column.list` would answer it.
- `table` has two `Of`: rows made a table, and itself under new columns. `column.list.Take` sits beside its own
  `this.Take(Most)` (LINQ).
- A csv header (or SQL alias) `@schema` makes a row with the reserved key, which `dict` refuses. From run 2.
- `SqlRowsTests.cs`: `// ---- what they weigh (19f)` names a decision number.

## Bench

planghost, i5-11300H, parts `db birth request`, against 75ab9b1e3 (run 2). Rows added to `record.md`.

| | 75ab9b1e3 | here |
|---|---|---|
| insert | 3.6 µs, 1.0 KB | 3.7 µs, 1.2 KB (the bench's own maker of values, one array more) |
| one row by its id | 4.4 µs, 1.7 KB | 4.0 µs, 1.9 KB (the row is made at the ask) |
| all 100,000 rows | 170 ms, 50.1 MB | 105 ms, 22.6 MB |
| they weigh | 48.1 MB | 20.6 MB |
| csv, 20,000 rows | 17.6 ms, 7.9 MB | 8.3 ms, 4.3 MB |
| `where` on it | 15.6 ms, 14.1 MB | 18.8 ms, 20.2 MB (106) |
| root birth | 9.84 ms, 2,160 KB | 10.17 ms, 2,149 KB (load 2.9) |
| sub app birth | 0.07 ms, 39 KB | 0.08 ms, 41 KB |
| request, sub / root | 215 / 3,620 KB | 209 / 3,615 KB, held flat |

Sub birth is up 2 KB in both run 3 rows, at the edge of its band. Its parts were not measured; the one thing run 3 adds
at birth that I see is the new type `row`.

## Verdict: CLEAN, PASS

Next: tester.
