# tester v3: plang-js stage 1, PASS

Judged `2288606f0`. Machine: planghost. Scope: the auditor's fix (`a00117b1b`), the only code since the v2 PASS.

## Runs
- **Gate (coder's, not re-run)** on `a00117b1b`, same code as HEAD: Modules 7232 / 1 failed, Types 1311 / 0, Wire 803 / 0, Data 978 / 0, Generator 207 / 0, Runtime 1679 / 0; plang 567: 566 pass, 1 skipped.
- The one red, `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, is in the baseline. **No new red names.**
- Here: `NumberSerializerTests` 27 / 0. plang.js tests 76: 72 pass, 4 skipped (signature branch).
- `origin/runtime2` has no commit the branch lacks.

## The fix
- **Deletion test:** `NumberStyles.Integer` back to `AllowLeadingSign` turns exactly the two `long` rows of `ATextWithSpaceAroundTheNumber_IsRead` red. Reverted.
- **Against the parent** (temporary probe, removed): 16 texts through `type.Create(text)`, compared with `long.Parse(text, Invariant)`: space, sign, non-breaking space, trailing NUL, separators, hex, decimals, exponent, empty, the two limits, overflow. Same outcome on all. One difference, for the better: an overflow now answers `MaterializeFailed`; the parent's line threw `OverflowException`, which the source's catch does not list.
- `Read` has full line and branch coverage from its test class (`coverage.json`).

## Findings
No confirmed false green. Nothing blocking. One small one added to v2's list: `ATextThatIsNoSuchNumber_FailsTheRead` asserts only that the read failed, not the error's key.

v2's other gaps are still open and still not blocking (`../../test-report.json`).

## Process
`coder/baseline-failures.txt` is missing; the names are in `coder/v1/baseline-tests.md`.
