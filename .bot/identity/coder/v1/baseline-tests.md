# Baseline — identity at 6645fc18c (runtime2 4fb4d5043 + docs only)

C# (`./dev.sh test`):

| suite | total | failed |
|---|---|---|
| Modules | 1500 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` |
| Types | 1049 | 0 |
| Wire | 656 | 0 |
| Data | 882 | 0 |
| Generator | 191 | 0 |
| Runtime | 1513 | 0 |

plang (`cd test && plang --test`, after `./dev.sh build`): 323 total, 322 pass, 0 fail, 0 stale, 1 skipped.
