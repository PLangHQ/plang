# Counting what the app runs

Since 0.1.19.208. Start the app with `--usage` and plang counts every executed step and every goal run, for example to
charge for a hosted app. Without `--usage` nothing is counted.

```bash
plang --usage
```

The counts are kept in memory and written about once a minute, and when the app is stopped (Ctrl+C, SIGTERM). A process
that is killed (`kill -9`, power) loses at most the last minute.

## Reading them

The built in datasource `usage` holds them. It is read with `select`, like any datasource, and cannot be written to.
It has one table, `usage`:

| column | what |
|---|---|
| `hour` | the hour, UTC, e.g. `2026-12-08 17:00:00` |
| `path` | the goal file, from the app's root, e.g. `/api/Orders/Create.goal` |
| `goal` | the goal in that file |
| `module` | the module of the steps, e.g. `DbModule`. Empty on the row that counts goal runs |
| `steps` | executed steps |
| `runs` | goal runs |

Sum `steps` and `runs`; they are on different rows.

```plang
- select path, sum(steps) as steps, sum(runs) as runs from usage where hour >= %since% group by path, ds: "usage", write to %perGoal%
- select sum(steps) as steps from usage where path like '/api/%', ds: "usage", write to %api%
```

## What counts

- Every execution: each round of a `foreach`, each retry, and a step that ends in an error.
- A step that is skipped (under an `if` that is not true) does not count.
- Every step counts the same, `set` as much as a call to an LLM; `module` is kept so they can be told apart.
- Only the app's own goals: plang's system goals and `plang build` are not counted. Steps that read the counts are
  counted too, when the app that reads them runs with `--usage`.

The file is `.db/plang/usage.sqlite` in the app. Whoever controls the app's files can change it: to charge someone who
does, collect the numbers from outside the app as they come.
