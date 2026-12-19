# builder backlog (identity)

- StepsBroken on a whole-tree `plang build` (not this branch's):
  1. test/module/loop/foreach/LoopItemEndsWithTheLoop step 2 `call /module/loop/foreach/LoopItemEndsWithTheLoop`: %item% isn't in the step; loop.foreach left out (decider 0.95).
  2. test/module/variable/contextvars/basic/Start.goal step 0 `write out %!engine.Name%`: `engine` names nothing any more, the goal is probably stale.
- 10 untracked .pr from never-built goals left where they are (architect's word).
