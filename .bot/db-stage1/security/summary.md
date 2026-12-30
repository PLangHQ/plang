# security summary: db-stage1

**Version:** v16 (run 9, dfc1e5172). v1 and v2 read the plan; v3 to v15 runs 1 to 9.

**What this is:** plang's database module. Run 9: a build knows the app's data sources and checks each db step on them,
with each database made in memory; upsert and row ids, and the open databases as a type of their own.

**What was done:** v15 passed run 9. v16 read what came after (coder v33: a setup goal is a file's own goal in the build
too, and the tester's tests). **PASS** (no critical, high or medium).

- **19, low, new:** the build takes `setup goal x/../ShopTables`, the run refuses it. Corrects a claim in v15.
- **17, 18, low, open:** left for the backlog by the coder.
- Low, older: 2, 6, 7, 8, 9, 12, 13, 14.

Details: `v16/result.md`, `v15/result.md`, `../security-report.json`.

**Next:** nothing for the coder. The tester runs on v33; docs and the auditor aren't in this run.

```plang
- create data source shop, setup goal x/../ShopTables   / builds, and the start refuses it
```
