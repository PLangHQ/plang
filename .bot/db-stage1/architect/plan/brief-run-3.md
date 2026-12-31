# Run 3 of stage 1: `row`, a plang type of its own, light and made when it's asked for

For everyone in the chain: coder, builder, codeanalyzer and tester. The branch isn't finished after this run, so nothing is merged, and docs and the auditor aren't in it. Security isn't either: no file, no SQL and no permission changes here.

**Read first:** `start.md` beside this file, "Stage 1", in particular what a `table` is, and "Fast". The decisions are in `../summary.md`; new since run 2 are 103 to 110. They change two things run 2 built: a row has a type of its own (104), and a table no longer stores rows as objects (106).

**This brief replaces the one you were given first** (6f2738911; the coder was stopped after some minutes, with nothing written). What changed is `dict` (110):

- Before: `dict` got a class inside it that held its entries in one of two ways, and the constructor from 102 went.
- Now: `dict` keeps its entries as it does today, and nothing in it changes but the word `sealed`. `row` inherits it, and the constructor from 102 stays.
- The memory is saved by the table alone, which stores a row as its array of values.

Run 2 is read by the architect and stands. `Setup`, the data sources and the actions come in later runs. Build only what is here.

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

How a table stores its rows is a try (Ingi: "You can try it and see"): measured before and after, and it stays only if it pays. The type and what the developer sees stay either way.

1. **`row` inherits `dict`, and `dict` isn't changed** (110, Ingi: "we are not changing dict, just inheriting it"). It's a plang type at `PLang/app/type/table/row/`, where the maker of rows is now.
   - The one edit in `dict/this.cs` is that the class is no longer `sealed`, since C# lets nobody inherit a sealed one. No member of it gets wider, becomes virtual or answers something else. Re-pin the surface golden for that word alone, with decision 104.
   - What differs is in `row`, through what a `dict` already overrides from `item`: a dot (`Get`), `!` (`Fact`), a write (`Set`, `Child`), and `Copy` and `Clone`, which would otherwise answer a `dict`.
   - A `row` is made with the constructor from 102: its entries, and the positions that all the table's rows share.
2. **A table keeps a row as its array of values and nothing else** (106). It makes the `row` in `Element`, where a list already types what it stores raw, from the array and the table's columns.
   - No array leaves the table. Another list that takes its rows (`Joined`), and whoever walks its `Slots`, gets rows.
   - What is put into a table is laid out as an array by the table's columns, so a slot is always an array and nothing asks which it is.
   - An array may be shorter than the columns: past its end the row is empty. So a new column touches no other row, and a short csv record needs no filling.
3. **A row holds the columns, not its table.** The columns have its names. The table would keep all its rows in memory for the sake of one. The columns never change where they stand: a new column makes new columns, so nobody else who has the old ones sees it. A new column's type is its first value's.
4. **Everywhere a dict is taken, a row is:** `foreach`, `where`, sort, json, `write out`, a template, a form body, equality with a dict of the same names and values. In plang's own format it's written as the object it is, under its own type, and is read back as a row with those columns. A new type gets its line in `EveryTypeTests`.
5. **No new "is it a dict, a list, a table, a row?" in C#** (105, Ingi: "any of like that is a fork, fork is bad design smell"). The value answers, through a member it overrides. `table.Admit` has one today, and since you rewrite it, it goes: `item` has `Fields`, `Field` and `Rows`. If none of them answers it, ask, with the member you'd want. The other ones that are there already belong to a cleanup branch.
6. **Find where a select of one row by its id spends its time.** plang adds 3.4 µs to SQLite's 1.1, and making the row is at most about 0.8 of it. It allocates 1.7 KB against 264 B. Name the parts with their numbers, and take away what has no reason: what is made for every select and used by few (the queue for rows read ahead, for one). Try the codeanalyzer's one call for a plain text too (`codeanalyzer/v7/report.md`).
7. **Measure before and after, on the same machine:** the bench's part `db`, what 100,000 rows weigh, a `foreach` over them twice, and a root app's birth. A row of five columns weighs 494 B today. By the architect's arithmetic the array and its values are about 210 B; nobody has measured it.
   - If the table isn't clearly lighter, or something else is slower, take the storage out and report the numbers.
   - A row that is asked for costs what a dict costs today and is let go when nobody holds it, and a second `foreach` makes it again. If that turns out heavy, say what it costs, but don't change `dict` for it.

**Tests.** C# for each point above, with the edges: a column named as something a dict has of its own (`count`, `key`), a new column in one row of many, in an empty table, and in a table whose rows aren't all read yet; a new column by `add` of a list of rows; `%y%` that was set to the table before the change; a table's rows added to a plain list; a row copied, and one written and read back. The pin on a row's bytes lies between today's 494 and what you measure.

In plang, `.goal` files in `test/plan/db/app/type/table/row/`, one behaviour in each, for each line under "What the developer sees". They stand on a csv, as `ACsvToo.test.goal` beside them does, since there is no action yet. You write the goals, in words, and the builder builds them. Each gets its line in the plan's index, `test/plan/db/start.goal`.

**Before you hand on:** `./dev.sh full` on your last commit, with its counts and its reds by name.

## Builder

Build the goals above, and only them. If a step builds wrong, read the whole prompt first. A new word in the list of types may move the decider's fixtures: `CLAUDE.md`'s rule for a teaching edit says what to run. A `.pr` is never edited by hand.

## Codeanalyzer

- The bench's part `db`, birth and request, against run 2's row (75ab9b1e3).
- `table/this.cs` and `row/this.cs` read whole, not only the diff.
- That `dict/this.cs` has lost the word `sealed`, and nothing else in it is changed.
- Follow a row from SQLite's cells to `%row.name%`: what is made, and how often. An array that gets out of a table is a finding, and so is any new check of a value's type.

## Tester

Break each point in turn and see a test go red. In particular: a row that answers a dict's own `count`; a row whose copy is a dict; a new column that shows in `%y%`, set to the table earlier; a new column that shifts the values of a row that wasn't touched; an array handed to a plain list.

## Questions

Nobody is watching the chain. What needs an answer goes into your `verdict.json` with the status `question`: what you were doing, what you found, the choices, and which you'd take. Ask, and don't build, when `row` can't be done without another change in `dict` or a new member on the locked core, or when the plan and the code disagree about what a developer sees. Anything smaller you settle, and say so in your summary.
