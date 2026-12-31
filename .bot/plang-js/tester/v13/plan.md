# tester v13: plan (plang.js stage 3a)

1. No full run: the coder's gate on cfec287e11 stands if HEAD adds no code.
2. Build, run the plang.js tests many times, alone and under load (timing).
3. Break the built .js, one mutant at a time, per behaviour of stage 3a; a canary and a clean run among them.
4. Read the tests for weak assertions; probe what survives.
