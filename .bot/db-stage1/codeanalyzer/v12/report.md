# codeanalyzer v12: db-stage1 run 4, after the v11 renames

**Judged:** 64c821a62. **Verdict: CLEAN (PASS). Next: tester** (and security, per the brief). Nothing for coder or builder.

## v11's findings

Both fixed, and nothing else changed in the code.

- `module/db/code/sqlite/this.cs:82`: `row` is now `entry`.
- `goal/setup/this.cs:56`: `var name` is now `var path`; lines 60 and 67 follow.

## PLang/app/goal/setup/this.cs, PLang/app/module/db/code/sqlite/this.cs

Read whole. No OBP violation, simplification or readability finding that I'd send back. **CLEAN.**

No behaviour changed, so passes 4, 4.5 and 5 stand from v10 and v11.

## Builder and gate

- Builder v7: nothing to rebuild. Right, as no teaching, goal or `.pr` changed.
- Coder v13 gate on a3566b988: C# reds are the same 108 as before (107 stubs for later runs and
  `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`), plang 559 pass, 1 skipped, 18 stale. Only `.bot/`
  changed after it. I read the report and didn't run it again.

## Bench

Not run: two local variables renamed. v11's rows (18bffa671) stand.

## For the architect (from v10 and v11, still open)

- **Root app bytes, outside the band since run 3:** birth 2,147 → 2,195 KB, request 3,611 → 3,666 KB. Backlog line 850
  names a likely cause (`module.Discover` reflects every class at each root birth), but the growth isn't broken into its
  parts and I know of no decision of the branch that explains it. By CLAUDE.md this blocks the merge until one does. It
  doesn't fail this run, which isn't merged.
- A second list in a select that isn't read with `json_each` finds nothing and says nothing.
- `create`'s warning is lost when it can't be written.
