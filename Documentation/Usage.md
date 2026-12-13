# Counting what the app runs

Since 0.1.19.208 (time since 0.1.19.210). Start the app with `--usage` and plang counts and times every executed step
and every goal run, for example to charge for a hosted app. Without `--usage` nothing is counted.

```bash
plang --usage
```

The counts are kept in memory and written about once a minute, and when the app is stopped (Ctrl+C, SIGTERM). A process
that is killed (`kill -9`, power, `stop process` on a plang app you started) loses at most the last minute.

## Reading them

The built in datasource `plang/__usage__` holds them (since 0.1.19.211; .208-.210 called it `usage`). It is read with
`select`, like any datasource, and cannot be written to. It has two tables, `usage` and `llm` (below). `usage`:

| column | what |
|---|---|
| `hour` | the hour, UTC, e.g. `2026-12-08 17:00:00` |
| `path` | the goal file, from the app's root, e.g. `/api/Orders/Create.goal` |
| `goal` | the goal in that file |
| `module` | the module of the steps, e.g. `DbModule`. Empty on the row that counts goal runs |
| `steps` | executed steps |
| `runs` | goal runs |
| `entries` | the goal runs no goal was waiting for: app start, a request, a schedule, `dont wait`, a call from outside. One entry is what a serverless host would call one invocation |
| `ms` | milliseconds, wall clock. On a step row the step's own time, without the goals it calls. On the goal run row the whole run, with everything it calls |

Sum them: `steps` is on the module rows, `runs` and `entries` on the goal run row. Do not add the two kinds of `ms`
together: the goal run's time already holds its steps'. To price time, use the step rows (`module <> ''`), which never
count anything twice. A step or goal still running when the app stops has been counted but not timed.

```plang
- select path, sum(steps) as steps, sum(runs) as runs from usage where hour >= %since% group by path, ds: "plang/__usage__", write to %perGoal%
- select sum(steps) as steps from usage where path like '/api/%', ds: "plang/__usage__", write to %api%
```

## Llm calls

Since 0.1.19.266. The table `llm` counts every call made to an llm service: by the app (`[llm]`, `run agent`) and by
`plang build --usage` (the builder's own calls, the decider, retries). An answer read from the llm cache is no call.

| column | what |
|---|---|
| `hour` | the hour, UTC |
| `kind` | `build` or `run` |
| `model` | the model asked |
| `calls` | calls that were answered |
| `input_tokens` | tokens sent, the cached ones included |
| `cached_tokens` | the part of them the service read from its cache |
| `output_tokens` | tokens answered |
| `cost_micro_usd` | millionths of a dollar, from a service that tells the price |

The plang llm service (llm.plang.io) tells the price but not the tokens; OpenAI, the other services and the decider tell
the tokens but not the price.

```plang
- select kind, model, sum(calls) as calls, sum(input_tokens) as input, sum(cached_tokens) as cached, sum(output_tokens) as output from llm group by kind, model, ds: "plang/__usage__", write to %llm%
```

## What counts

- Every execution: each round of a `foreach`, each retry, and a step that ends in an error.
- A step that is skipped (under an `if` that is not true) does not count.
- Every step counts the same, `set` as much as a call to an LLM; `module` is kept so they can be told apart.
- Steps and goal runs: only the app's own goals. plang's system goals are not counted, and neither is what
  `plang build` runs. Steps that read the counts are counted too, when the app that reads them runs with `--usage`.

The file is `.db/plang/__usage__.sqlite` in the app (a `usage.sqlite` of .208-.210 is renamed to it the first time it is
used). Whoever controls the app's files can change it: to charge someone who
does, collect the numbers from outside the app as they come.
