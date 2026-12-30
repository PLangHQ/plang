# db-stage1: codeanalyzer summary

**Version:** v19 (run 6, the build knows the tables; second review). **Verdict: PASS, tester next.** Code `95f9c3f1a`.
Report: `v19/report.md`.

## What this is

A build makes the app's tables in memory from `Setup`, checks every db step's SQL on them, shows them to the writer and
writes in the `.pr` what each step touches.

## What was done

- v18 failed on a view over a dropped table breaking the build, and on `create index`/`drop` writing `table` in the `.pr`.
  Both fixed, with the rest of v18; the tests go red without the fixes. The builder's rebuild is in.
- Small, not blocking: a column named `plang_none` makes an insert's columns unknown, which skips the upsert check (with a
  warning); `action.list.Within` belongs on the action.
- For the architect: a join with `using`/`natural` leaves names out of the `.pr` (backlog); an insert costs 4 ms in a build.
- Bench: the same as v18's code, measured in the same sitting.

## Code example

```
Setup: create table orders…; create view w as select user from orders; drop table orders
-> builds; only a step that reads w stops
```

## Next

Tester.
