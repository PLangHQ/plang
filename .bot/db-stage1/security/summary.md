# security summary: db-stage1

**Version:** v14 (run 8, 298c996c8). v1 and v2 read the plan; v3 to v13 runs 1 to 7.

**What this is:** plang's database module. Run 8: row ids two programs don't share, memory decides how many databases are
open, and `delete data source`, which asks the person first.

**What was done:** the changed code read and probed. **PASS** (no critical or high). Nothing a step or an event sets answers
the question, and a link in the way deletes nothing elsewhere.

- **15, medium, open:** a data source with a variable in its name and a `path` is one file for all values;
  `delete data source users/5` asks about one and deletes all. Fix in `source/list/this.cs` `Add`.
- **16, low:** an upsert `on conflict do update` with no column overwrites a row when a new id is taken.
- Low, older: 2, 6, 7, 8, 9, 12, 13, 14. 10 and 11 are fixed.

Details: `v14/result.md`, `../security-report.json`.

**Next:** coder: 15 (16 is a line in an error message, and run 9's teaching). The tester's review runs as planned.

```plang
- create data source users/%user.id%, path shared.db, setup goal UserTables   / should be refused
```
