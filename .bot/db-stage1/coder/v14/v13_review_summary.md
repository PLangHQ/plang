# What the reviews of v13 said

Codeanalyzer v12 and security v7 passed. Tester v13 failed it on three things no test guards, with no fault in the code:

1. which insert marks a step of Setup (`goal/setup/run`, `Ends`): with two in a step, or one in a loop;
2. that a build doesn't run Setup;
3. that a connection that goes back undoes its open transaction (`handle.Release`).

Security left one low and open: rows read ahead have no byte limit.
