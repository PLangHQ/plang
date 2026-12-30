# db-stage1: codeanalyzer summary

**Version:** v14 (the database's bench, decision 126). **Verdict: PASS.** Code `2e22711a3`. Full findings: `v14/report.md`.

## What this is

Stage 1 gives a program a database of its own. This task wrote the bench that says what it costs, so run 5 is compared with
run 4.

## What was done

- `Tools/Bench/mode/db/` rewritten: a program in a folder with a database in a file, each number beside SQLite alone.
  `run.sh` writes five db tables; `record.md` has six runs and the noise bands. Only `Tools/Bench/` changed.
- Most of an insert step is building `Value` (82 µs and 41 KB, 20 µs and 6 KB without).
- A goal that takes the first of 100,000 rows reads all of them at its end.
- Held memory grows with requests outside test mode (the settings store's pool per app); the runtime2 base does too.
- A root app's +48 KB: ~10 KB per action class, ~100 B per plain class.

## Code example

```
BENCH_SKIP="build sweep ptest birth request" Tools/Bench/run.sh      # the db part alone
BENCH_DB=step|request|start|table  <bench binary> db root            # one part of it
```

## For the architect

- The held-memory growth: fix or backlog.
- Run 4's birth/request growth needs its reason in the decisions before the merge.
- Whether a goal should read a select's unasked rows at its end.
- Security's low from run 4 (rows read ahead have no byte limit) is still open.
