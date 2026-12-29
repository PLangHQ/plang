# Run 1: SQLite opened with its list, and the table type

From `architect/plan/brief-run-1.md`. Nothing from runs 2 and 3.

## 1. SQLite

`PLang/app/module/db/code/sqlite/`

- `this.cs`: the database, in memory in this run. It owns its connections and lends one at a time. Where a file lies and
  its way through the gate belong to the data source (run 2).
- `connection/this.cs`: opened with no extensions, defensive, untrusted schema, foreign keys, nothing attached, and the
  limits. One authorizer for the connection's life, held by it; it asks the list the connection has at that moment. In the
  pool that is the list that allows nothing.
- `statement/this.cs`: one statement with its own list, set before the prepare and before every step. SQLite prepares again
  inside a step (a changed schema, a pragma read as a table), and asks then too.
- `allow/`: what an action may do, a class for each: `select`, `query`, `create`, and `nothing`. The others come with
  their actions.

Patterns: a type per kind, decided at birth; one door.

## 2. The table

- `table : list`. `[Kinds]` on `list` makes every subclass a kind with no name of its own, and `table` has to keep its
  name, its format (csv) and what it writes. `csv` is a kind of `table`, so `table` says `[Kinds]` itself, and a class
  that says so is a type of its own. That is a change inside `item`'s private naming, with no new member.
- A dot is a column (`Get`), `!` the table's own (`Fact`, which is there).
- `!column` as `%dict!key%`: `table/column/`.
- A list step that answers some of the rows answers the list's own kind: one `private protected` virtual in `list`.
- `.Rows` and `.Headers` go, with what uses them.

Pattern: the value answers.

## Tests

The three in `SqlAllowListTests`, `TableTypeTests`, the ones that read `.rows` and `.headers`, the golden for `table`.
