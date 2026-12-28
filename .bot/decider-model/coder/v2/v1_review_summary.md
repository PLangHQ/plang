# Review of v1 (codeanalyzer v1, FAIL, judged at ea027a1cc)

Production code matches the plan. What failed:

1. `ASavedModel_IsReadBack` guarded nothing: it read from the same app, in memory, so it stayed green with `[Store]` taken off `Model`. `ASavedKey_IsReadBack` (older) had the same shape.
2. Stale lines in touched docs: `Decide.code.md` (three paths, the step table, line numbers, no stage 3) and `code-modules.md` (`TypeSafe.cs:31`, `app.RunGoalAsync`).
3. The coder's summary did not give the gate's counts.
