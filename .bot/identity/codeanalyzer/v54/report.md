# codeanalyzer v54 — stage 10 K1, efcbd9850 (merged 86216def2): the identity signs, nothing copied (140, 141)

Verdict: **NEEDS WORK** (one structural finding, one security ruling for Ingi). Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 325/324/0/0/1 skipped. Bench not run (load 8–13).

## Security
1. **A change after signing keeps its signature — yes, every write path.** Probe (throwaway, reverted), a Data signed from `%order%` and bound to `signed`:
   - `set %signed.total% = 9` (member write): signature kept; `%signed!signature.identity%` → `DataHashMismatch` today.
   - `set %signed!note% = "x"` (a `!` property write): kept; same refusal (properties are in the hash).
   - A Data copy (`Copy()`, `Take`): carries the **same layer object**; `layer.Data` is still the original, not the copy. A write on the copy changes the original's total too (the dict item is shared: `copy total 7`, `original total 7`) — the copy and the signed Data are one bag; both keep the layer.
   - Encode of the changed copy writes the stale layer; its Out decode refuses (`DataHashMismatch`).
   - `rebind %signed% = …` is the only one that drops it (a new Data).
   - `Attachment`: `Take` carries it; not covered by the hash I probed (not changed by the probe; `Data.Digest` is the question to ask K1's owner).
   What holds today is only the K3-pending pipeline: every `!signature.*` read re-verifies (`Verified`), so the stale layer names nobody. **The moment K3 removes that (142), the stale layer answers `%x!signature.identity%` for content the identity never signed.** The signature must go with the change: either a write on a Data holding a layer clears it (the layer is the Data's, and a changed Data is unsigned), or the signed Data is read-only. A copy sharing the bag is the same problem one level down (copy-on-write or `Copy` takes a deep value). Ruling is yours; I'd ask for: any write on a signed Data → `Signature = null`, and `Copy`/`Take` carry the layer only when the item is not shared with a writable owner.
2. **Key and `this`.** `Secret` is `[Store, Sensitive]` (not Out/Debug); the delegate is `unsigned => signer.Sign(bytes, secret)`, a lambda over `secret` that is invoked once in the constructor and not stored in the signature; `Sign`'s errors name the identity's name and public key only; NSec's own exception goes through `FromException` (message, not key bytes). The signature constructor hands `this` to the delegate with every field set except `Signature` (null); `ToSigningBytes` doesn't read it, so nothing half-made escapes (the delegate is not kept). OK.
3. **Fixture DLLs match sources.** Rebuilt `TestProvider` and `NoCtorProvider` from `TestFixtures/` into a scratch dir: same size (5632), differ only in the informational version (git hash), PDB id and MVID (150 bytes, all in those regions; `strings` diff = the two lines). Their code is the committed sources'.
4. **`--debug`.** The helper only: a real run builds the app through `Line.App`, which `StartTests` (`--debug`, `:111`, `:177`) and `ExecutorTests` (`:214`, `:438`) already pin; `Root.App` takes the line's words but never starts, so `app.debug` is not made. The tests' hand-set `app.debug = new debug.@this(…)` (also in `ErrorHandleTests`, `DebugTraceWriteTests`) is the same helper gap, not a production miss.

## Patterns
- **One door missing (pattern 12 / stray helper).** "Ask `System.Identity`, check `is not Identity`, call `.Sign(...)`" is written four times: `sign.cs`, `give.cs`, `this.Snapshot.cs`, `plang/this.cs` Encode (each 3 lines, each its own mismatch shape: three return `asked`, snapshot wraps `data<snapshot>.From(asked)`). The app's signing is one question on one element: `actor.System.Sign(data, view, …)` (or `app.Sign`), the three lines once. Deleting one means editing four files → one missing member. Also `Sign`'s `view`/`expires`/`contracts` are the nullable-optional parameters three of four callers pass `null, null` for.
- **Data model gap:** under 140 the signature sits on the Data it signs and a write doesn't clear it (finding above). `identity.Sign` also sets `Signature` on `settled`: when `Settle` returns `this` (a Data with no variable, a variable's Data after `Follow` is a copy, but a literal step Data is `this`) it writes the program's Data; the C2 pin (literal stays unsigned) passes only because `.Data(Ctx)` builds a fresh Data per ask. Worth a note on `Sign` that `Settle`'s `this` is not always a copy.
- **Surface:** `data.Copy(signature)` and `signature.Signed` out, matching 140/141; golden is two lines.
- `Over(bearer)` repeats the constructor's 13 arguments (the old private `Copy` helper is gone): fine, one site.

Next: tester only after the signed-Data-write ruling; the K3 work is blocked on it.
