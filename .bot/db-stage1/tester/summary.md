# tester summary: db-stage1

**Version:** v28 (run 7's end, judged at d8f7d06be). FAIL.

**What this is:** data sources in a running program: a database per user, made and set up by its first write.

**What was done:** v27's two gaps are closed (both new tests go red without their lines). Broke each part of the end brief's
point 1: all held but one minor line. Found `ManyWhoComeFirst_SetItUpOnce(2)` red 16 to 30 times in 100. Details: `v28/result.md`,
`../test-report.json`.

**Next:** the coder gives the OS process one id counter (or another way to the same) and runs that test 100 times.

```csharp
// code/Sqlite.cs:30 — one for each provider, so two root apps give the same id in the same millisecond
private readonly sqlite.id.@this _id = new();
// tried: static readonly, and `Sqlite._id` at line 305 → 0 of 100
```
