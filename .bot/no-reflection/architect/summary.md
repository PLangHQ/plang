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
| 6 | An option is made from its name, its class and the type list, in one constructor that takes the old one's place. Without it a type can't wait for its first ask. That it takes a moment is known from the class, so it's no new fact | the coder's proposal, 2026-12-29; **waits for Ingi** |
| 7 | An option says that its elements are records | the architect, 2026-12-29; **waits for Ingi** |
| 8 | `Fingerprint` reads the value C# gave from the seed's class with reflection, there only. A second member on `ICodeGenerated` for one rare asker is more locked surface than it's worth | the coder's proposal, the architect's ruling, 2026-12-29 |
| 9 | The cold start is measured by the codeanalyzer, on the coder's first working state | Ingi's rule of 2025-10-25; the architect had it wrong in the brief |
