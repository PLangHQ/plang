# tester summary: db-stage1

**Version:** v27 (run 7 of stage 1 and its end, judged at 50605c741). FAIL.

**What this is:** data sources in a running program: a database per user, made and set up by its first write.

**What was done:** broke each numbered point of both briefs and saw the db C# tests go red. Two have a part no test holds:
a goal called *in parallel* on another actor (15), and a step under a running setup that names that database (24). No bug.
Details, the table of breaks and the three tests (each seen red with its line broken, green without): `v27/result.md`,
`../test-report.json`.

**Next:** the coder adds the three tests.

```csharp
await program.Goal("/Log.goal", In("users/5", Line("event")));   // names the database being set up
await program.AfterEachStep("/Log");
await (await program.Run(In("users/5", Line("own")))).IsSuccess();
```
