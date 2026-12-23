# builder — build-checks, v1

## What this is
The builder's side of the build-checks plan: ask the decider before refusing an answer over one action (stage 1), and
teach that `clear %cart%` / `empty %cart%` set the variable to null (stage 3).

## What was done
- Stage 1: `os/system/builder/BuildGoal/Start.goal` (Match answers questions, Confirm asks them), the templates
  `confirm.state.template` / `confirm.template`, pins and `ConfirmActionTemplateTests`.
- Teaching: `variable/{set,clear,remove,module}.description.md`, `set.notes.md`, `set.examples.md`, `remove.notes.md`,
  `list/{remove,module}.description.md`, `builder/llm/decider.json` (`variable.set`'s true/false). Pins re-pinned.
- Test 15: `test/plan/build-checks/`.
- Measure scripts build in two lasting apps (`Tools/Build/app.sh`), so the decider key is asked once per app. Kept
  runs are in `~/builder-runs/`. Numbers are in `Tools/Build/record.md`.

## Old teaching against new (right of built)
| Step | Old | New |
|---|---|---|
| `clear %cart%` list / dict / parameter | not 15 of 15 (plan's table) | 15 of 15 |
| `empty %cart%`, same three | `list.remove` in most after a list | 15 of 15 |
| `clear %x%, write to %y%` | 0 of 8 (before stage 1) | 8 of 8 |
| `remove %cart%` after a list | 0 of 5, silent | 4 of 5 (10 of 10 in an earlier round) |
| `remove %cart%`, nothing set | 4 of 5 | 8 of 10 |
| `clear all variables` | 5 of 5 | 5 of 5 and 10 of 10 |
| `tæma %karfa%` | 0 of 5, silent | 1 of 5 (2 broken, 2 silent) |
| the other steps of misbuilds-luna | 41 of 42 (plan) | 48 of 48 |
| the permission step, final words | stage 1: every build right | 19 of 20 |

## Since the first handoff
- A refused answer goes to the step-fixer only on `StepsRefused` or `ElseWithoutIf`; any other error ends the goal's
  build (`Start.goal` `Compile`).
- `list/query.notes.md`: a query of a list written in the step leaves its answer in `%!data%`, not refused.
- Test 15 asserts the variable still exists after each clear, and has an `empty %cart%` case (the auditor).
- The 6 tests in `module/llm` ran live (`--test.setting.llm=live`): 6 pass. None of them asks the decider.

## Code example
`- clear %cart%` builds `variable.set(Name=%cart%, Value=null)`.

## Open
- `tæma`: was 3 of 3 before `variable.set`'s "true" was narrowed; the narrowing is what keeps `remove` right.
- Permission miss: `on.event` never offered by the decider's module question, so nothing was asked.
- Decider asks in the teaching rounds were not counted (debug shows no decider calls).
- Plan indexes (`test/plan/{item-doors,identity}/start.goal`) draw `GoalNotFound` warnings on build; not run to check.
