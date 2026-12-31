# codeanalyzer v23 plan: db-stage1 run 7, after security v11

Diff 4e8c00e37..24be478b6: `action.Fingerprint`, `module/db/source/list`, `DataSourceStackTests`.

1. Read the changed files whole; compare `Part`'s choice of data source with the one the action makes.
2. `DataSourceStackTests`, then announced mutations on each new guard.
3. Bench part `db` against the v22 rows (same machine): the db step path changed (`Of`).
4. The coder's gate is on this code: no second full run.
