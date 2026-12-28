# decider-model, builder v1

The architect's plan, "The builder" (`../../architect/plan/start.md`).

Pattern: *replaced, never added beside*: the old `model` default leaves the builder's `.pr`s by a rebuild.

1. Rebuild `BuildGoal/Start.goal` and `BuildGoal/Decide.goal` from `os/`, cache skipped.
2. Read the `.pr` diff: same actions on every step, no `model` left.
3. Proof: both keys pasted, then a build with no key, which has to succeed.
4. `heavy ./dev.sh full` on the tree being committed.
