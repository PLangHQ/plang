# codeanalyzer: last-answer

**Version:** v1

**What this is:** `%!data%` becomes the last data given to the goal you're in. Plan: `.bot/last-answer/architect/plan/start.md`.

**Verdict: FAIL** (coder). Open:
- Stage 1 finding 1 (`v1/report.md`): `%!data%` for a before-event is built even when nothing reads it. The fix changes `before.Start`'s signature and waits for Ingi's yes.
- `v1/allow.md`: the overwrite is fixed (425b57f0a, decision 19); `IsKept` in `pick/list` still reads `%!data%` by hand (small).

`v1/goal-frame.md`'s question is answered by decision 21 (replaces 20): a goal's last answer goes in a private slot, never saved. To do on the coder's hash: measure the same goal starts again (15,456 bytes for one answering step at 1162a07bc, 14,632 before), and read the slot.

**Done**
- `v1/suite-cost.md`: where the C# suite's time goes, and the 63 slow tests.
- `v1/report.md`: stages 1 and 2. `v1/stage3.md`: stage 3, both findings fixed.
- `v1/slow-tests.md`: the slow-test cuts save 36 s (22%) of Modules' wall time.
- `v1/goal-frame.md`: 468992b24 and 1162a07bc.

**Still to do**
- Read the fixes for stage 1 finding 1 and `IsKept`; decision 21. be10b1833 and 48b7ce2f7 were read from the diff only.
- 4-5 settings timing runs (parallel cap, GC), at the end of the branch, machine quiet. Script idea: the after-side worktree `/workspace/after` (18ac1fab7); remove it when done.

**Example of a probe's result** (1162a07bc, `call Child order=7`, Child writing `%!call.scope.parameter%`):

    BEFORE {"order":7}
    AFTER {"!data":3,"order":7}
