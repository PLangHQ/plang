# v13 plan: run 4 after tester v13

Since v12 (64c821a62) only two test files changed (four tests); no production code, teaching, goal or .pr.

1. Read the four tests and the code they guard.
2. Run the two classes clean, then break each guarded line and see the test go red; revert.
3. No bench: nothing that is measured changed.
