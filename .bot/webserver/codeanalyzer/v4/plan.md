# codeanalyzer v4: re-review of webserver stage 2 run 1, round 2

1. Diff `cb3df2a4b..8fd7c8844`, each of the 11 findings of v3 checked.
2. Probe what the shared `action.Start(goal, caller, context)` changed for events, routes and `on start`; `path.IsLeaf`;
   thrown statuses through nested calls.
3. Mutations (announced, reverted): the new `MakesAnApp` check; the new `on start` tests red on the old code.
4. Bench the parts the diff touches (birth, request); read the builder's newest report and the new `.pr`.
