# codeanalyzer v64 — fb9270d96 (merged 96ed56e96): `variable.Change<TAs>` calls `data.Changed()`

Verdict: **PASS**, one open exposure that is the aliasing already parked (150). Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 326 / 325 pass / 0 fail / 0 stale / 1 skipped (the builder's rebuild of the two tamper goals is in). Bench not run (load 12–18).

## Re-run of the probe (throwaway, reverted, tree clean)
Signed list variables, edited by the list actions, then `verify`:
- `list.add` → layer gone, `verify` `NoSignature`, content `[1,2,3]`.
- `list.remove` → layer gone, `NoSignature`, `[2]`.
- `list.reverse` → layer gone, `NoSignature`, `[2,1]`.
- `list.set` (index 0 ← 9) → layer gone, `NoSignature`, `[9,2]`.
All four were `layer=True` + `DataHashMismatch` before.

## Any in-place door left besides `Hop.Write` and `Change<TAs>`?
- **Handlers:** `list/` mutates only through `Change<>` (`add`, `remove`, `reverse`, `set`). `list.query` `order` sorts through `rows.Sort(...)`, which builds a new list (read, not an in-place edit); `variable.remove`/`clear` remove the variable, no value change. There is no `dict`/`text`/`json` action module that edits a value. `merge` is not an in-place door: `set` binds a new Data.
- **Mutators called directly:** `SetValueDirect` is called only at the two copy doors (`set.cs:44`, `variable/list/this.cs:110`), on the copy being born. The item mutators (`Place`, `Put`, `Enroll`, `Remove`, `Reverse`) are reached from handlers only inside `Change<>`/hops.
- **`Properties` writes from C#:** the 23 sites write onto fresh result Data (`terminal`, `http`, `llm`, `test.report`, `event.call`, `give` before it signs) or `Data.Set`'s own `Property.Add` (hop-reached). None targets a signed variable's Data in place.
- **`Replace`/`Ensure`:** bind a new Data or an empty dict.
So the two doors are the whole set today.

## The remaining exposure: a shared item changed through its alias
Probe: `inner` is a signed dict; `list.add %inner% to %outer%`; then `set %outer[0].n% = 5`. Result: `inner` now reads `{n: 5}`, **still holds its layer**, `verify` → `DataHashMismatch`. The hop dropped the layer on `outer`'s element Data (a Data over the *same item*), not on `inner`'s Data. This is the v58 open gap (`Enroll`/`Place` copy the Data, share the item) meeting 147: once K3.2b removes the read-time verify, `%inner!signature.identity%` names the signer for content that changed. It is **not new in this diff** and not reachable by `Hop`/`Change` alone; the root is the one parked for the immutable-values branch (150). The two options until then (the architect's call, not a coder change here): leave it with the pipeline's verify at read for K3.2b, or make `Enroll`/`Place` take their own copy of what they keep (inside the container types, no new surface, as I said in v58).

## First check (the five tests) and patterns
- The added line sits in `Change<>` after `then` succeeds, before `Replace`: T1 (the edit door tells the Data it changed) and T3 (it would change if `Data` changed how it drops a layer: it calls `Changed()`, the Data's own logic). Right class and right depth; the comment ("a write or none to follow") states a present fact.
- Pattern 12: the second door now answers like the first (both end in `Changed()`); pattern 11: none.
- Pin: `AnEditInPlace_UnsignsTheList` ×4 matches my probe; mutation-checked by the coder.
