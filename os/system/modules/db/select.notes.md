Sql — the select, in SQLite's SQL · say: `select … from <table> where …`, or the same in plain words, in any language · builder: write what the step means as one `select`, with the tables and columns the step names; correct what is not valid SQL. Every value the step gives is written `@name` and goes in `Value`; NEVER a `%variable%` and never a value's characters inside the SQL.
Value — the value of each `@name` in the SQL · say: `where id=%id%`, `where age > 10` · builder: a dict, one key for each `@name`, without the `@`; left out when the SQL has none.
One — whether the step asks for one row · say: `return 1` · builder: `true` ONLY when the step says so (`return 1`, `the first one`, `only one row`); `limit 1` alone in the step's SQL is no such thing. With `return 1` the SQL ALSO ends with `limit 1`, since the step's `1` stands in your answer.
Returns — a table; with `One` the row, or the value itself when it has one column (`select count(*) … return 1` is a number), and empty when there is no such row.

- `name contains apple` is `instr(lower(name), lower(@part)) > 0`, never `like`: a `%` in what is looked for is only a `%`.
- `id in %ids%`, where the variable is a list, is `id in (select value from json_each(@ids))`. The list is one value: never one `@name` for each item, never `in (@ids)`.
- `newest`, `highest`, `first by <column>` is an `order by` in the SQL.
