# builder backlog (identity)

- StepsBroken on a whole-tree `plang build` (not this branch's):
  1. test/module/loop/foreach/LoopItemEndsWithTheLoop step 2 `call /module/loop/foreach/LoopItemEndsWithTheLoop`: %item% isn't in the step; loop.foreach left out (decider 0.95).
  2. test/module/variable/contextvars/basic/Start.goal step 0 `write out %!engine.Name%`: `engine` names nothing any more, the goal is probably stale.
- 10 untracked .pr from never-built goals left where they are (architect's word).

- ModulePageTests.ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil is red here only because the container runs as root (uid 0): root reads a chmod-000 file, so the render doesn't fail. Baseline red with a reason; green as a non-root user.
- A refused build still WRITES the .pr, with the broken steps carrying an `error` (key StepBroken). Check `jq '[..|objects|select(.key?=="StepBroken")]|length'` is 0 before committing a rebuilt .pr.
- Decider finding (builder branch): plan/identity/start.goal step 2 `call /plan/identity/module/permission/CheckPermission` sits under a comment that reads `check permission to /x for write …`; the decider scores permission.check 0.91 (module 0.40) beside goal.call 0.99, so the writer adds permission.check(Path=%Path%, Verb=%Verb%) and the check refuses either answer. The retry/the next run sometimes builds clean (it did, try 1 of the last pair). Same family as the call-path refusal (path/comment words read as an action).
