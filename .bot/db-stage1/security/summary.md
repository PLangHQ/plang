# security summary: db-stage1

**Version:** v15 (run 9, d9a8ef156). v1 and v2 read the plan; v3 to v14 runs 1 to 8.

**What this is:** plang's database module. Run 9: a build knows the app's data sources and checks each db step on them,
with each database made in memory; upsert and row ids, and the open databases as a type of their own.

**What was done:** the changed code read and probed. **PASS** (no critical, high or medium). 15 and 16 are fixed. A build
opens no file, and the run's gate refuses a data source path into an app's stores.

- **17, low, open:** a new id another's row has by chance is dropped silently (`insert or ignore`, a false `where`).
- **18, low, open:** the build takes a data source path the run refuses. Backlog.
- Low, older: 2, 6, 7, 8, 9, 12, 13, 14.

Details: `v15/result.md`, `../security-report.json`.

**Next:** nothing for the coder. The tester runs as planned; docs and the auditor aren't in this run.

```plang
- create data source users/%user.id%, path shared.db, setup goal UserTables   / refused now
```
