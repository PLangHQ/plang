# db-stage1: for the builder

## New: events on tables (v41, v42)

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
- **In one data source** the path starts at it, by the name Setup writes: `%!db.source["shop"].table["users"].on.insert%`, and
  `%!db.source["users/%user.id%"].table["orders"].on.insert%` for one that each user has. With none said the event is for every data source that has the table.
- **An event on the action `create data source`** is `%!db["source"].on.start%`, with brackets: `%!db.source%` is the data sources.

What the build says now, and the llm reads when it's asked again:

| What | Key |
|---|---|
| a table that isn't there; it names those there are | `TableNotFound` |
| a column that isn't there; it names those there are | `ColumnNotFound` |
| a data source that isn't there; it names those there are | `DataSourceNotFound` |
| an event on the data sources, or on one of them and no table | `EventRefused` |
| a moment a table or a column doesn't have (`on.start`); it says those it has | `EventRefused` |
| an event on a computed column that isn't stored | `ColumnNotStored` |
| a before event on an update of a computed column | `EventRefused` |

- A table, column or data source that isn't there refuses the step at build, and so does a moment the item hasn't. Anything else that finds nothing is a
  warning, and so is a path with a variable in it (`%!db.table[%name%].on.insert%`).
- **A variable the step names may stand inside the path**: `after insert into items in data source users/%user.id%` →
  `%!db.source["users/%user.id%"].table["items"].on.insert%`, and `after insert into %name%` → `%!db.table[%name%].on.insert%`. Both were refused, and
  build now. One inside a path that the step doesn't name is refused (`%name% isn't in the step`).
- The 14 tests in `test/plan/db/module/on/event/` have no `.pr`. Each one's behaviour was run through C#, from
  formal steps, and holds.
- `ADeletedRowIsOnlyInOld` is now `ADeletedRowIsReadAsItWas`, so `test/plan/db/.build/start.pr` calls the old name until it is built again.
- No teaching was changed.

What runs 7 to 12 left for the builder is in this file's history (8cb852d8a).
