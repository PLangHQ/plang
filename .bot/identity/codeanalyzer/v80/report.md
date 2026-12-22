# codeanalyzer v80 — identity-immutable: 68b4013a2, 4a7316d16, 6f59d9b13, c7f3df741, 1e72e3f6d (3c), 1aa34f717 (3d)

Verdict: **PASS with nits** (no bench yet: the bench agent still holds the main tree; load 7-15).

Run: `./dev.sh test --force` at c7f3df741 and at 1e72e3f6d, niced, in a worktree. Both: Modules 1 red (the known
`ATeachingFileThatCantBeRead…`), every other suite green. The settings-store NRE did not recur in either run.

## Checks asked for (3c)
- **No alias left by the removals.** Throwaway probe (deleted, tree clean): x = {a:{b:{c:{d:1}}}, l:[10,20]}, `y = x`
  as variable.set binds it (Data.Copy), then a write through `%x.a.b.c.d%` (depth 4) and `%x.l[1]%`; and the reverse
  (`%y.a.b.c.d%`), and `y = x.a`. In every case the other name read as it was. (A first probe that bound the same Data
  object — not what variable.set does — leaked, as it should.) Not probed: across a call's parameters, in a task frame
  (covered only by the existing TaskTests pin, green).
- **Signing pins against a mutation.** Mutation: dropped `parent.Changed()` in Hop.Write (reverted). Red:
  AWrittenProperty_UnsignsTheValue, AHeldPermission_CountsOnlyAsItsGiverSigned(tampered),
  APropertyAddedAfterSigning_DropsTheSignature, AnEditedSnapshot_NotSignedAgain_IsRefused. All four named.
- **3(d) alias mutation.** Binding in variable.set and variable.list.Set sharing the Data instead of copying (reverted):
  red are ChangingACopy_LeavesTheOriginalSigned and the new AChangeThroughACopy_LeavesTheSignedValueItCameFrom. Green
  under that mutation: 156's two pins (the forgery, the list add). They guard immutability of dict/list (a write makes a new
  value) rather than the Data binding, so only an in-place dict/list write turns them red. Not run: that mutation is
  invasive (dict.Put rewritten to mutate). Say if you want it.
- **Own's removal.** Ensure binds the task's own Data over the same value before the write lands; Replace compares
  with what the name reads at the landing place. The first write in a task frame landing in its caller's frame is pinned only
  by TaskTests.ATasksWrites_StayInIt (green). I did not probe a first write by a *path* (not a root) in a task. Open.

## Other
- Edit null literal: withdrawn (the literal binds to the rows constructor, which reads as the one null row). Nit: a null
  `ImmutableList` variable also becomes one null row silently.
- own module read-back: guard added at 1e72e3f6d with a pin; I did not re-run it red without the guard.
- 4a7316d16: nothing pins the old `!app.!app` text (git grep).
- Patterns 11 and 12 on the touched files: not run whole; no new finding in the diffs read.
- NRE: not reproduced; dll is the net8.0 build; Pooling=false probe waits for the bench.
