Sql — the create, in SQLite's SQL · say: `create table <table>, columns: <column>(<type>, …), …` · builder: one `create`. A table ALWAYS has `id integer primary key` as its first column, though the step never says it. After it come the step's columns in the step's order, each `<column> <type>` and then what else the step says of it.
Value — the value of each `@name` in the SQL · builder: leave it out; SQLite takes no value in a `create`.

- A column's type is one of plang's words, as the step writes it: `text`, `number`, `bool`, `datetime`. NEVER `varchar`, `integer`, `real` or `boolean` for them.
- `not null` and `unique` are written as they are. `default now` is `default current_timestamp`.
- NEVER add `if not exists`: a table that is there already is a warning plang gives itself.
- A column that must be another table's row is `<column> number not null references <table>(id)`.
