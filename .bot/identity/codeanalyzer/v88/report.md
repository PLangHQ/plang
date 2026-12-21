# v88 — a38cdfbe6 (merge e2c022845), D: every write through a path compares at its root

Verdict: **NEEDS WORK, small.** Next: coder. Probes were throwaway C# (deleted); mutations announced and reverted; trees clean.

## Result
`APathChangeTests` 12/12. Sweep (`--force`, load 14-21): green except the known Modules red `ATeachingFileThatCantBeRead…`.
Mutations: (1) count test back in `Replace` → 1 red (`AddsAtOnce_ThroughOnePath_AllLand`). (2) no compare at the root (`Rebind` writes `held` in place) → 8 of 12 red. (3) drop the copy in `Hop.Landed` (`slot = found`) → **0 red**.

## Findings
1. **No pin for the copy in `Hop.Landed` (deletion test).** A probe with a row holding a stored Data (`set %r.a% = %o%`, `s = r`, write `%r.a.x%`) also stays green without the copy: `variable.set` copies what it stores, so I could not build the case the copy guards. Either show the case and pin it, or delete the copy.
2. **A write that leaves the value as it was runs twice** (`Hop.Landed:110`, `Code.Rebind:76`): once on the copy, discarded, then again on the holder. Idempotent for a property or a structure written where it stands; a deeper step with a side effect would run twice. State it in the comment or make the first write the one kept.
3. **Departure 1 (in place).** Binding properties and a program's structure written in place is the sanctioned exception (158/162: structures swap `Held`; a binding's properties are its own). The store's rule "never the binding changed in place" concerns values; `held` is the store's own binding, which no other name holds (`variable.set` stores `value.Copy(name)`). Accepted; the doc comment should name it.
4. **Departure 3 (`data.Copy` keeps `Parent`).** Retention is real in principle: a copy made from a path read points to the Data it was read from. A WeakReference probe could not isolate it: the old root stayed alive with and without the change (history and the call record hold it). Not shown to leak; not in the bench's request path (below). Left as a note.
5. **Departure 4** (`Set`'s loop takes the binding from `Root.Next.Binding`): fine; `Root.Next!` is safe because a bare root returns before.
6. **Before-hook fires twice when a write loses inside the hook's own run** (`list/this.cs:238-241`): the retry asks `Replace` again, so `Before` runs again; after fires once. Defensible (each attempt is a new value) but an observer counting before-sets sees two. Document it or pin it.
7. **Fork left (pattern 12).** `Code.Set:39` and `Code.Ensure:87` still branch on `CountRaw == 1`; only `Replace` lost it. The ruling that a path change compares at its root is applied to write and change; the bare-root fast path is the same question asked at two more members.

## Bench (`Tools/Bench/run.sh`, birth + request, load 22.3 — over the gate of 3)
Bytes (stable): root birth 52 KB, sub app 2184 KB, request 238 KB; held MB 1.6 → 2.1 → 2.1 → 2.1, flat. All inside the c39d37d0c row's bands (51-52 / 2163-2184 / 235-237). Times (0.21 ms, 19.9 ms, 1.39 ms, 47.2 ms) are not decidable at that load; no A B A B done. The row is not committed. Not a finding.
