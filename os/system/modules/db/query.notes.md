Sql — the SQL, one statement that only reads · say: `query "pragma table_info(users)"` · builder: the step's own SQL, corrected only where it isn't valid; every value a variable gives is written `@name` and goes in `Value`, NEVER a `%variable%` inside the SQL. The pragmas there are: `table_info`, `table_xinfo`, `index_list`, `index_info`, `index_xinfo`, `foreign_key_list`.
Value — the value of each `@name` in the SQL · builder: a dict, one key for each `@name`, without the `@`; left out when the SQL has none.
Returns — a table.

- A `select`, in SQL or in words, is `db.select`; only a step that itself says `query` with its own SQL in quotes is this one.
