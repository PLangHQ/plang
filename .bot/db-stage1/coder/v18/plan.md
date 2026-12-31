# v18: run 6, the build knows the tables

Brief: `../../architect/plan/brief-run-6.md` (decisions 141 to 152). Baseline: the gate on 74d605da5 (v17), planghost:
Modules 91 stubs + `ATeachingFileThatCantBeRead_…`, the other suites 0 red, plang 572 pass / 0 fail / 9 stale.

## Patterns
- One concept, one door: an action hands itself to `source`; the check is that door in a build.
- The value answers / a choice on the element: what a list allows says too why a statement isn't its own (`allow.Refused`).
- A birth fact, not a search: a goal's Setup is found once per folder and build.
- The first asker loads it: the build's database, and a goal's judgement (`%goal.IsCached%`).

## Shape
| What | Where |
|---|---|
| The shared check | `ISql` answers `IClass.Validate` and `IClass.Build` by handing itself to `source` |
| Setup actions | `ISetup : ISql`, on `create`, `alter`, `drop` |
| The provider's one member | `IDatabase.Schema(setup actions, source, context)` answers an `ISchema`: its tables, and what an action touches. Points 8 and 28 ask the same object |
| What a statement touches | `module/db/touch/this.cs`: tables, the four words, columns; null columns = can't say; writes itself for the `.pr` |
| The build's database | held by `Sqlite`, per build and Setup; grows with the steps, made anew when what it is asked for isn't what it has and more |
| A goal's Setup | `module/build/setup/this.cs` on `app.build`: nearest folder up, the goal of this build else its `.pr`; `goal.setup` finds the file, as at a start |
| Saved steps | `goal` is judged at the first ask of `IsCached`, not in `Merge` |
| Shown to the writer | `build.table`, asked in `Properties.goal`'s first step |

## Order
1. Probe in C#: DQS, what the authorizer says, rename a column, upsert.
2. Provider: DQS, `allow.Refused`, upsert's update, `Schema`, touch. 3. The check, the `.pr`, OutsideSetup, SetupNotBuilt.
4. Setup first, twice, changed; judgement at the goal's turn. 5. Warnings. 6. `build.table`, template, type list. 7. Run 5's leftovers.
8. Teaching, pins, measurements, gate, handoff.

Tests are written before each part and seen red.
