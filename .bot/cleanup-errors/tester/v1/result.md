# tester v1 — cleanup-errors

**Verdict: PASS.** First given as FAIL on one red name, read as a load flake. The architect reframed it (2026-12-23):
it measures the whole process's memory, the branch changes no code on that path, and it was green alone, in its suite and
on their build. The test goes in the backlog. The live llm run is plang-builder's.

Gate run on 86888a7e7 in a fresh worktree (`dev.sh full`). One test row came after (b4992e382); `CacheWrapTests` 90/90 on it.

## Gate

| Suite | total | passed | failed | skipped |
|---|---|---|---|---|
| Modules | 1929 | 1922 | 1 (the known mode-0 file) | 6 |
| Types | 1096 | 1092 | 0 | 4 |
| Wire | 692 | 687 | 0 | 5 |
| Data | 938 | 930 | **1** | 7 |
| Generator | 195 | 191 | 0 | 4 |
| Runtime | 1479 | 1473 | 0 | 6 |
| plang | 335 | 334 | 0 | 1 |

Modules went 1919 -> 1929 since 739a95cb6: the coder's ten new cases. The other counts did not move.

**The red:** `TenThousandDistinctNames_WithAnEventBound_HoldNoMoreThanWithNone`: |bound - none| = 421,768 against
< 200,000 (`gate-red.log`). It measures process-wide memory. The branch does not touch its file. Load was 33: another bot
was building in `/workspace/plang-review`. It passed 3 times alone and 6 times in the whole Data suite, same binary.
Not run on the parent.

**llm tests live:** not run. The tester has no key granted.

## Findings (all closed)

1. A cached step reading a list by name kept its answer after the list changed (built goals, at de5c7a601). Fixed.
2. assert's second operand was unpinned. Fixed; dropping either side's check now turns 6 and 10 rows red.
3. `WithNoKey_AJoinedListThatChanged_HasItsOwnAnswer` never cached (`Ctx.Action` dropped the `on.cache` clause). Fixed,
   the helper too.

## Last round

- Variable read dropped from the key: 12 C# red (the 11 pins and the joined-list test) and `EachListHasItsAnswer` red
  ("a,b" for "a,b,c"). Reverted.
- `Ctx.Action` with two actions throws "reads as 2 actions" (`helper.log`; both my cases threw).

## Built goals (plang-builder, as written; at 739a95cb6)

All pass: `join`, `count`, `get the first item`; a dict in a list, a text around a variable, two files with the same
content; `on error message ""`; `channel.set` with an encryption key and a signing key (old channel still writes);
encrypt/decrypt/stream refuse; unreadable file in `if`/`assert`; `%!error%`/`%!event%` null. http header and llm.query
keys checked in C# by requests made. Probe goals and `.pr` are under `app/`, `app2/` as `.txt` so no run discovers them.

Added to the repo: `test/module/on/cache/EachListHasItsAnswer.test.goal` (+ `.pr`), 379637c68.

## Note, older than the branch

`assert %path% equals '/a.txt'` fails printing Expected "/a.txt", Actual "/a.txt" (in the backlog).
