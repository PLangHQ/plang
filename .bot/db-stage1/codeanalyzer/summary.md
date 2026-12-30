# db-stage1: codeanalyzer summary

**Version:** v8 (run 2). **Verdict: PASS.** Judged `55f75d782`. Next: tester. Full findings: `v8/report.md`.

## What this is

Run 2 of stage 1: C# hands SQLite a statement, its values and its list, and gets a `table` whose rows are read when asked
for (`PLang/app/module/db/code/sqlite/`, `PLang/app/type/item/list/this.Open.cs`). No action yet.

## What was done

v7 passed the production code. The tester then failed the tests (two that couldn't fail, four behaviours with none) and
the coder fixed only tests. v8 broke the code under each new test and saw it go red. Production is unchanged, so the
bench wasn't run again.

```csharp
// what a row weighs, by what the asking thread makes: 540 B shared, 1,500 B with positions of its own
await Assert.That(row).IsBetween(200, 820);
```

## Left

- Nit: `SqlConnectionTests.cs:177` `Seconds` is a count of numbers.
- One unmeasured speed idea: a plain text read with one SQLite call (`v7/report.md`).
- Run 3 has the actions, and `--debug` reading a whole table.
