# security summary: db-stage1

**Version:** v11 (run 7 of stage 1, 32bb57450). v1 and v2 read the plan; v3 to v10 runs 1 to 6.

**What this is:** plang's database module. Run 7: a program has more than one database (`create data source`,
`set data source`), one for each user, made and set up by the first write.

**What was done:** read the run's C# (source list, pool, folder, medium, setup), ran two temporary C# probes, removed
after. **FAIL.**

- **10, high:** `cache` with no key doesn't know the data source, so one user gets another's rows.
- **11, medium:** after a user's folder is deleted, writes answer success and are lost; reads still give the old rows.
- Low: 2, 6, 7, 8, 9, 12, 13. 5 is fixed.

Details: `v11/result.md`, `../security-report.json`.

**Next:** coder for 10; architect for how the action asks the db module, and for 11. Then security again, then tester.

```plang
- set data source users/%user.id%
- select one product from orders, cache 5 minutes   / user 6 gets user 5's row
```
