# db-stage1: for the builder

## New: events on tables (v41)

No new action. `on.event` takes new paths, and they are what the teaching of `on.event` has to say (points 5 to 7 of `brief-events.md`):

| In words | `Event` | `When` |
|---|---|---|
| after insert into orders | `%!db.table["orders"].on.insert%` | after |
| before delete from users | `%!db.table["users"].on.delete%` | before |
| after select from salaries | `%!db.table["salaries"].on.select%` | after |
| after phone in users is updated | `%!db.table["users"].column["phone"].on.update%` | after |
| after amount in salaries is selected | `%!db.table["salaries"].column["amount"].on.select%` | after |

- **A table has** insert, update, delete, select. **A column has** update and select.
- **`%!data%` in the call** is the table of the changed rows, read with a column's name (`%!data.phone%`); `%!data!old%` is those rows as they were.
- **Not built:** `%!db.source["shop"].table[…]%` (208 waits for Ingi). So don't teach it, and `AnEventIsForEveryDataSourceOrForOne` and
  `ASetupGoalsInsertStartsNoEvent` stay red.

What the build says now, and the llm reads when it's asked again:

| What | Key |
|---|---|
| a table that isn't there; it names those there are | `TableNotFound` |
| a column that isn't there; it names those there are | `ColumnNotFound` |
| an event on a computed column that isn't stored | `ColumnNotStored` |
| a before event on an update of a computed column | `EventRefused` |

- An error on the way of any event's path now refuses the step at build. A name that finds nothing is a warning, as before.
- The 14 tests in `test/plan/db/module/on/event/` have no `.pr`. Each one's behaviour but the two above was run once through C#, from formal
  steps in a test that isn't kept, and holds.
- `ADeletedRowIsOnlyInOld` is now `ADeletedRowIsReadAsItWas`, so `test/plan/db/.build/start.pr` calls the old name until it is built again.
- No teaching was changed.

What runs 7 to 12 left for the builder is in this file's history (8cb852d8a).
