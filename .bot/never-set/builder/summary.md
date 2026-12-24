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

## Second round (`b051c66c1`): two silent misses, accepted by the architect
- `Default` asks only about the variable being written: `if %x% is not set, set %y% = true` never gets it, 10 of 10
  (was wrong in 2 of 5).
- `variable.exists` only when the step clearly asks about the variable itself; words that could mean either ask what
  it holds. `if %x% has not been filled in` is isempty, 10 of 10 (was 0 of 5). The teaching does not quote the
  measured words.

## Open
- On `has not been filled in` the decider still scores `variable.exists` 0.78-0.90 and the writer leaves it out. At
  0.90 and up the build may challenge that. No more tuning unless a real build goes wrong (record.md would show it).
- `there's no phone on %user%` builds `notcontains "phone"` (a field: waits for the schema branch). `there's no
  phone` with no variable, and `tæma %karfa%` (3 of 5): the architect puts them in the backlog.
- The three plang tests that say `is null` were not rebuilt for part B (their `.pr` from part A stands).
