# security summary: db-stage1

**Version:** v17 (run 10, the last of stage 1, 42800bea2). v1 and v2 read the plan; v3 to v16 runs 1 to 9.

**What this is:** plang's database module. Run 10: the words the llm is taught for data sources and `where`, the last plang
tests, `goal.IsCached` as one member, and a build that refuses what the run refuses in a `create data source`.

**What was done:** **PASS** (no critical or high).

- **20, medium, open, for the coder:** the build takes a `Source` the step's words don't say. Only the teaching stops it.
- **21, low, new:** a renamed data source with a path builds, and no start gets past it. Backlog.
- 18 and 19 fixed. Low, older: 2, 6, 7, 8, 9, 12, 13, 14, 17.

Details: `v17/result.md`, `../security-report.json`.

**Next:** the coder for 20 (or the architect moves it to the backlog), then the tester.

```plang
- set data source shop
- delete from notes where id=%id%     / Source=data from the llm builds, and deletes in the program's own database
```
