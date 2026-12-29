# no-reflection: the log

The plan is `plan/start.md`.

## 2026-12-29: planned

It came from the codeanalyzer's measurement of `allow-list`: one new option on `goal.call` costs every root app about 18 KB. Ingi asked why, and then "Using reflection???".

| # | Decision | From |
|---|---|---|
| 1 | The generator writes what an action's options are into the action. No app reflects the class for it | Ingi, 2026-12-29: "Yes", to a small branch, after seeing the constructor and the loop |
| 2 | It's loaded at its first ask, as today, never at start | the architect; the October table of all the types cost 39 to 43 ms at start |
| 3 | An option's type is looked up when somebody asks for it, and a run asks only for the options the step wrote | the architect, 2026-12-29 |
| 4 | The naming of a C# class as a plang type stays in the type list, its one owner | the architect, 2026-12-29 |
| 5 | A cache key covers an option's real value, never its `******` | the architect, by reading, 2026-12-29 |
