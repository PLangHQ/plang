# v41: events on tables

What is built, against `brief-events.md`. The gate is in `gate-tests.md`.

## What a step does now

```plang
- after phone in users is updated, call PhoneChanged users=%!data%
- update users, set phone="999" where id>0
```

1. `source/list/this.cs`, `Do`: is any event of the actor on a table this data source may have? With none, the step goes on as it did, with `null` for its events.
2. `sqlite/this.cs`, `Look`: the statement is prepared, and SQLite says what it touches, the rows that go with others too. The connection goes back.
3. `db/event/this.cs`, `Before`: what is bound before runs, with no connection held.
4. The statement runs with the hook (`sqlite/hook/this.cs`), which keeps each row of a table that an after event is on.
5. The rows that were saved are handed over, and `After` runs each goal once.

If the tables were changed between 2 and 4, nothing is run and it goes back to 2, ten times at most. A before event isn't run twice for that.

## What was measured

On planghost, 11th Gen Intel Core i5-11300H, Release. The probe isn't kept.

`delete from users` with no `where`, 10,000 rows of five columns, the middle of 20 runs:

| | delete | update of every row |
|---|---|---|
| no event | 0.54 ms | 2.1 ms |
| an event before delete | 1.6 ms | 4.1 ms |
| an event after | 33 ms | 59 ms |

- So it's about 3 µs for each row that goes, and only with an event *after* the delete. With one before it, the table is still emptied at once.
- The update in the second row has no event on it. Its table has, so the step is looked at first.

A step with nothing listening, against 8cb852d8a built the same way, 500 steps in each round:

| | before | now |
|---|---|---|
| update of one row | 23,652 bytes | 23,684 |
| select of one row | 55,900 | 56,023 |
| delete of none | 22,418 | 22,578 |

The time can't be told apart: it moves by more than that from round to round. The bytes are 32 to 160 more, not none. I didn't take them apart;
they are not from asking who listens alone, since the methods a step goes through hold one value more each.

## What isn't as somebody may expect

- **Two changes to one row in one step are two rows** (a list in an upsert that names the same id twice). They aren't made one.
- **With an event, the database is made before the step's values are read,** since its tables have to be looked at first. A step whose values can't be
  read may then leave a database that was just made.
- **A provider has no member that says whether it gives old values.** What it hands over says it: the rows have old ones, or they don't.
- **A step that copies rows** (`insert into a select … from b`) hands an `after select` on `b` the step's own answer (210). For an `execute` that is a
  number, so `%!data!count%` stops such a goal.
- **`insert or replace` in the goal of a `before delete` event on the same table** is still stopped: that event doesn't run inside itself, so it hasn't run for that row. I read this from the code and didn't run it.

## The tests

- `EventTests`: 25 of the 28 cases, and 7 more: a decimal in a new row and in an added column's default, a column behind a computed one, `insert or fail` with
  `returning`, a row that points to nobody, an upsert of a list, a before event that writes to the same table, and a saved run that has the event again.
- **E16b** is `ProviderTests.ADatabaseWithNoOldValues_StartsTheEventAtEachWriteToTheColumn_WithNothingOld`. It
  looks at the error channel too: nothing is written there.
- `PreupdateTests` and `Told` are gone. What plang stands on of SQLite is now shown by a step of plang's; the rest is in `../v39/result.md`.
- Two things in the tests were wrong and are changed: `Make.Call` in `PLang.Tests/Shared` took `%!data%` for a text, since it only knew a `%` with a letter after
  it, and `ADeleteThatTakesOtherRowsWithIt…` asked `%left.n%` of what `return 1` gives as a number.
- The hook was changed twice on purpose to see the tests fail: with a commit hook that never says no, `InsertOrReplace…IsStopped` turned red; with a failed statement
  counted as saved, `AnInsertThatFails…` and `TheRowsOfAStatementThatFailedHalfway…` did.

## New names

- Types: `db.table`, `db.column`, and their lists, which have no word of their own (`app.module.db.table.list`). All are plang's own; a program can't name them as a type.
- C#: `db.@event`, `on.IRefusing`, `sqlite.hook`, `sqlite.statement.cell`, `statement.column.real`, `table.row.change`.
- In the locked core: the door in `module`'s `Get`, and nothing else that is seen. `table`, its `row` and its columns got internal members only. The surface is pinned
  again for the four types.

The diff was read against the named smells. One static: the `DllImport` lines to SQLite's own functions, which C# has no other form for.
