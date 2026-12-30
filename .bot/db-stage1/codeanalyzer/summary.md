# db-stage1: codeanalyzer summary

**Version:** v9 (run 3). **Verdict: PASS.** Judged `ebf9e5497`. Next: tester. Full findings: `v9/report.md`.

## What this is

Run 3 of stage 1: a table's row is its own plang type, `row`, built on `dict`; a table keeps each row as an array of its
values and makes the `row` when asked.

## What was done

Read the diff, `table/`, `row/`, `column.list` and `list/this.cs`; probed edge cases; one mutation (red, reverted); ran
the bench's `db birth request` and added the rows to `Tools/Bench/record.md`. No source changed.

```csharp
// a table keeps [ "Lamp", 20 ]; the row is made at each ask
private protected override object? Read(object? slot) => Column.Row((object?[])slot!);
```

## Left

- For the architect: `where`/`foreach` slower and storage kept; a row's own properties dropped when put in a table;
  `%row% as dict` refused; the type listing says `row` has `.count : number`.
- Nits for the coder: add-column-if-absent written three times; two `Of` in `table`; `(19f)` in `SqlRowsTests`.
- Sub app birth 39 → 41 KB, parts not measured.
