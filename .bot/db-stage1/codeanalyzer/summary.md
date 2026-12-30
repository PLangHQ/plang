# db-stage1: codeanalyzer summary

**Version:** v16 (run 5, re-review). **Verdict: FAIL, fix: coder.** Code `cee4f4780`. Findings: `v16/report.md`
(v15's run-wide review: `v15/report.md`).

## What this is

Run 5 gives a program's database `update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`, and lets `insert`,
`update` and `upsert` take a whole list or a form (`Row`, with `Field`).

## What was done

- v15's five findings are closed (`FieldUnread`, names, field text, one kind of id, one empty database). Builder: nothing.
- **To fix:** plang's own new id is now a `Data` sent through `View.Send`: +600 B per insert step, +1 KB per list row,
  list of 10,000 about 20% slower. My v15 #4 asked for one kind of id; that caused it.
- With the architect: unused `Value` key, `or replace`, 137's count of reads, "has fields" on `item` (locked).

## Code example

```
// now, per row
var id = write.IsNew ? await rows.Id(each, context) ?? new data.@this("id", _handle.id.Next(), context: context) : null;
// wanted: a row's own id stays a data (judged); plang's next stays a long, bound and answered as one
```

## Next

The coder fixes it (`BENCH_DB=list` and `step` read v15's bytes: 42.1 MB, 40.7 KB); then security and tester.
