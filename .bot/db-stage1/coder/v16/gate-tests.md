# The gate, run 5's review fixed

`heavy ./dev.sh full` on a1e3c65b8 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with
exit 1, for the stubs and the stale tests below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,758 | 92 | 91 stubs for later runs (`Not implemented`), and `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before too |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,023 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,641 | 0 | |
| plang | 582 | 0 | 572 pass, 1 skipped, 9 stale (no .pr, in `db/setup`, `db/source` and `db/select`), as after the builder's run |

The same 92 as before the fixes. New: `AFieldTheSqlDoesntName_Stops` (insert, upsert, update; a form, a list and an empty list
in each), seen red before the fix: all three were a success.
