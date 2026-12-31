# v43: what codeanalyzer found in the events

From `codeanalyzer/v38/report.md`, at 87c34c248. Each finding has its test, seen red first.

1. `db.table` keeps the name of its data source, as Setup writes it, tagged `[Store]`, and `Create` reads it back.
2. `db.table` and `db.column` refuse a moment that isn't theirs (`IRefusing`).
3. `GoalNotBuilt` on the way is the warning again. Any other error still refuses the step.
4. Two tests where another program adds a column while a `before` goal runs: one writes, one reads.
5. One member, `IsOn`, asks whether an event is bound.
6. A kept statement makes nothing for events until it needs it.
