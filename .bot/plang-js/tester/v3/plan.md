# tester v3: plang-js, the auditor's fix

Scope: the code changed since the v2 PASS (`c5449929f`): `number/long`'s text read and its test.
The coder's gate on `a00117b1b` stands and is not re-run.

1. Deletion test: the old `AllowLeadingSign` turns the new test red.
2. What the gate can't say: a text held as a value reads the same as before the branch.
3. The changed tests and the plang.js tests run here; baseline and parent checked.
