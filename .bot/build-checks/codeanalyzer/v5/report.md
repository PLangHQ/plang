# v5 — build-checks 2b8713349 (decisions 28, 29)

Verdict: **PASS**.

- **29:** each of the four loops, made endless on its own, turns a row of `AnEventThatUndoesTheWriteEachTime_EndsIt` red (bare `Ensure` 3, path `Set` 1, path `Ensure` 1, `Change` 1). The two `while (true)` left in `list/this.cs` run no program code.
- **28:** a null plang answers is refused by name and nothing bound, by the bare and the path routes; a null the program set takes the write (`PlangsOwnNullTests` 11, `NullBirthTests` 33 green).

## Note, older than the branch (the same copy is at 0ea52f1b5)
A plang-own name that is **not** null is still copied into the program's memory by `Ensure` before the write fails, and stays: after `add "x" to %Now%; on.error(Ignore=true)` (also `set %Now.zz% = 1`, `add 1 to %Now.zz%`) `%Now%` is bound and answers the same moment 1.1 s later (probed). 28 refuses the null case only.
