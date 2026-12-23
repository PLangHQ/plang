# build-checks security v1: plan

Review d6ed8ad09 against runtime2 0ea52f1b5, on the architect's four questions:

1. The yes/no before a refusal: who can get a yes, and what it lets in.
2. The missing-goal lookup: what it reads or tells.
3. The null birth and the write-back under `!` names; concurrency; the retry loops.
4. A loop item running the step's own chain: conditions, clauses, events, parallel.
