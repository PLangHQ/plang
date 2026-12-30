# db-stage1: codeanalyzer summary

**Version:** v17 (run 5, third review). **Verdict: PASS, tester next.** Code `461bb9aae`. Report: `v17/report.md`
(the run-wide review is `v15/report.md`).

## What this is

Run 5 gives a program's database `update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`, and lets `insert`,
`update` and `upsert` take a whole list or a form (`Row`, with `Field`).

## What was done

- v15 failed on a silently dropped `Field` name and four shape things; all closed in v16.
- v16 failed on the cost of one of them: plang's new id was judged as a sent value. Closed in v17: it is a `long` again.
- Bench row for `461bb9aae`: insert step 40.8 KB, lists of 10,000 42.1 and 61.9 MB, as before v16.
- With the architect, not blocking: unused `Value` key, `or replace`, 137's count of reads, "has fields" on `item`.

## Code example

```
var id = write.IsNew ? await rows.Id(each, context) : null;                 // what a row brings: judged
long? snowflake = write.IsNew && id == null ? _handle.id.Next() : null;     // plang's own: bound as it is
```

## Next

Security and tester.
