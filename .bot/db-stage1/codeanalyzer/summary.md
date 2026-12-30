# db-stage1: codeanalyzer summary

**Version:** v7 (run 2). **Verdict: PASS.** Judged `75ab9b1e3`. Next: security, then tester. Full findings: `v7/report.md`.

## What this is

Run 2 of stage 1: C# hands SQLite a statement, its values and its list, and gets a `table` whose rows are read when asked
for (`PLang/app/module/db/code/sqlite/`, `PLang/app/type/item/list/this.Open.cs`). No action yet.

## What was done

v6 failed it on two things, both now fixed with tests that go red without the fix: text from a UTF-16 database came back
garbled, and a kept statement held its last row. The other six findings are fixed or in the backlog. Bench unchanged.

```csharp
// every row lets go of its values, read whole or not
try { ...; return _row.Make(); }
finally { _row.Clear(); }
```

## Left

- One unmeasured speed idea: a plain text read with one SQLite call (`v7/report.md`).
- Run 3 has the actions, and `--debug` reading a whole table.
