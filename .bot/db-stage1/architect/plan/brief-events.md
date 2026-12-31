# Brief: events on tables

The plan is "Events on tables" in `start.md` beside this file, and decisions 70 to 87 and 201 to 206 in `summary.md`. Read `Documentation/v0.2/events.md` too.

How `%!db.table["users"]%` is reached is a change in the locked core that Ingi has said yes to (202): that one door, and nothing else there.

**Not to be started before 207 is settled:** what `%!data%` holds after a delete.

It goes the lighter way: one review at the end. Security looks at the end too, since a `before` event is what guards a table.

Not in it: transactions (rows E6 to E8 come with stage 3), and SQL from a file or a variable (stage 2).

## 1. What SQLite does

Shown by the coder: `PreupdateTests` and the report `.bot/db-stage1/coder/v39/result.md` (c383938e9). The hook stands (205). What it can't do is in the plan, with what plang does about it.

When the events are built, what a step of plang's shows is tested through that step. `PreupdateTests` keeps only what plang stands on and no step shows.

## 2. What is easy to get wrong

- **With no event listening, a step costs what it did.** This is what matters most: Ingi, "Fast fast fast". The question "does anybody listen to this table" is asked for every db step in every program, so it's answered once for each kept statement and actor, with nothing made for the answer no.
- **A list for each user.** `event.list` keeps a list for each item it was asked about, as long as the actor lives. The table that is asked with is the data source as Setup writes it, and the table's name: never the values (203).
- **Nothing is thrown inside the hook.** SQLite calls it from its own code. What goes wrong there is kept, and stops the statement when it's back.
- **One reading of a column.** A select reads a value from the statement (`statement/column`), the hook hands over another thing to read from. The kinds of column are the same ones, so a `bool`, a date and a `real` are read in one place, whichever it comes from.
- **The old rows are the table's to give.** A table keeps a row as its values alone, so something put on a row is gone when the row is in a table (123).
- **A `before` event's goal holds no connection and no turn to write** while it runs: it may write to the same database itself.
- **What a statement touches is known from its preparing** (`allow/act`), the rows that go with others too. It's never read from the step's words, nor from the `.pr`.
- **An event that comes of a step is on the step's data source** (`source/list/this.cs`, `Event`): that is there already, and a second way to it isn't needed.
- The provider that can't give old values (row E16b) answers that it can't. Nobody asks what kind it is.

**The tests** are written and read (6c69e49af, `test/plan/db/module/on/event/` and `EventTests`). Two rows have none:

- **E16b,** a provider with no old values: the coder writes it, once there is a shape by which a database hands rows over. An update with a new value and with the same; the goal runs both times, `!old` is empty, no warning.
- **E23,** a sensitive column: nothing in a database is a secret to plang today, so it waits for a column that can be. It isn't in this work.

**What the tests don't hold about cost:** E13 tells rows kept from rows not kept, over 20,000 rows. What a single step costs with nobody listening is the bench's: the codeanalyzer runs its db part, and an insert and a select have to stand where the last row of `Tools/Bench/record.md` has them, in time and bytes.

Not measured yet: how much slower `delete from users` gets when it goes row by row, for a table with an event on it. Say it in the report.

## 3. The words

`after phone in users is updated`, `after insert into orders`, `before delete from users`, `after select from salaries`, each in its own words and in Icelandic. It's the teaching of `on.event` that grows, with examples there. The builder measures it, five builds each, beside ten ordinary db steps that must build as before.

Everything under "What the developer sees" there gets a plang test, in words.

## 4. Where silence hurts

The few places the tester breaks the code (187): an event that isn't told of a row that changed; a `before delete` that is gone round; one user's rows handed to another's event; rows of a step that was undone starting a goal.
