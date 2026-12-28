# decider-model, builder v2: result

The coder's edits to `Decide.code.md` match the source where checked (steps and line numbers, the C# paths, the data flow).
Two things were still stale and are fixed:

- The "Open" known issue is gone. `BuildGoal/Start.goal`'s `if %goal.IsCached%, return %goal.Cache%` is built in the
  committed `start.pr` as `goal.return`, and `system/error/Show.goal`'s step is now written in formal. The same two
  goals in their old words were not built again.
- The LLM cache key also hashes top-p and the token limit.

Markdown only: no tests and no build run for this commit. The key proof was not re-run: no production code and no
`.pr` changed since it passed.
