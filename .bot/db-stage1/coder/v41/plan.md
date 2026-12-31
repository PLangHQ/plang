# v41: events on tables

From `architect/plan/brief-events.md` at 8cb852d8a, "Answers to v40" included. Decisions 70 to 87, 201 to 210.

1. The door of 202 in `module/this.cs`: a name nobody answers is looked for at `app.module.<module>.<name>.list`. The surface golden is pinned again with 202 named.
2. The nodes `db.table` and `db.column`, internal types (203). A table or column that isn't there is an error naming those there are; `on.event` refuses the step at build on an error on the way, and goes on warning about a hop that finds nothing.
3. Who listens is asked at each run (209), and makes nothing when nothing is bound.
4. What a statement touches is kept from its preparing (`allow/act`). `before` events run with no connection held, then the step.
5. The rows come from SQLite's preupdate hook, set only around a statement something listens to, read through the same kinds of column as a select's. Nothing thrown inside it.
6. `!old` on `table` and its rows (internal). A computed column that isn't stored is a not-given column, and reading it is an error.
7. After the save: one start of each goal per step, tables' then columns'. A provider answers whether it gives old values.
8. `EventTests` green but the three waiting on 208, E16b written, `ADeletedRowIsOnlyInOld` renamed, `PreupdateTests` trimmed.
9. `./dev.sh full` on the last commit, and the delete row by row measured.

Not built: `%!db.source["shop"]%` (208). Its five tests are left red.
