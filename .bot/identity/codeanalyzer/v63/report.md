# codeanalyzer v63 — dd9c13f93 (merged 8f20f38d9): K3.2a, 147 (a change drops the signature), shaped by 154

Verdict: **NEEDS WORK**: one reproduced second write door that keeps the layer. Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 326 / 323 pass / 0 fail / **2 stale** (the two tamper goals awaiting the builder's rebuild, as stated) / 1 skipped. Bench not run (load 8–10).

## Security — is there a write into a signed Data that doesn't pass `Hop.Write`? Yes (reproduced)
Probe (throwaway, reverted, tree clean): sign a variable, change it, ask `%x!signature.identity%` and `verify`.
- **Through `Hop.Write`** (all drop the layer, as intended): `set %sd.total%`, `set %sd2!note%`, rebind `%sd3%`, add a member `%sd4.extra%`; a received Data changed (`%arr.total%`) holds none.
- **Through `variable.Change<TAs>` (`variable/this.cs:159-175`): the layer stays.** On a signed list: `list.add` (`[1,2]` → `[1,2,3]`), `list.remove` (→ `[2]`), `list.reverse` (→ `[2,1]`): `layer=True` after each. Today they are caught by the read-time pipeline (`!signature.identity` → `DataHashMismatch`, `verify` → `DataHashMismatch`), **exactly the pipeline K3.2b removes**; when it goes, `%list!signature.identity%` names the signer for content they never signed. `list.set` is the same door (`Change<>` users: `add`, `remove`, `reverse`, `set`). Cause: the in-place edit door changes the bare name's own Data (`Content(context)` → `then(value)`) and `Replace` writes nothing for a bare name holding that instance, so nothing reaches a hop. 
- Other writers into a Data's value outside `Hop`: `Data.Set(key,…)` is called only by `Property.cs:85`/`Index.cs:61` (hops) and `this.Navigation.cs:52`; the item `Set` overrides (`step`, `module`, `test.node`, `setting.module`) are reached through it. `foreach`'s item and a goal call's out-parameters rebind a root (a new Data, no carried layer). `set %x%` merge/`Replace`/`Ensure` bind a new Data or an empty dict. No other in-place door found; `Properties.Set` from C# (`this.cs:511`) writes an unsigned failure's own bag.
- **Root-level fix (T1/T3):** `Change<TAs>` is the second door for "a value changed in place"; after `then` succeeds it must tell the Data it changed: `data.Changed()` beside `Replace`. Not a flag, one line, in the owner of the in-place edit. Pin: sign a list, `list.add`, assert `NoSignature`/no layer (the probe).

## "Signed afresh by its sender": can the far end mistake it for the original signer?
Probe: A-signed value arrives (our app plays both), `set %arr.total% = 7` (layer gone), forward through `Encode`: far end **accepts**, signed by our identity with a fresh nonce; the original's layer is not carried. The original layer is gone with the change, so nothing on the wire names the first signer for the changed content. Nested Data that arrived signed and were **not** the changed ones keep their own layers (they stay verifiable as the original signer's, which is true). I could not distinguish two identities in one app, so "signer is the forwarder" is read from the layer's identity = ours, not observed with two apps.

## Is each flip's new claim true?
- `AnEditedSnapshot_NotSignedAgain_IsRefused` → `SnapshotUnsigned`: true: the edit goes through a hop, drops the layer, `resume.cs:49-52` answers `SnapshotUnsigned` 403 before verify and before anything runs. (A file edited below plang still reaches `SnapshotSignatureInvalid`, `:56-59`; the tamper pin for that case is the file-edit test, unchanged.)
- `AChangedSignedValue_…_IsSignedAfreshByItsSender`: true per the probe above.
- The 13 `VerifyActionTests` flips and the two tamper `.goal` (`NoSignature`): consistent with the probe's dropped layer; the goals' `.pr` are stale until the builder rebuilds them (state, not a defect).

## First check (the five tests) and patterns 11/12
- `Hop.Write` → `parent.Changed()`: T1 (the hop touches the parent Data's state) is a jump (`Changed` is on the Data, which owns what dropping means); good. The logic "a write changed this Data" lives with the write door: correct level, and the removed `data.Set` call was the same logic at the wrong depth (only the leaf, not the chain).
- `Landed` private split (`Hop.cs:76-97`): the write body moved into `Landed` so `Write` can wrap it: fine, no logic change. Naming: `Landed` is a past-participle noun-ish verb; nit.
- **Pattern 12 (second answer):** two doors for "this value changed": `Hop.Write` (tells the parent) and `variable.Change` (tells nothing). One concept, two births of the same fact; the second is the finding above.
- **Pattern 11:** none (nothing prepared eagerly).
