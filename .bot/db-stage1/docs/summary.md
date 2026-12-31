# db-stage1, docs

**Version:** v36 (run 11). Detail in `v36/result.md`.

## What this is
Stage 1 of the `db` module: SQLite in plang. The docs pass is the last step before the architect merges into runtime2.

## What was done
- `doc/databases.md` written anew for goal writers; `os/system/modules/db/start.md`; `Documentation/v0.2/database.md` for contributors.
- Files content moved to `doc/files-and-permissions.md`; `doc/` start, modules, caching, settings and verify brought up to date.
- Character proposals: both already in place or replaced. `CLAUDE.md` unchanged.
- Verdict PASS. Not merged.

## Code example
```plang
- create data source users/%user.id%, setup goal UserTables
- set data source users/%user.id%
- insert into orders, product=%product%
```

## Open
For the architect: no plang test for `create index`; `begin transaction` not measured; `.csv` save of a table.
