# Audit of db-stage1, v36 (run 11): plan

1. Read the brief, `start.md`, decisions 156 to 192, the backlog under db, and the v36 / v18 / v16 reports.
2. Not again what a reviewer settled (the merge, the refusal of 188, closed values, the gate, the bench).
3. The whole of stage 1 where its parts meet the rest of plang: a `table` and `row` in templates, files, encryption,
   interpolation, loops and cached calls; stored text holding `%…%`; SQL that begins a transaction.
4. "What the developer sees" against the plang tests.
5. Stage 1's plang tests on a fresh build. No second full run (CLAUDE.md "One full test run per commit").
