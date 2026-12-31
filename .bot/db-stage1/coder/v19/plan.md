# v19: what codeanalyzer v18 found

Patterns: one question, one answer, on the element (3, 5); the value answers, or says it can't (1).

1. Tests for 1 and 2 first, red on v18's code.
2. `schema.Table` leaves out a view that can't be read. The view stays in the database, since a later step of Setup may make its
   table again. `schema.Named` drops all views first, inside what is undone, and answers null when a rename fails.
3. A step of Setup answers its texts and no table.
4. `Reads`, `Writes` and `Changes` in the database say each action's list and work; the run and the build both ask them. `Make`
   and the check do a change by the same `Change` as a run, each step within its own time; one that takes too long is said.
5. `action.list.Every` in place of the walk in `pick/list` and the two in `source`.
6. Names. 7. The 21 KB by its parts. 8. Sweep, commit, gate.
