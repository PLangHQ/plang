# codeanalyzer v46 — b7d4b9fc6 (test-only): `EachListAlone_WhereTheKernelCantHold_IsRefused_NeverRunFree`

Verdict: **PASS**. v45 finding 1 is closed.
- The pin runs per verb (Read, Write, Delete), only where the kernel can't hold (skips where it can, those pins cover it), asserts `PermissionNotEnforced`, and that no program effect happened (no outside write, no new file, the kept file still there).
- Mutation (announced, reverted, `git status` clean): dropping `|| Named(asked.Delete)` from `Held` fails exactly the `(Delete)` case; restored, PermissionTests 23 total, 0 failed.
- Carried: the per-verb gate refusal still needs one run on a Landlock machine (10 pins skipped here).
