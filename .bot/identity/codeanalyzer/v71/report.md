# codeanalyzer v71 — identity-immutable 4d8398745, 57ca2b643, c28260df0, c86bce6c7, 4514afabc

Verdict: **PASS** (tester next). Full sweep forced: Modules 1 red (ATeachingFileThatCantBeRead…, the baseline), Types/Wire/Data/Generator/Runtime green.

## The setting question — answered by a probe (throwaway test, reverted, tree clean)
`Set` now answers `this`, but writes nothing on it: the option is applied to a `Copy()` (check only) and lands through `Write` in `context.Setting` (the writer's own layer). Probe: a sub app of a maker, same setting `app.goal.list.setting.os`:
- sub-user writes false → sub-user reads false; sub-system true; **maker-user true, maker-system true**; the maker's and the sub's held setting instances unchanged (same reference, `Os` still true).
- a child context of the sub writing true → child true, **sub-user still false** (a run's write stays in the run).
So a setting written stays the writer's own; a shared one is never written. Pin: `SettingReadTests.OwnerOption_WrittenThroughItsPath` covers user vs system, not sub vs maker — a one-test gap, not a finding.
Caveat: the answer is the *old* setting (options as before). A caller that reads the answer for the new value gets the old one; the next read through the path builds from the run's settings. Documented in the summary.

## c28260df0 snapshot Set
Takes `data.Value()` then the same guard; error key unchanged. Probe: `set %other% = %snap%`, edit through `%snap.app…%` → snap has the edit, `other` doesn't (values immutable, 157). Fine.

## c86bce6c7 the seven pins
Each reads: the same claim (join / at / count) kept, the shared-mutation assertions replaced by "the other is as it was" (b unchanged at 50 after a.SetAt; counts 4/3 after b.Add; old list Count 2). None weakened: asserts were added, not dropped; the one that flips (`ReferenceEquals(live, existing)` true→false) is the claim of 158. `ListAdd_AfterReplacement…` now asserts y,z content and fresh=1.

## 4514afabc
- KeyHeld 400 as AppException at birth and every edit; `variable.Change<TAs>` answers it whole (catch of `AppException`, answers `refused.Error`) — the CLAUDE.md shape. Three pins assert KeyHeld 400.
- `Edit` readonly struct, one-row held as itself; `Left` only for rows holding chunks. 10k adds 8.41 MB (bound 8.85; between 8.41 and the 9.29 it was).
- `Touched` rename: reads right; `Keyed(held)`/`Touched(held,edit)` no longer share a name (v70 note closed).

## First check / 11 / 12 on touched files
- Edit has two constructors (`row, out` and `out, rows`) with swapped argument order and an `Of(items)` switch: one door for "this edit made on rows", fine; `Edit(at,row,out)` vs `Edit(at,out,rows)` is an easy mix-up (nit).
- `this[int]`/`Count` on Edit answer one question once (T3 ok). Pattern 11: Keys still lazy. Pattern 12: none new.
- Comment hygiene: the new comments state what is; none narrate history.
