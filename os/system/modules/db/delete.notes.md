Sql — the delete, in SQLite's SQL · say: `delete from <table> where …` · builder: one `delete from <table> where …`. The `where` is the step's own, whole: a step with none gets none, and NEVER leave one out that the step has. Every value the step gives is written `@name` and goes in `Value`; NEVER a `%variable%` and never a value's characters inside the SQL.
Value — the value of each `@name` in the SQL · say: `where id=%id%` · builder: a dict, one key for each `@name`, without the `@`; left out when the SQL has none.
Returns — how many rows were deleted, a number; 0 when there were none.

- A table itself is `db.drop`'s, in Setup; a whole data source is `db.remove`; a file is the file module's.

