# codeanalyzer v32: run 9, round 2 (coder v32)

Diff `35ed1f001..bfdca5d9f` (the fix of v31's fault and four small ones), each touched file read whole.

1. The order (`build/goal/list/this.cs`): what walks `build.goals`, and whether a list that changes its order between asks
   can skip or repeat a goal. Probe the cases: two setup goals, a setup goal of two sources, only some files, app.run.
2. The four small ones.
3. Passes 1 to 5 on the new code; locked core; bench only if the diff touches a measured part.
