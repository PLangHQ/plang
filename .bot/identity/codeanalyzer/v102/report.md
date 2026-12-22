# v102 — identity-check fcdaa8efb (+ 4676b666b): the restore shares a variable's value

Verdict: **PASS**, with one open nit for the coder (below).

## The 3 s first resume
Timed on a quiet machine, in one process, the resume probe (a throwaway test, reverted): first resume **59-82 ms** (it was 3.0 s with `Clone()`, 0.74-0.92 s at runtime2); the 2nd and later **4-11 ms** (were 17-30 ms). Under a load of 10 at the time. The cause was the deep clone's first use in a process; `Data.Copy` shares the item, so it has none.

## Can a resumed run reach a value the snapshot still holds, and change it?
By reading and by probe: no case found.
- list / dict: `Add`, `Insert`, `Set` return a new value, never change in place.
- Probe (nested): `list.add` on `%row.inner%` (a list in a dict) and on `%nest[0]%` (a list in a list), the same snapshot resumed three times: each resume returns `{row: {inner: [saved, added]}, nest: [[saved, added]]}`. Never `[saved, added, added]`.
- A binary: `set %bytes[0]%` is refused ("a binary can't hold an added member"); the asker's own bytes unchanged.
- A host object cannot be in a snapshot.
- `ASnapshotResumedTwice_StartsFromWhatWasSaved_BothTimes` is the pin for the list/dict case.

## Mutations (own worktree, reverted, tree clean)
- the old `variable.Clone().Copy(_context)` put back → `ARestoredVariable_HasTheAppsOwnType(hello)` red, alone. (The `(1)` row stays green: a number's type isn't copied by the deep clone, so that row doesn't pin the fix; the text row does.)
- **Nit: `.Copy(_context)` itself is unpinned.** Binding the row as it is (`Bind(variable.Name, variable)`) leaves green VariablesSnapshotTests, SignedSnapshotTests, VariableSnapshotTests, CollectionEventsTests, CallStackSnapshotTests, CallSnapshotTests, PropertyTests, SystemEventsTests. An assertion that the restored variable's `Context` is the asker's is green without the Copy too, so the rows are already born in the asker's context. The Copy's other job — a new Data, so `set %x!prop%` in the resumed run never reaches the snapshot's own Data — I could not make a test show: my probe (a saved property read before it is set) failed on both sides with "variable not set", so it proves nothing either way. Coder: either one test where a resumed run sets a property on a restored variable and a second resume starts clean, or, if none can tell, the Copy is dead and goes.

## 4676b666b (a refusal's message has one birth)
Read: the message is `Permission denied: {verb} {path.Absolute}` plus `: {why}` in the one constructor; `Unasked`, `StoreDenied` and the illegible folder now hand only the `why`. The same texts as before; the existing pins on the messages stay (wildcard, stores, "nobody is asked for an app in a folder"). Not mutated.
