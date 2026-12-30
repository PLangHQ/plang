# Run 3 of stage 1: a draft, finished when run 2 is read

`Setup`, data sources, `create`, `insert` and `select`, on top of what run 2 built.

## First: `row`, a type of its own, and what it costs (103, 104, 105)

Ingi, 2026-12-30: "You can try it and see", and on the type: "it is different then dict", "probably right to build on/inherit from dict". The storage is a try: it stays only if the numbers say so.

- `row` is to `dict` what `table` is to `list`: a plang type built on it, at `type/table/row/`, where the maker of rows is now. `dict` is opened for that and no more than that; the surface golden is re-pinned with decision 104, and the report lists each member that was opened and why.
- A dot is always a column: `%row.count%` is the column `count`, and with no such column an error that names the columns, as on a table. What is the row's own is read with `!`. `if %row% is dict` is false.
- Every step that takes a dict takes a row: `foreach`, `where`, json, `write out`, `insert`. A new type gets its line in `EveryTypeTests`.
- **No new "is it a dict, a list, a table, a row?" in C#, anywhere in this run** (105, Ingi: "any of like that is a fork"). The value answers, through a member it overrides. The ones that are there already are a cleanup branch's, not yours.
- **A `row` is made when somebody asks for it** (106). The table keeps each row as nothing but its array of values, and makes the `row` from it and the table's columns in `Element`, where a list already types what it stores raw. A row that is kept costs its array and its values, no object and no link.
- So no array ever leaves the table: another list that takes its rows (`Joined`), and whoever walks its `Slots`, gets rows. A row or a dict put into a table is laid out as an array by the table's columns, so a slot is always an array and nobody asks which it is.
- A row holds the columns, since it has no names without them, and not its table: that would keep all the table's rows alive for one.
- `set %row.total% = 5` when `total` is no column (107, Ingi's): it stays a `row`, with `total` as a column more in that row alone, so `%row.count%` is still a column. The table's columns and its other rows are as they were. `set %products[0].total% = 5` is refused as today, naming the column the table doesn't have.

- Today a row is a `dict` whose entries are an `ImmutableList`, a 56-byte node a cell. A row of five columns weighs 494 B (run 2's number). As an array and its values, the architect's arithmetic says about 210 B. Nobody has measured that.
- `dict` holds its entries through one class of its own, as `list` does through `Held`: every member that reads `_entries` or `_index` today asks it. Two ways to hold them: today's, and a row's (its array of values and the table's columns). No member of `dict` asks which one it has.
- A change to a row (`set %row.name% = …`) answers a new row and leaves the table's row as it was. A dict built up key by key stays as cheap as now: it never copies an array for each key.
- The internal constructor of 102 takes the row's array and the table's names, in place of entries and positions.
- Only a table's rows, from a select and from a csv. Dicts read from json are left as they are; say in the report what they would gain.
- Measure before and after on the same machine: what 100,000 rows weigh, reading them all, a `foreach` over them twice, the csv, `where`, a dict changed and a dict built up of 10,000 keys, and a root app's birth. If rows aren't clearly lighter, or something else is slower, take it out and report the numbers.
- Also find where a select of one row by its id spends its time. plang adds 3.4 µs to SQLite's 1.1, and making a row is at most about 0.8 of it. Name the parts with their numbers, and take away what has no reason.

## What is known already and must not be forgotten

- An action has `Source`, and the data source has the provider (96).
- `main` and `temp` are refused as names of a data source.
- The table that says which setup steps have run is refused by its name, whatever the column, also when SQLite names none (`select count(*)`; security, run 1).
- What a step sends to the database as a value asks `View.Send`.
- The test `AGoalCalledOnAnotherActor_HasItsCallers` holds the old answer: a goal on another actor is on `data` (69). Its name changes too.
- `test/app/setupgoal` goes.
- An open answer lies on its goal's frame and the run's connection on the run's outermost one, and a frame disposes what lies on it when it ends (90).
- The bench's part `db` gets the same numbers through a step, beside the ones from run 2, so what an action adds is seen.
- The plang tests are built here, so the builder is in the chain.
