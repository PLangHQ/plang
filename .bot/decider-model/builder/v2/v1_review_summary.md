# Review of v1 (codeanalyzer v1, FAIL, judged at ea027a1cc)

The builder's rebuild passed ("rebuild only, no module or action change"). The builder's part of the findings:

- `os/system/builder/BuildGoal/Decide.code.md` (under `os/system`): stale paths, step table, line numbers, no stage 3.
  The coder fixed these in v2.
- Seen, not blocking: an `Unsure` warning (step 12, `list.add`, 0.98) and `retry` 0 → 1 in two limit defaults of
  `start.pr`. Both are what a rebuild brings (`../v1/result.md`).

Finding 1 (the saved-model test) is the coder's, fixed in coder v2.
