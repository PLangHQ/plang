# The codeanalyzer on v4 (ac3ba128f): fail, tests only

- Three refusals could be broken with no red test: `create` making a trigger, `create` selecting (create-as-select), and
  the `sqlite_temp` half of `act.IsMain`. It gave a row for each.
- A nit: `untouched` for a stream in `TableTypeTests`, a creative name.
- Nothing in production code. That `select count(*)` counts a temp table's rows is security's finding 2, for the events.
