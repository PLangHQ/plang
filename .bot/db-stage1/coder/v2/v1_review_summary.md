# codeanalyzer v1, on 440ef7a83: fail

1. **Blocking:** an `or` inside an `or` answers no rows, on every list, with no error. The inner `or` answers copies, and
   the outer knows a kept row by reference.
2. `table` overrides `Write(IWriter)` to do what `list` does, and names a secret's place `t.a` where a list says `t[0].a`.
3. `set %t.a% = …` is refused in a list's words (an index).
4. Small: a setting SQLite doesn't take reads "code 0"; a double dispose; `bang` and `Named`; one lookup four times; a
   stale comment on `list`; `orders.csv` left behind by a test.
