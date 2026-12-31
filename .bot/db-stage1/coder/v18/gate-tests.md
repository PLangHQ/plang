# The gate, run 6

`heavy ./dev.sh full` on 34b71df42 (planghost), analyzers on, no build error. Only `.bot/` changed after it. It ends with
exit 1, for the reds and the stale tests below.

| Suite | Total | Red | Which |
|---|---|---|---|
| Modules | 7,829 | 72 | 70 stubs for later runs (`Not implemented`), and the two below |
| Types | 1,223 | 0 | |
| Wire | 701 | 0 | |
| Data | 1,024 | 0 | |
| Generator | 205 | 0 | |
| Runtime | 1,638 | 0 | three cases moved to `BuildStepTests` |
| plang | 582 | 0 | 572 pass, 1 skipped, 9 stale (no .pr) |

- `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`: red before too.
- `NoBuiltGoalIsRefused`: it walks every `.pr` in the repo folder, and names five, all in `scratchdb/`, my untracked throwaway
  app in this container ("built, and not walked"). It isn't in the commit. Not seen green without the folder, since I was
  refused leave to delete it; it was green in the last gate.

## Seen red first

Broken in turn, each reverted: 3 (both halves), 4, 5, 9, 10 (both halves), 11, 12, 13, 14, 15, 16, 17, 18, 24, 25. Two finds:
the test for 12 passed with the check off, since its SQL lacked `returning id` and an older refusal took it (its SQL has it
now); and `and m.name <> @name` in `schema.Pointing` did nothing (30), since the table is gone when it is asked, so it went.
That leaves 30's test guarding that nothing is said, with no line of its own to break.
