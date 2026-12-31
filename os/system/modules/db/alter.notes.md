Sql — the change, in SQLite's SQL · say: `add column <column> to <table>`, `rename column <column> in <table> to <column>`, `drop column <column> in <table>`, `rename table <table> to <table>` · builder: one `alter table <table> add column <column> <type>`, `… rename column <column> to <column>`, `… drop column <column>` or `… rename to <table>`. One change in each.
Value — the value of each `@name` in the SQL · builder: leave it out; SQLite takes no value in an `alter`.

- A column's type is one of plang's words, as the step writes it: `text`, `number`, `bool`, `datetime`; `text` when the step says none.
- `add column … not null` needs a default (`not null default 0`), and an added column's default is a plain value, NEVER `current_timestamp`: SQLite's own rules.
- A column that is there already is a warning plang gives itself.
