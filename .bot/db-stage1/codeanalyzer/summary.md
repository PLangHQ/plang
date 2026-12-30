# db-stage1: codeanalyzer summary

**Version:** v15 (run 5). **Verdict: FAIL, fix: coder.** Code `4321eff3f`. Full findings: `v15/report.md`.

## What this is

Run 5 gives a program's database `update`, `delete`, `upsert`, `query`, `execute`, `alter` and `drop`, and lets `insert`,
`update` and `upsert` take a whole list or a form (`Row`, with `Field` naming which field each `@name` takes).

## What was done

- Read `module/db` whole; probed with throwaway C# tests (removed).
- **To fix:** a `Field` name the SQL doesn't have is ignored, so the column is silently not written.
- Small: names (`next`, `property`), `row.list.Path` re-derives the field's text, `object? id` union, the empty database
  built twice.
- **Architect:** `or replace` deletes rows no list is asked about; 137's count of reads lets an unread list pass; whether
  an unused `Value` key is refused; "has fields" wants a member on `item` (locked).
- Bench: new part `list`. A row from a list is 7.5 µs and 4.3 KB (SQLite 0.8 µs); an `update` step 52 µs.

## Code example

The silent drop:

```
db.update(Sql="update users set name = @name", Row=%form%, Field={"name": "nm", "email": "nm"})   // email: nothing, no error
```

```
BENCH_DB=list <bench binary> db root     # update, a list, a list into two foreign keys
```

## Next

The coder fixes 1 (and 2 to 5) with a test seen red; then security and tester.
