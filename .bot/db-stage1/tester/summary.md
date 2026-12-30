# tester summary: db-stage1

**Version:** v32 (run 9, judged at c036bf41e). **FAIL, tests only.**

**What this is:** plang's database module. Run 9: a build knows the app's data sources and judges each db step on the one it
may be on; upsert, row ids and the open databases as run 8's reviews asked.

**What was done:** db classes 10 clean runs (916, no new red) and 74 mutations: 61 red. No production fault. Details:
`v32/result.md`, `test-report.json`.

**Next:** coder: paste the seven tests in `v32/result.md` (no production change). The first two matter: a false green on
point 11, and an unguarded refusal of point 5.

```csharp
// the false green: data alone already gives the whole expected answer, so the union is never needed
.Goal("/ShopTables.goal", users, logWithCascade)   // only the second data source touches `log`
await Assert.That(built.Touches("/Start.goal")).Contains("\"log\"");
```
