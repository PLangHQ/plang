# v15: after the coder's b95ff7bc4 (planghost)
- `setup/AStepAddedBetween`: the `delete '%running%/.build/start.pr'` step is out (the walk leaves `running/` out), and
  the test is rebuilt. `plan/db/module/db/setup`: 6 of 6, twice. `BuiltGoalWalkTests` 1 of 1.
- The whole suite isn't run again: the coder's gate on b95ff7bc4 has plang at 587, 586 pass, 0 fail, 0 stale, 1
  skipped, and only this test's goal changed since.
- Still open, not the builder's: nothing in code holds `Source` to the step's words (v14, point 2).
