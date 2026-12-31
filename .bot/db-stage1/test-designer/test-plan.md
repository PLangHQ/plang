# db, events on tables

Which row is where, and what has no test: `v2/result.md`.

# db, stage 1: what tests what

Rows are the plan's (`../architect/plan/start.md`, "Tests, stage 1"). 79 rows, each has a test.

## Plang, `test/plan/db/` (26 rows, written in words; index `test/plan/db/start.goal`)

| Rows | Folder |
|---|---|
| 1, 8, 11, 12 | `module/db/insert/` |
| 2, 3, 4, 9, 10 | `module/db/select/` |
| 5, 6, 7 | `module/db/update/`, `delete/`, `upsert/` |
| 12b, 12c, 12d, 12e | `app/type/table/` |
| 13, 14, 14b, 14c, 16d | `module/db/source/` |
| 15 | `module/db/query/` |
| 16, 16a, 16b, 16c | `module/db/setup/` |

Each `.test.goal` runs a small app beside it (`run app`), which has its own `Setup.goal`. Each app folder is built as
its own app. In 16c, `before/` and `after/` are built on their own and copied in turn over `running/`.

## C#

| Rows | File | |
|---|---|---|
| 35b (and 12b to 12e at C# level) | `PLang.Tests/Data/App/LazyDeserialize/OneBoundaryTests/TableTypeTests.cs` | real assertions, red |
| 19b, 19, 19c, 20, 18 | `PLang.Tests/Modules/App/Modules/db/SqlAllowListTests.cs` | stubs |
| 17, 17b, 17i, 18b, 18c, 18e, 20d, 35c, 35d, 31 (build) | `db/BuildCheckTests.cs` | stubs |
| 17c, 17d, 17e, 17f, 17g, 17h | `db/DataSourceStackTests.cs` | stubs |
| 20b, 20c, 21, 21b, 21c, 22, 23, 24, 24b, 24c | `db/DatabaseFileTests.cs` | stubs |
| 18d, 25, 25b, 26, 26b, 27, 27b, 28, 16 (warning) | `db/SetupRunTests.cs` | stubs |
| 29, 30, 31, 31b, 32, 33, 34 | `db/DatabaseRunTests.cs` | stubs |
| 35 | `db/ProviderTests.cs` | stubs |
| 35e, 35f, 35g, 35h, 35i, 35j | `db/SelectReadingTests.cs` | stubs |

Not written: E1 to E23 and rows 36 and up.
