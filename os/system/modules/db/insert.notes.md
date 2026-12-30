Sql — the insert, in SQLite's SQL · say: `insert into <table>, <column>=<value>, …` · builder: one `insert into <table>(id, <columns>) values (@id, …)`. It ALWAYS names the column `id` with the value `@id`, though the step never says it: plang makes the id. Every other value is written `@name` too, and goes in `Value`; NEVER a `%variable%` and never a value's characters inside the SQL.
Value — the value of each `@name` in the SQL · say: `name="Anna"`, `price=%price%` · builder: a dict, one key for each `@name`, without the `@`. `id` is left out, unless the step itself gives the row's id.
Returns — the new row's id, a number; empty when no row was added (`insert or ignore`, and the row is there).

- The columns are those the step names. A column it doesn't name is left out of the SQL.
