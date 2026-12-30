# tester summary: db-stage1

**Version:** v30 (run 8, judged at 4f7110683). PASS.

**What this is:** plang's database module. Run 8: row ids two programs don't share, memory decides how many databases
are open, and `delete data source`, which asks the person first.

**What was done:** ran the db classes (222 green, 39 repeats), `ManyWhoComeFirst_SetItUpOnce` 100 times (0 red; v28's
finding is fixed), and 46 mutations: 41 red, 1 that can't be seen, 4 unguarded. Details: `v30/result.md`,
`../test-report.json`.

**Next:** coder: four small tests (no production change), and security's 15.

```csharp
// what a missing test looks like: count 1000, memory short, one opened → one closed
Over(opened: 1, count: 1000, free: -1) == 1
```
