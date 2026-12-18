# codeanalyzer v15 — fd722dda5 (decision 104), at the pulled identity head

Verdict: **PASS**.

- Only `data.EnumerateItems` changed in production (`data/this.cs`, 9 lines); `variable/set.cs` is untouched (its `unread` still asks `IsFinal`: the v14 notes on set stand, not this commit's). `HasRaw`/`RawUntouched` stay gone.
- The comment says "Temporary: a type check in data, until each type's foreach is async and the value answers its own walk" — it names no file; the backlog entry ("Each type's foreach is async", `.bot/architect/backlog.md:59`) carries the pointer. Minor: name the backlog entry in the comment.
- `ForeachListAlreadyReadTests` pins the laziness (a list already read, the loop sets `%b%` while handling the first item, the second reads it). Mutation (announced, reverted, `git status` clean): `is source` → `!IsFinal` → `AListAlreadyRead_EachItemIsReadWhenTheLoopReachesIt` red; green restored.
- A file reference not yet read (a `content`, IsFinal false, no source) walks as one item again, as before v13. Reliance search: the foreach callers in production are `module/loop/foreach.cs:103` and `llm/code/OpenAi.cs:812`; the goals' foreach (`os/system/builder/Build.goal:16`, `BuildGoal/Start.goal:14`) walk goal lists; no test or goal in `test/` walks a file read as a collection; `plang --test` and the C# sweep are green. Nothing relies on v13's read-a-file foreach.
- The `is source` in data is the same type check v13 flagged, now deliberate and marked: not re-raised (tracked: backlog "each type's foreach is async").

## Sweep
Modules baseline red only; Types, Wire, Data (881), Generator, Runtime green. `plang --test` 324 / 323 / 0 fail / 1 skipped. Bench not run: load 9.
