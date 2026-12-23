# plain `clear %cart%` on Luna (cleanup-errors, 5 builds each, fresh, cache skip, scratch apps; raw files kept by the script: answer.txt, retry.txt, decider line)

| %cart% | built (5 builds) | how it got there |
|---|---|---|
| a list set in the step before | 5/5 `variable.set(Name=%cart%, Value=[])` | the decider offered `list.remove 0.90 (module list 0.88) (possible)` and `variable.set 0.63`; the writer's first answer was the right one in all 5, no retry |
| a dict set in the step before | `variable.set(%cart%, null)` 1, `variable.remove(%cart%)` 2, StepBroken 2 | the decider offered `variable.clear 0.96–0.98 (module variable 0.74–0.81) (possible)`, `variable.set 0.63–0.69`, in one build `variable.remove 0.97`. The writer's first answer in 3 builds was `variable.clear()` with no %cart%; Cover refused it (`%cart% is in the step but not in your answer`). The retry: `variable.set(%cart%, null)` once, `variable.clear(Name=%cart%)` twice, which does not read (variable.clear takes no Name: StepUnread) and the step was saved StepBroken |
| a goal's parameter (`call Empty cart=%items%` / `Empty` `- clear %cart%`) | `variable.remove(Name=%cart%)` 4, `variable.set(Name=%cart%, Value=[])` 1 | `variable.clear 0.90 (module list 0.52, variable 0.48) (possible)`, `variable.set 0.62`; the writer's first answer was right in all 5 (no retry), the decider's `variable.clear` 0.90 sat below a module split (list 0.52, variable 0.48) and Agree did not ask for it |

`variable.clear` is "remove all variables from the current scope" (it takes no Name), so a build of it for `clear %cart%` wipes every variable.

## The check that refused the writer's `variable.set(%x%, [])` (clear %x%, write to %y%, list, 8 builds)

Reasons given for the retry, by build: `step 1 leaves out list.query, which the decider is certain of (0.94)` (1), `does not read, in: [1] clear %x%, write to %y%: a query names at least one part: distinct, group, order, where` (3), `your answer writes "all", which the step doesn't` (1), none (3).
So: yes, **Agree**. The decider's `list.query 0.94 (module list 0.77)` was marked `(possible)` in its own line (the module is below 0.90) but the action's own 0.94 counted as certain, so a writer answer without list.query was refused. The writer's retry then wrote `list.query(List=%x%, Query={})`, which the reader refuses (a query needs a part), or `list.remove(ListName=%x%, Value=null)`, which reads and does nothing useful. The finding is that a possible module's certain action is asked for.
For the plain `clear %cart%` on a list the decider's list.remove was 0.90 (module 0.88) (possible) and Agree did not refuse the writer's `variable.set`, so the list builds went through.
