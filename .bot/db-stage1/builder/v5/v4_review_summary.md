# The architect's answer to v4's question

- (a): the coder put `[Implied]` on `Sql` of `db.select`, `db.insert` and `db.create` (decision 127, 444f24551).
- `limit 1` with `return 1` stays (128). Its reason in `select.notes.md` becomes the real one: the database then looks
  for one row only. Teach what the SQL should be, never what the build check looks for.
