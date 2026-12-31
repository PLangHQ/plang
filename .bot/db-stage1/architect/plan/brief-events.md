# Brief: events on tables

The plan is "Events on tables" in `start.md` beside this file, and decisions 70 to 87 and 201 to 203 in `summary.md`. Read `Documentation/v0.2/events.md` too. Stage 1 is in runtime2 (7df3d8fa0); take runtime2 in first.

**Not to be started before Ingi has said yes to 202** (how `%!db.table["users"]%` is reached), but for point 1, which hangs on nothing.

It goes the lighter way: one review at the end. Security looks at the end too, since a `before` event is what guards a table.

Not in it: transactions (rows E6 to E8 come with stage 3), and SQL from a file or a variable (stage 2).

## 1. First, the coder: does SQLite do what this stands on?

A C# test against the library plang ships, before anything is built. `sqlite3_preupdate_hook` with `sqlite3_preupdate_old`, `_new`, `_count` and `_depth`, by a `DllImport` of `e_sqlite3`, since the .NET wrapper doesn't have them. SQLite's pages say that it's told of a row's old and new values and of tables `without rowid`, and its source that `insert or replace` tells of the row that goes. They don't say the rest:

| What | Has to hold |
|---|---|
| a row that goes with another (`on delete cascade`) | it's told of |
| `delete from users` with no `where`, prepared before the hook was set | it's told of each row. SQLite chooses its short way when it prepares, so I expect that it isn't, and that kept statements have to be prepared again |
| a computed column, stored and not; a column added later with a default; the table's own number; a `real` with a whole number in it; a text given to a whole-number column | the values a select would give, before and after |
| a statement that fails on its third row | what was told of the first two can be told apart as undone |
| a commit hook that says no, on one statement alone | nothing is saved; which code the statement ends with |
| the hook and `sqlite3_update_hook` at once | both are told |
| an update of one row and of 10,000, with the hook and without | the cost of each, in time and bytes |

**If one of them doesn't hold,** end with the verdict `question`, say which, and build nothing on it.

## 2. What is easy to get wrong

- **With no event listening, a step costs what it did.** This is what matters most: Ingi, "Fast fast fast". The question "does anybody listen to this table" is asked for every db step in every program, so it's answered once for each kept statement and actor, with nothing made for the answer no.
- **A list for each user.** `event.list` keeps a list for each item it was asked about, as long as the actor lives. The table that is asked with is the data source as Setup writes it, and the table's name: never the values (203).
- **Nothing is thrown inside the hook.** SQLite calls it from its own code. What goes wrong there is kept, and stops the statement when it's back.
- **The old rows are the table's to give.** A table keeps a row as its values alone, so something put on a row is gone when the row is in a table (123).
- **A `before` event's goal holds no connection and no turn to write** while it runs: it may write to the same database itself.
- **What a statement touches is known from its preparing** (`allow/act`), the rows that go with others too. It's never read from the step's words, nor from the `.pr`.
- **An event that comes of a step is on the step's data source** (`source/list/this.cs`, `Event`): that is there already, and a second way to it isn't needed.
- The provider that can't give old values (row E16b) answers that it can't. Nobody asks what kind it is.

## 3. The words

`after phone in users is updated`, `after insert into orders`, `before delete from users`, `after select from salaries`, each in its own words and in Icelandic. It's the teaching of `on.event` that grows, with examples there. The builder measures it, five builds each, beside ten ordinary db steps that must build as before.

Everything under "What the developer sees" there gets a plang test, in words.

## 4. Where silence hurts

The few places the tester breaks the code (187): an event that isn't told of a row that changed; a `before delete` that is gone round; one user's rows handed to another's event; rows of a step that was undone starting a goal.
