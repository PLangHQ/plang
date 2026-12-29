# Baseline, 9519d5832 (before any change)

`heavy ./dev.sh test --force`, then `heavy ./dev.sh ptest`, in the coder's container.

| Suite | Total | Failed |
|---|---|---|
| Modules | 7288 | 149 |
| Types | 1221 | 0 |
| Wire | 701 | 0 |
| Data | 1006 | 22 |
| Generator | 205 | 0 |
| Runtime | 1658 | 0 |
| plang | 568 | 0 failed, 541 pass, 26 stale, 1 skipped |

- Modules: 148 are test-designer's stubs under `Modules/App/Modules/db/`. The one other is
  `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, red before this branch's code.
- Data: all 22 are `TableTypeTests`.
- plang: the 26 stale are `test/plan/db/`, none of them built.
