# security summary: db-stage1

**Version:** v18 (run 11, d5fbe0d91: runtime2 merged, two refusals). v1 and v2 read the plan; v3 to v17 runs 1 to 10.

**What this is:** plang's database module. Run 11 merges runtime2 (encryption, signing), refuses at build a data source
name the step doesn't say, and refuses at run an encrypted value given to a database.

**What was done:** **PASS**.

- 20 (medium) fixed.
- 22 (low, new): the name check is a substring match, so `data` passes on a step saying "database" or "data source".
  Backlog.
- Older lows still open: 2, 6, 7, 8, 9, 12, 13, 14, 17, 21.

Details: `v18/result.md`, `../security-report.json`.

**Next:** tester, then auditor and docs.

```plang
- select price from sale, in data source stock     / an answer with Source="data" still builds (22)
```
