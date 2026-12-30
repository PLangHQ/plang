# db-stage1: codeanalyzer summary

**Version:** v18 (run 6, the build knows the tables). **Verdict: FAIL, coder next.** Code `e0e2dee14`. Report:
`v18/report.md`.

## What this is

A build makes the app's tables in memory from `Setup`, checks every db step's SQL on them, shows them to the writer and
writes in the `.pr` what each step touches.

## What was done

- Blocking: (1) a view over a dropped table makes `build.table` and the db steps fail; behind it, a failed column rename is
  read as "the SQL names no column", so a non-unique upsert would build. (2) Point 22: `create index` and `drop` write
  `table` into the `.pr`.
- Same round: the build finds an action's allow list a second way (by name and type); a few names; `Holds`/`Is`; one 5 s
  limit for all of `Setup`.
- Bench: insert, select by id and lists as before; root birth 2227 to 2248 KB against the parent.
- The builder's part is otherwise right; `columnschange`'s setup is rebuilt after (2).

## Code example

```
Setup: create table orders…; create view w as select user from orders; drop table orders   -> the build fails on db steps
```

## Next

Coder. The builder's part is only the rebuild of `columnschange`'s setup.
