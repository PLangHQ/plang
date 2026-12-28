# decider-model, codeanalyzer v2

**Verdict: PASS**
**Next bot: tester**

Judged at `b7f236de8`. No production code or `.pr` changed since v1 (`ea027a1cc`), so v1's plan table, OBP
answers, locked-surface list and bench rows stand.

## v1's findings

| # | Finding | Now |
|---|---|---|
| 1 | saved-setting tests never read from disk | **fixed.** Both save in an app on disk and read in a new one. With `Store` taken off `Model` and `Key` both fail (`received "jev-latest"`); 12 of 12 green on the branch. Mutation reverted |
| 2 | stale paths, step table, lines in `Decide.code.md`; `code-modules.md` | **fixed.** Paths, `Decide.goal`, `Start.goal` and template line numbers match the source |
| - | gate counts missing from the coder's summary | given: only the known root-only red |

## By pattern
- Pattern 1 (saved data maps by a view and its tags): the test now goes through the store.
- Pattern 12 (one question, one answer, on the element): met, unchanged.
- The test helper `Saved` does not print the key on a red: the key is compared outside the assert.

## Runs
- `./dev.sh test DeciderSettingTests`: 12, 0 failed.
- Not re-run: the full sweep (the coder's, on this production code; the builder's last commit is markdown only),
  the bench (no production change since v1), the builder's key proof.

## Seen, not the branch's to fix
- The coder's note: `code-modules.md`'s `IBuilder` section names `app/module/builder/`, which is `app/module/build/`.
- The rebuilt `start.pr`'s new `Unsure` warning (step 12, `list.add`), as in v1.
