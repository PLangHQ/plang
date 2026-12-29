# Baseline: option-read at 181c027bd, 2026-12-28

`./dev.sh test` and `plang --test`, before any change. Logs are kept in the container as `/tmp/base_<Suite>.log` and `/tmp/base_plang.log`.

| Suite | Total | Failed |
|---|---|---|
| Modules | 6817 | 1 |
| Types | 1112 | 0 |
| Wire | 698 | 0 |
| Data | 987 | 0 |
| Generator | 205 | 0 |
| Runtime | 1650 | 0 |

The one red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (the container runs as root).

plang tests: 483 total, 482 pass, 0 fail, 0 stale, 1 skipped.
