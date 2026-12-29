# Security v3 — db-stage1 run 1, as built

Judged: a9b0eaef1. **Pass.** No critical, high or medium open. Nothing in a program reaches the connection yet
(no action), so what is below is for runs 2 and 3 and for events.

Method: read the code, then a throwaway C# probe against the bundled SQLite (3.53.3, planghost), not committed.
`scripts/semgrep-scan.sh` was not run: semgrep isn't installed here. The full suite was not re-run (the coder's gate).

## Held

- Under `select`, `query`, `create`: attach, detach, vacuum, vacuum into, begin/commit/savepoint/rollback,
  setting pragmas, analyze, temp tables and views, virtual tables, triggers, create-as-select,
  `explain` of a drop or delete, `load_extension`, writes to `sqlite_master`: refused.
- A list is set before prepare and before step, `nothing` in between. SQL after a NUL is counted as a second statement.
- `sqlite_dbpage`, `dbstat`, `sqlite_stmt`, `bytecode` are not in the bundled build.
- A view or default made under `create` that calls `load_extension` or `fts3_tokenizer` is accepted, and fails when used.
- The callback is held by the connection; a failed setting closes it unused.
- `table` from a csv: rows are admitted only with its columns, `!count` on an unopened file goes through the
  reference's own gated read, 40,000 columns add in 8 ms. `or`/`Of`: nothing for security.

## Findings (all low, all latent)

**1. One connection can have two holders** (`connection/list/this.cs`, seen in the probe: dispose, take, dispose,
take gives the same object twice). Also a disposed connection still runs. The list in force is a field on the
connection, so two holders on two threads can run one statement under the other's list: decision 64 broken.
No caller today. Put off to run 2 by the brief. **Becomes high there** if not fixed before actions run: the fix is that
what `Take` hands out is dead once disposed (a lease of its own each time), not a check in the pool.

**2. `temp` is reachable** (for events, decision 86):
- `query`: `pragma table_list` lists temp tables by name and `pragma temp.table_info(x)` describes one. Random
  names don't help if they can be listed.
- `select` and `query`: SQLite names no database for a read of no column, so `select count(*) from hidden` and
  `select 1 from hidden` pass, and `IsMain` takes "none" as main. A yes/no per question on how many rows.
Fix, with events: the pragmas only when the database is `main` or the name they're given is not a temp one
(`pragma main.table_list`; not tried). For the count, unguessable names that can't be listed are enough.

**3. Nothing stops a running statement.** `with recursive r(x) as (select 1 union all select x from r) select * from r`
under `select` runs for ever, on the caller's thread (read, not run: there's no progress handler and no interrupt).
The plan says a step's time limit and cancel stop it: run 2. A value may be 100 MB (`randomblob(99000000)` ran).

## Notes for run 2

- The refusal of the setup-steps table must go on the table's name whatever the column, `""` included (finding 2).
- `Run` sends `sql.RawText`; a value that leaves the program asks `View.Send`.
- Functions are refused by two names, not allowed by name. None in this build reaches a file. A provider that
  registers its own function has to revisit `IsPlain`.
- SQLite's words in `--debug` can hold literals from the SQL.
