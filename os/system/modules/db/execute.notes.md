Sql — the SQL, one `insert`, `update` or `delete` · say: `execute sql "…"`, `copy the rows of <table> into <table>` · builder: the step's own SQL, corrected only where it isn't valid; every value a variable gives is written `@name` and goes in `Value`, NEVER a `%variable%` inside the SQL. An `insert` names the column `id` too: with a `select` its value is `snowflake()`, which makes a new id for each row; with `values` it is `snowflake()` as well. When the step's SQL gives `id` itself, it is left as it is.
Value — the value of each `@name` in the SQL · builder: a dict, one key for each `@name`, without the `@`; left out when the SQL has none.
Returns — how many rows changed, a number.

- A step that says `execute sql "delete …"` stays `db.execute`, whatever the SQL is.
- It never makes, changes or drops a table: that is `db.create`, `db.alter` and `db.drop`, in Setup.
