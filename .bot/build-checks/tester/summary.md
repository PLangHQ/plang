# tester: build-checks

**Version:** v1. **Latest verdict:** PASS, the whole gate at a1e4d241e (no new red name). Before that: PASS on 22cc4770a (25-27); two non-blocking notes at the end of `v1/result.md`. Before that: FAIL (small) on the short run for 19 and 21-24 (de314bf4c): a sort in a `foreach` step replaces the list with the loop's result; `sort %!app.basket%` is a silent no-op. Before that: PASS at 323872e1a (first FAIL small; the four findings below are closed). Decisions 19-22 had no code yet and are not covered. Details: `v1/result.md`.

## What this is
A build asks the decider about one action before refusing for it, warns about calls to goals that aren't there, and a null takes `add` and a member write.

## What was done
Gate on the branch and on the parent (no new red name), plan tests 1-15 compared, built goals for null, events, `!` names and warnings (`v1/probe/`), a whole-build probe with a failing decider (`v1/TesterDeciderFailsProbe.cs.txt`). No production or test file changed.

## Found in the first run (all closed)
1. A decider failure in `Confirm` reaches `FixSteps`.
2. `ClearThenAdd` passes with `clear` built as `remove`.
3. No loop-item test (plan 12).
4. No whole build with a yes.

## Code example
What finding 2 misses:
```plang
- set %cart% = ["pear"]
- remove %cart%          / instead of clear
- assert %cart% is null  / still passes
- add "apple" to %cart%
- assert %cart.count% equals 1
```
