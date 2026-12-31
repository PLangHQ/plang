# security summary: db-stage1

**Version:** v19 (events on tables, 08506d104). v1 and v2 read the plan; v3 to v18 runs 1 to 11.

**What this is:** plang's database module. This run adds events on tables: a goal runs before or after rows of a table
are inserted, updated, deleted or selected. A `before` event is what guards a table.

**What was done:** **FAIL**, fix: coder.

- 23 (high, new): `insert or replace` / `replace into` rewrites a row past a `before update`, silently. The guard in
  `PLang/app/module/db/code/sqlite/hook/` covers `before delete` only.
- 24 (low, new): `set rowid =` goes past a `before update` of the column `id`.
- 25 (low, new): a text changed between two invalid UTF-8 values starts no `after update`.
- `before delete` held against every way tried; no path for one user's rows to another's event.
- Older lows still open: 2, 6, 7, 8, 9, 12, 13, 14, 17, 21, 22.

Details: `v19/result.md`, `../security-report.json`.

```plang
- before name in users is updated, call CheckName
- execute "insert or replace into users(id, name) values (1, 'Bjorn')"   / CheckName never runs
```

**Next:** coder (23, and 24 with it), then security again on the fix.
