# v91 — 1b1ea5d73 (D2, against v88) and a9c664818 (merge 4153dad80, the os slice)

Verdict: **NEEDS WORK, small** (both sound; two unpinned lines). Next: coder. Throwaway probes (deleted), announced mutations (reverted), trees clean. Bench: not run — load 15–23 the whole window (gate 3).

## 1b1ea5d73 — D2
- **`Carry` cannot bring back a signature or an error here.** `Rebind` copies `held` to `next`, writes `next` (a write that changes it calls `Changed()`, which nulls the signature), then `held.Carry(next); held.Changed()`. `Carry` takes `next`'s error (null: the write succeeded, a failure returned earlier), a signature only if `next` has one (it does not after the write), then `Changed()` nulls `held`'s again whatever was carried. Mutation: drop `held.Carry(next)` → `AChangeThroughAPath_KeepsTheRootsProperties` red (1 of 14).
- **`held.Changed()` has no pin.** Mutation: drop it → `APathChangeTests` 14/14 green. The in-place write (a binding's property, a structure where it stands) would keep the binding's old signature over a value it no longer covers. A pin: a signed binding, a `%x!lang%` write, the binding's `Signature` is null after.
- **`data.Copy` keeps `IsInitialized`.** Callers: `goal.call:115` and `loop.foreach:108` already ask `settled.IsInitialized ? Copy : NotFound` before copying, `Data:155` copies only an initialized one; the others copy a value held. A miss as a `variable.set` value errors before any copy (`VariableNotFound`, same answers at HEAD and on the parent in a probe: set from a missing key, from a missing variable, list.add of a miss). Nothing depends on the old present-null copy. Mutation: drop the line → `APathChangeTests` green, but `VariableSet_BangOnUnsetVariable_IsVariableNotFound` red in the sweep: it is pinned, though not by the branch's own tests.
- The `Landed` copy is gone and the in-place write runs once (the `Hop.cs` read: `found` is the row's copy that dict and list `Child` already make).
- Sweep (`--force`, load 15): green but the two known/unrelated reds `ATeachingFileThatCantBeRead…` and, with the IsInitialized mutation only, the pinned one above.

## a9c664818 — the os slice (security bar)
The os folder is sliced as the root is: `IsUnder(root) ? slice root : IsUnder(os) ? slice os : whole`. The exemption is for the asker's folder and plang's own, never an arbitrary shared ancestor, so the v89 hole (an app placed in a neighbour's `.data` reading its stores) stays shut: a place outside root and os counts every part. `<os>/.data` and `<os>/system/.data/…` are still stores (`.data` is past the os slice). A root inside the os folder is sliced by the root first. No new route.
**Unpinned:** deleting the os line leaves `StoreDeniedTests` 11/11 green (the test os is `/workspace/plang/os`, under no `.data`). Pin it: an os folder under a `.data` ancestor reads its goal, and `<os>/.data` is StoreDenied (a filesystem whose os is a temp path under a `.data` folder).

## Bench
Not run: 1-minute load 15.8 (it was 21–23 earlier); gate 3. The earlier D row (load 22, bytes in band, held flat) stands as the only datum. Rerun for D, D2, G together with the root request ms when the load allows.
