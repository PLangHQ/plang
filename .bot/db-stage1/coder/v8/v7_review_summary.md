# The tester on v7 (1ee9c210e): fail, tests only

Codeanalyzer and security passed. No production fault found.

- **Critical:** 1. the weight test measured 0 B, so it passed whatever a row weighs.
- **Major:** 2. "a read never makes the database" stood where SQLite couldn't have made it. 3. nothing told the progress
  handler from `interrupt`. 4. rows read before a `rollback`. 5. the writer's turn. 6. a csv's short record and lone `\r`.
- **Minor:** 7. a broken stop hangs the run. 8. a folder that is there. 9. `binary`, long SQL, a pool that is gone, a
  refused `-wal`.
