# Run 3 of stage 1: `row`, a plang type of its own, light and made when it's asked for

For everyone in the chain: coder, builder, codeanalyzer and tester. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it. Security isn't either: no file, no SQL and no permission changes here.

**Read first:** `start.md` beside this file, "Stage 1", in particular what a `table` is, and "Fast". The decisions are in `../summary.md`; new since run 2 are 103 to 109. They change two things run 2 built: a row is no longer a `dict` (104), and a table no longer stores rows as objects (106).

Run 2 is read by the architect and stands. `Setup`, the data sources and the actions are run 4. Build only what is here.

## What the developer sees

```plang
Start
- read '/products.csv', write to %products%
- set %row% = %products[0]%
- write out %row.count%
- set %row.total% = 5
- set %products[0].total% = 5
- add {name: "Lamp", weight: 3} to %products%
- write out %products[1].total%
- write out %products[1].totl%
```

- `%row.count%` is the column `count`. With no such column it's an error that names the columns, never the number of entries, which is what a dict answers today (Ingi's reason for the type).
- `set %row.total% = 5`: `%row%` is still a `row`, with one column more, in that row alone (107). `%products%` is as it was, since a value never changes.
- `set %products[0].total% = 5`, and `add` of a row with new names: the table has those columns too, last, and the rows that have no value in them are empty there (108). `%products[1].total%` is empty.
- `%products[1].totl%` is an error. **Reading a column that isn't there is an error; setting one isn't** (Ingi).
- `if %row% is dict` is false and `is row` is true, as for `table` and `list`.
- `set %products.total% = 5` stays refused, since it names no row (99).

## Coder

The storage is a try (Ingi: "You can try it and see"): measured before and after, and it stays only if it pays. The type and what the developer sees stay either way.

1. **`row` is to `dict` what `table` is to `list`:** a plang type built on it, at `PLang/app/type/table/row/`, where the maker of rows is now. `dict` is opened for this and no further. Re-pin the surface golden with decision 104, and list in your report each member that was opened and why.
2. **A table keeps a row as its array of values and nothing else** (106). It makes the `row` in `Element`, where a list already types what it stores raw, from the array and the table's columns.
   - No array leaves the table. Another list that takes its rows (`Joined`), and whoever walks its `Slots`, gets rows.
   - What is put into a table is laid out as an array by the table's columns, so a slot is always an array and nothing asks which it is.
   - An array may be shorter than the columns: past its end the row is empty. So a new column touches no other row, and a short csv record needs no filling.
3. **A row holds the columns, not its table.** The columns have its names. The table would keep all its rows in memory for the sake of one. The columns never change where they stand: a new column makes new columns, so nobody else who has the old ones sees it. A new column's type is its first value's.
4. **`dict` holds its entries through one class of its own,** as `list` does through `Held`: every member that reads `_entries` or `_index` today asks it. There are two, today's and a row's, and no member of `dict` asks which one it has. The internal constructor from 102 goes, since nobody needs it.
5. **What a dict built up key by key costs doesn't change.** It never copies an array for each key.
6. **Everywhere a dict is taken, a row is:** `foreach`, `where`, sort, json, `write out`, a template, a form body, equality with a dict of the same names and values. In plang's own format it's written as the object it is, under its own type, and is read back as a row with those columns. A new type gets its line in `EveryTypeTests`.
7. **No new "is it a dict, a list, a table, a row?" in C#** (105, Ingi: "any of like that is a fork, fork is bad design smell"). The value answers, through a member it overrides. `table.Admit` has one today, and since you rewrite it, it goes: `item` has `Fields`, `Field` and `Rows`. If none of them answers it, ask, with the member you'd want. The other ones that are there already belong to a cleanup branch.
8. **Find where a select of one row by its id spends its time.** plang adds 3.4 µs to SQLite's 1.1, and making the row is at most about 0.8 of it. It allocates 1.7 KB against 264 B. Name the parts with their numbers, and take away what has no reason: what is made for every select and used by few (the queue for rows read ahead, for one). Try the codeanalyzer's one call for a plain text too (`codeanalyzer/v7/report.md`).
9. **Measure before and after, on the same machine:** the bench's part `db`, what 100,000 rows weigh, a `foreach` over them twice, a dict changed and a dict built up of 10,000 keys, and a root app's birth. A row of five columns weighs 494 B today. By the architect's arithmetic the array and its values are about 210 B; nobody has measured it. If rows aren't clearly lighter, or something else is slower, take the storage out and report the numbers. Say too what a dict read from json would gain from the same, but don't build it.

**Tests.** C# for each point above, with the edges: a column named as something a dict has of its own (`count`, `key`), a new column in one row of many, in an empty table, and in a table whose rows aren't all read yet; a new column by `add` of a list of rows; `%y%` that was set to the table before the change; a table's rows added to a plain list; a row written and read back. The pin on a row's bytes lies between today's 494 and what you measure.

In plang, `.goal` files in `test/plan/db/app/type/table/row/`, one behaviour in each, for each line under "What the developer sees". They stand on a csv, as `ACsvToo.test.goal` beside them does, since there is no action yet. You write the goals, in words, and the builder builds them. Each gets its line in the plan's index, `test/plan/db/start.goal`.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

Build the goals above, and only them. If a step builds wrong, read the whole prompt first. A new word in the list of types may move the decider's fixtures: `CLAUDE.md`'s rule for a teaching edit says what to run. A `.pr` is never edited by hand.

## Codeanalyzer

- The bench's part `db`, birth and request, against run 2's row (75ab9b1e3).
- `dict/this.cs` and `table/this.cs` read whole, not only the diff: `dict` is on everybody's path.
- Follow a row from SQLite's cells to `%row.name%`: what is made, and how often. An array that gets out of a table is a finding, and so is any new check of a value's type.
- That `dict` was opened no further than `row` needs.

## Tester

Break each point in turn and see a test go red. In particular: a row that answers a dict's own `count`; a new column that shows in `%y%`, set to the table earlier; a new column that shifts the values of a row that wasn't touched; an array handed to a plain list.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when it needs a new member on the locked core beyond opening `dict` for `row`, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
