# docs v36: db stage 1

## Written

- `doc/databases.md`, anew. `os/system/modules/db/start.md`, new. `Documentation/v0.2/database.md`, new, and its line in `good_to_know.md`.
- `doc/files-and-permissions.md` took what the old page said of `append` and `.plang` files; `docs/modules/list.md` links there now.
- `doc/start.md`, `modules.md`, `caching.md`, `settings.md`, `verify.md`.

## What the page stands on

The built goal tests in `test/plan/db/` and the C# tests under `PLang.Tests/Modules/App/Modules/db/` (read, not run again). Its examples were not built as programs: I had no model key. Three lines rest on the auditor's throwaway probes and no committed test (a list or dict column read back as text, a table's column in a template, a table saved to `.csv`), and `verify.md` rows 108 and 108b say so.

## Run

`ModulePageTests` 7 of 8; the one red is `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, known since the container runs as root. `TypePageTests`, `PickListTests`, `ConfirmTemplateTests`, `LineTwinTests`, `PickOptionTests` and `StartMdTests` are green. No pin moved.

## Release notes

- plang has a database, SQLite: `Setup.goal` makes its tables, and goals insert, select, update, delete and upsert rows, one or a whole list at once, in SQL or in words. The build checks the SQL against the tables (`doc/databases.md`).
- A database for each user: `create data source users/%user.id%`, `set data source`, `delete data source`.
- `Setup.goal` now runs: at the app's start, each step once in the app's life.
- A csv file that is read is the same table a select answers. `%t.count%` is now the column called `count` (how many rows is `%t!count%`), `%t.rows%` is gone, and `%t.headers%` is `%t!column.list%`.
- `%!db.setting.synchronous%` and `%!db.setting.open.max%`.
- `\%` in `like` writes a `%`; `like '%apple%'` stops the build.
- A cached database step with no key keeps an answer for each database.
- Not in it: transactions, events on tables, SQL from a file or a variable, other databases.

## For the architect

- `create index on users, email`, a line of "What the developer sees", still has no plang test (auditor finding 1). It changes no production code, so it doesn't hold the pass.
- Teaching still has nothing for `begin transaction`; what it builds as is not measured (auditor, "Not verified"). The page says not to expect transactions.
- Rows saved to `.csv` are written as json and read back as an empty table (auditor finding 3, in the backlog).
