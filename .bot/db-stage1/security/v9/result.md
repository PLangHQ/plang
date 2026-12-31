# Security v9: run 5 of stage 1. PASS (judged 50ffd8f04, planghost)

No critical or high. Nothing for the coder or builder to redo.

## Tried, and held

A throwaway test ran these through the real connection and each action's list, then was deleted.

| Brief's point | Result |
|---|---|
| First write allowed, next not: `with`, `returning`, a view with `instead of` triggers | refused under update, insert, upsert, delete |
| Marks table through execute, update, upsert, alter, drop, query, a view over it, `returning` | refused, also to the tests' allow-everything list |
| `snowflake()` in a `default` or `check` | refused; views and triggers are tested |
| `query`: `table_list`, `foreign_keys`, `explain delete`, `temp.` schema | refused |
| `attach` under execute | refused |
| A sent row with `%secret%` as text, from a file or json | saved as that text, never read as a variable |
| A sent key holding SQL | goes nowhere |

Foreign keys off: read, not broken by me. `handle.Release` is the one way back to the pool and keys it again after the
rollback; a connection still unkeyed is closed (`connection/list` `Add`). The cancel and hand-back tests are green.

## Findings, all low

- **6, wider.** `update or replace` under `db.update`'s list deleted the row in the way, and `on delete cascade` its
  order, with nothing said. SQLite doesn't ask its authorizer about REPLACE. The SQL is the step's, never a sender's.
  The coder raised it for the architect (question A).
- **7, new.** Whoever sends a `%form%` decides whether it is one row or a list of any length.
- **2, what is left.** `pragma table_info(x)` with no schema answers a temp table. There are none yet.
- **5** unchanged (run 7).

## For the architect, not findings

A trigger of the action's own verb may write another table (`delete` under `delete`). Only a file somebody gave has one,
so it belongs to run 7. An unused key in `Value` is ignored (coder's note), so SQL that lost its `where` takes every row.

## Tests

Green: DatabaseRunTests 28, ListAndForm 32, RowWrite 58, SetupChange 36, SqlStatement 55, SqlConnection 26, SqlGate 3.
Red: SetupRunTests 3 of 47 and SqlAllowListTests 5 of 131, all `Not implemented` (later runs). semgrep isn't installed.
I did not run the full sweep or the plang tests; the coder's gate is `coder/v17/gate-tests.md`.
