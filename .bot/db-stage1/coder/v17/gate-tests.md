# The gate, run 5's second review fixed

`heavy ./dev.sh full` on 74d605da5 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with
exit 1, for the stubs and the stale tests below. The same counts as v16.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,758 | 92 | 91 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before too |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 582 | 0 | 572 pass, 1 skipped, 9 stale (no .pr) |

`BENCH_DB=list` and `step`, run once before the commit on the same source, no row in `record.md`: 42.1 and 61.9 MB for the
two lists, 40.8 KB an insert step, 5.9 KB without a `Value`, 419.5 MB for the loop of 10,000.
