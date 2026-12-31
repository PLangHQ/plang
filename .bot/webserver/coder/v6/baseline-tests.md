# Baseline for run 2

The last gate, `./dev.sh full` on `c8c116565`. Since then only reports and a bench row have been committed, so it was not run again.

| Suite | Total | Red |
|---|---|---|
| Modules | 7391 | 70: run 2's 68 stubs (by name in `../v3/result.md`), `AListOfAddresses_TakesOneFromAVariable`, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types, Wire, Data, Generator, Runtime | 1311, 714, 990, 207, 1681 | 0 |
| plang --test | 598 | 0 (581 pass, 1 skipped, 16 stale: not built yet) |
