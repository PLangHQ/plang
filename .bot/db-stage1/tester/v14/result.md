# Tester v14: run 4 — PASS

Judged d304f789c on planghost. Source was edited only for mutations; all reverted, tree clean, rebuilt.

## Runs
- Gate: the coder's `v14/gate-tests.md` on 44afba8dc (Modules 108 red as before, other suites 0; plang 559 pass, 0 fail).
- db classes here: 381, 107 red, none outside `baseline-failures.txt`.
- `plang --test.list=plan/db`: 36, 18 pass, 0 fail, 18 stale (later runs). No `.pr` rewritten.
- Builder v8 (its newest): nothing rebuilt, since no teaching, goal or production code changed. Agreed.

## v13's three findings: closed
| Break | Red |
|---|---|
| any db action marks a Setup step | `AStepWithTwoInserts_AddsBoth_Once`, `AnInsertInALoop_AddsEachRow_Once` |
| a build runs Setup | `ABuild_RunsNoSetup` |
| a returned connection keeps its transaction | `AConnectionThatGoesBack_UndoesItsOpenTransaction` |

## What v13 had not broken
| Point | Break | Red |
|---|---|---|
| 1 | `return 1` leaves the rest of the rows open | `OneRow_IsAllThatIsRead_AndTheConnectionGoesBack` |
| 14 | two setups are not refused | `TwoSetups_StopTheStart_AndSaySo`, `TwoSetupsThatDifferInCaseAlone_StopTheStart` |
| 14 | only a folder spelled `setup` | `Setup_Runs_WhateverItsCase` |
| (v10 fix) | an insert that adds no row answers an id | both `AnInsertThatAddsNoRow…` |
| 27 | `row.count` listed as a type's member | `TheCoresSurface_IsThePinnedOne` |
| 31 | `[Implied]` off `Sql`, all three | `ScopeTests.SqlTheStepSaysInOtherWords_IsTaken` (3 cases, Runtime) |

## Open, nothing to do now
- `ContainsInWords` looks for lowercase words only (from v13): a rebuild writing `instr(lower(name), @part)` would pass.
  A step with `contains Apple` would tell. The builder's, whenever the goal is next rebuilt.
- No coverage run: each point was broken instead.
