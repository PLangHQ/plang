# Tests for events on tables

21 of the 23 rows have a test. All are red before the code.

| Rows | Where |
|---|---|
| E1 to E5, E9 (outside a transaction), E10, E11, E12, E17 | `test/plan/db/module/on/event/`, 14 tests (E3 is two, E4 three, E5 two) |
| E13, E14, E14b, E14c, E15, E16, E18, E19, E20, E21, E22 | `PLang.Tests/Modules/App/Modules/db/EventTests.cs`, 28 cases; binding steps in `EventSteps.cs` |

## Not written

- **E16b** (a provider with no old values): there is no interface yet by which a database hands rows to an event, so a
  provider written in the test has nothing to implement. Once the coder has that shape, it is one test: an update with a
  new value and with the same, the goal runs both times, `!old` is empty, no warning.
- **E23** (a sensitive column is `****`): no column can hold a secret today. A value comes back from the database as plain
  text, and the plan says a column of the type secret comes later.

## How they were seen red

- C#: 28 of 28 fail. Most at the binding (`EventUnreached`); the build ones on the message.
- Once with the binding switched off (test code only, put back): the set-up and the SQL before the events work today. Two
  tests are then green, the two parts of E19 that stage 1 already holds (a trigger can't write setup's table, a view can be
  read), and `InsertOrUpdate_AndANewRow`, `AnEventOnAnotherTable` pass too.
- plang: `plang --test --test.list=plan/db/module/on/event`: 14 could not load, no `.pr`.
- The full C# sweep and the full `plang --test` were not run: nothing but tests changed.

## Seen on the way, for the coder

- `.count` on a table is a column; its own count is `%rows!count%`. The tests say that.
- A file's own trigger that updates another table is refused under `insert` ("insert may not do that"), so E19's writes go
  through `execute`.
- `insert or replace` on a table whose rows take others with them is refused today already, so E21's replace cases have no
  `orders` table.
- E13 pins bytes, not time: a time pin would fail by load. The control is in the same test (bound: more than 2 MB over).
- The plang words are my guess at what a developer writes. Whether the builder takes them is measured when `on.event`'s
  teaching is written; a word it can't take is the coder's to report, not to reword silently.
