# tester v2 — PASS, the whole gate at 2f8a7c529

`./dev.sh full` on the head and on the parent fd2306a4c.

| | head | parent |
|---|---|---|
| Modules | 6366, 1 red | 6230, 1 red |
| Types | 1108 | 1108 |
| Wire | 698 | 698 |
| Data | 986 | 983 |
| Generator | 205 | 205 |
| Runtime | 1605 | 1605 |
| plang | 423: 422 pass, 1 skipped | 407: 406 pass, 1 skipped |

- The one red, both sides: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root).
- plang with the llm live: 423, 422 pass, 1 skipped. The key is in neither log.
- v1's two findings are fixed: the assert test asks for the check's words; a run leaves no files.
- Removed test names against the parent: two goal-channel `%message%` tests. The others that show as removed lines
  still exist in a new shape.

## Not run
Faults on decisions 25 to 31 (not asked; 28 was the codeanalyzer's), coverage, the C# skipped counts against the parent.
