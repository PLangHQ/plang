# Baseline, HEAD 3ef39a7a2, before any change

| Suite | Total | Failed |
|---|---|---|
| Modules | 7231 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1311 | 0 |
| Wire | 714 | 0 |
| Data | 978 | 0 |
| Generator | 207 | 0 |
| Runtime | 1679 | 0 |
| plang --test | 567 | 0 (566 pass, 1 skipped, 0 stale) |

The one red takes a file's read right away, which most likely doesn't bind here because the container runs as root.
