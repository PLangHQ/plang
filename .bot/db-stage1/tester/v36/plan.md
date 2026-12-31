# tester v36: run 11 (db-stage1)

By `architect/plan/brief-run-11.md`: break the check of point 2 (a data source's name the step doesn't say), read the rest.

1. Mutate `Texts` in `goal/step/this.Validate.cs` (env switch, baseline included), run `BuildSourceTests`.
2. Probe the check with names that hold variables (a throwaway test, removed after).
3. Read `ValueInTests`, `statement/this.cs`, the gate's counts against the baseline, the builder's v16.
No full re-run: the coder's gate is on this code (one full run per commit). No coverage run.
