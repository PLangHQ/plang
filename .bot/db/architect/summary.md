# db: the log

The plan is `plan/start.md`. A draft: being talked through with Ingi, nothing is built. Built on planghost.

| # | Decision | From |
|---|---|---|
| 1 | The database module is the first of the new modules, the web server after it; both on planghost, with a builder there | Ingi, 2026-12-28: "We can start with DB module first, it's fine" |
| 2 | v0.1's concept and none of its code | Ingi: "The code in 0.1 is absolutely horrible, but the concept is good" |
| 3 | The SQL is checked at build, for SQLite in a database in memory; setup files are part of it | Ingi: "We validate the SQL on build using DB local SQLite in memory. We need to do the setup files" |
| 4 | The columns of a table can be asked for, and other databases can be used: SQL Server, MySQL, MariaDB, Oracle | Ingi: "We need to be able to query which columns are in the tables, and most important ... other databases" |
| 5 | Each database's provider checks its own SQL | Ingi: "Each database needs to know how to validate the SQL statement" |
| 6 | A step can name its data source. A database for each user is the pattern plang recommends, never a requirement | Ingi: "it needs to be able to find that data source" |
| 7 | `select`, `insert`, `update`, `delete` are actions, `query` and `execute` take other SQL | Ingi: "it's very well defined which is select, which is update, and so on" |
| 8 | `create`, `alter`, `drop` are actions | Ingi: "create, alter, and drop is the right actions" |
| 9 | `Setup.goal` is the data source `data`, and `data` is the default. The name of a data source is its folder under `.data/.db/`, or a path is given | Ingi |
| 10 | `set data source …` holds for what comes after it. That it holds for its goal and the goals of the same file it calls, not for other files, is the architect's | Ingi: "at the top we would say set the data source ... and then after that it just uses that one"; the architect, told to Ingi |
| 11 | A transaction ends with its goal, and can be over several data sources | Ingi: "When the goal ends, it should end the transaction" |
| 12 | Over several SQLite files the fast mode is used, though a crash in the middle of a save can leave one file without it. The docs say so | Ingi, asked: "Yes, it should be fine" |
| 13 | The step says what is meant, and the builder writes the SQL: `select everything from user where the age is larger than 10` | Ingi: "the builder should fix the SQL from the user" |
| 14 | `upsert` is an action, a whole list is inserted at once, `return 1` with one column is the value, and the rest under "What v0.1 has that was missing here" | the architect, told to Ingi |

## Replaced

| What | By | |
|---|---|---|
| "The build connects to the developer's test database" as a rule of the module | 5 | it's one way a provider can do it |
| `db.execute` for create, alter, drop and index | 8 | |

## Open

- Does `update` or `delete` that changed no row stop the step? Asked; my suggestion is `update` yes, `delete` no.
- Which other database first.
