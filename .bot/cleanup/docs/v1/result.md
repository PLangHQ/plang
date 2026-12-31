# docs result

- `Documentation/Runtime2/data-spec.md`
- `Documentation/v0.2/architecture.md`
- `Documentation/v0.2/bans.md`
- `Documentation/v0.2/build-checks.md`
- `Documentation/v0.2/data-generic-design.md`
- `Documentation/v0.2/data-internals.md`
- `Documentation/v0.2/events.md`
- `Documentation/v0.2/io-channels.md`
- `Documentation/v0.2/test-architecture.md`
- `Documentation/v0.2/trace.md`
- `Documentation/v0.2/variables.md`
- `doc/caching.md`

CHANGELOG: a cache or a timeout bound on every run of an action now works; counting as the body of an `if` builds; `%text.grepCount("x")%` is `%text.grep("x").count%`; `math.intdiv` has no `Precision`.

Not done: architecture.md's execution-loop section (ExecuteAsync, GoalCall) and much of data-spec.md and data-generic-design.md describe older code; rewriting them is outside this task.
