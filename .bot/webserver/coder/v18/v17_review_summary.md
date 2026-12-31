# The codeanalyzer on v17 (its v16, on `5878df1170`): FAIL

1. A route replaced on the running server is never let go when the setup has the address: each keeps the next.
2. `route["/order"]` answers the POST when the GET is the setup's.
3. A read ahead that breaks loses what it had read, and whoever reads the body is told nothing.
4. Small: percentiles over 6 minutes; allocations in `metric.Now`; `turn.list.Limit` takes an `int`; the name `named`.

Not settled there: the load test's `file` figure, half of mine, on a loaded machine.
