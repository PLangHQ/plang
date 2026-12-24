# builder — never-set, v1

## What this is
The builder's side of never-set (reading a variable that was never set is an error): the plang tests' `.pr`
(part A, `6aef76aab`) and the teaching (part B, `654acf4bc`).

## What was done
Two intents, in any words:
- never set (exists, is set, is defined): `variable.exists`, then the `if` or assert reads `%!data%`.
- nothing in it (empty, blank): `isempty` in a question, null as a value (`set %x% to empty`, `phone=empty`).

Also: `foreach %words%, call CountWord item=%word%` names the loop's item and the call keeps the argument; the words
after `call` name a goal and bring in no action.

Where: `os/system/builder/llm/decider.json` (common question `variable.exists`), `llm/templates/decider{.state,1,2}.template`,
the teaching under `os/system/modules/{variable,condition,loop,goal,assert}/`. Pins re-pinned: `pick_golden.json`,
`confirm_actions_golden.json`, the condition page golden. Measure cases `ns*` and `fe*` in
`Tools/Build/measure-misbuilds.sh`; numbers in `Tools/Build/record.md`; kept runs in `~/builder-runs/ns*`.

## Code example
`if %x% is set, call Go` builds `variable.exists(Name=%x%); condition.if(Left=%!data%) { goal.call(Name="Go") }`.

## Open
- `if %x% has not been filled in` builds as never set (was isempty before). `there's no phone on %user%` builds
  `notcontains "phone"`. Both read either way.
- `if %x% is not set, set %y% = true` sometimes gets `Default=true` (the decider reads "not set").
- `tæma %karfa%`: 3 of 5.
- The three plang tests that say `is null` were not rebuilt for part B (their `.pr` from part A stands).
