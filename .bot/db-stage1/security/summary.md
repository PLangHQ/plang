# security summary: db-stage1

**Version:** v10 (run 6 of stage 1, 27dadf418). v1 and v2 read the plan; v3 to v9 runs 1 to 5.

**What this is:** plang's database module. Run 6: a build makes the app's tables in memory from `Setup`, checks every db
step's SQL on them, shows them to the writer, and writes in the `.pr` what a step touches.

**What was done:** read the run's C#, probed the build's database with hostile `Setup` SQL, probed the
double-quoted-text setting on an old file, ran `BuildDatabaseTests` and `BuildCheckTests`. **PASS.** Open, all low:
2 (unqualified pragma on a temp table), 5 (rows read ahead have no byte limit, run 7), 6 (REPLACE deletes unseen),
7 (a sender chooses form or list), 8 (nested views make a build slow), 9 (`.pr` `table` incomplete for join using).
Details: `v10/result.md`, `../security-report.json`.

**Next:** tester. The architect has 9: settle it before anything decides from `table`. At run 7: other data sources in a
build (whose tables are shown to whom), and a byte limit.

```plang
- select name from users where phone = @phone
/ .pr: {"table": {"users": {"read": ["name", "phone"]}}}, which describes the step and grants nothing
```
