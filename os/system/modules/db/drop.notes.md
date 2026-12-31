Sql — the drop, in SQLite's SQL · say: `drop table <table>`, `drop the index <index>` · builder: one `drop table <table>`, `drop index <index>` or `drop view <view>`. `if exists` ONLY when the step says it is fine that it isn't there.
Value — the value of each `@name` in the SQL · builder: leave it out; SQLite takes no value in a `drop`.

- One column of a table is `db.alter`'s, rows are `db.delete`'s.
