# tester v3 (run 1 of stage 1, all of it; coder is at v3)

1. Read each test body the coder wrote against the comment above it (brief: a body that checks less is a fail).
2. Read the plang tests' .pr against the step words.
3. Build, run the touched test classes (no second full run on the same commit: a9ce50f64's gate stands).
4. Mutation tests on what the run changed: the allow lists, the connection's settings, `table`, `or`.
5. test-report.json, verdict.json, report.json.
