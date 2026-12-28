# tester v1 — PASS (e15bc0576)

`./dev.sh full`: C# 11,349 run (Modules 6697, Types 1112, Wire 698, Data 987, Generator 205, Runtime 1650), 1 red:
`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (root). plang 467: 466 pass, 1 skipped. llm live: the
same. The key is in neither log.

## By hand
Built by plang-builder from my goal (cache skipped), run by me.
- `add 'Bob' to %names%` → `list.add`; prints `["Alice","Bob"]`.
- `add 'Dave' to %names%` in a called goal → `list.add`; prints `["Alice","Bob","Dave"]`.
- `add 'Carol' to 'log.txt'` → `file.append`; the file holds `Carol`.

The new test `AddInACalledGoalIsAList` is built as `list.add` and asserts the value.
