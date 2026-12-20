# codeanalyzer v81 — stage 11 3(c)/3(d) follow-ups (1e72e3f6d, 1aa34f717)

Verdict: **PASS with nits** (merge now waits only on the bench).

## 1. The two alias paths (throwaway probe, deleted; tree clean)
Probe at 1aa34f717, order = {total:5, l:[10,20], a:{b:1}}:
- `call Foo x=%order%`, Foo writes `%x.total%`, `%x.l[1]%`, `%x.a.b%`: the caller's `%order%` is as it was. Green.
- The reverse (caller writes `%order.a.b%` after the call; what Foo kept stays 1): green.
- A task (call … in parallel): first write by path `%order.a.b%`, `%order.l[1]%` and by root `set order`: the
  caller's binding untouched. Green.
Probe with teeth: all three go red under mutation 2 below (two of them, the call pair, in the second run).

## 2. In-place mutation (reverted; git status clean)
`dict.Put` assigns `_entries`/`_index` on `this` and returns `this`; list `Holding` returns `this`. ArrivedSignatureTests: 8 red,
incl. 156's AChangeToTheValueSignedFrom_LeavesTheSignedOne and AnAddToTheListSignedFrom_LeavesTheSignedOne, plus
AChangeThroughAListRow_…, ASignedValueNestedInAnother_…, AnEditInPlace_UnsignsTheList (4). My call probes: 2 red.
So the pins stand on the immutability of dict/list, as the commit says, and fail if it is broken.

## 3. Patterns 11 and 12 (variable/list/this.cs 60-320, set.cs 24-44, Hop.cs whole, data/this.Navigation.cs whole,
data/this.cs the SetValue/Copy lines; not data/this.cs's 993 lines whole)
- Pattern 11, eager placement: none. `Ensure` binds the caller's value into the task's frame at the first write that asks, not at
  the call.
- Pattern 12, second answer (nits):
  1. "Drop the signature of a Data that changed" is two places: `SetValue` writes `_signature = null` (data/this.cs:427)
     and `Changed()` is the same one-liner (Navigation.cs:76); their comments point at each other. `SetValue` should call
     `Changed()`.
  2. "What the landing place holds for this name" is answered three times in variable/list/this.cs: Bind (130-151),
     Ensure (243, `keeper.Holds` / `_variables.ContainsKey`) and Replace (276-279, `frame.TryGet` / `_variables.TryGetValue`).
     `Own` was a fourth and is gone; one `Landing(name)` would take the other three.
  3. set.cs `Binding` (42-43): the non-variable arm returns `value` uncopied for a path deeper than a root, the variable arm
     copies; the two differ by a hidden fork. Fine under immutability, but one `value.Copy(name)` would do for both.
- First check (five tests): no line fails — each line asks of its own data; `Ensure`'s `Copy(_context)` opens nothing.
- Own's removal: a task's first write by root, by path, and at depth stays in the task (probed, TaskTests pin green).

Open: the bench, the NRE Pooling=false probe, the 30-run flake loop, data/this.cs read whole.
