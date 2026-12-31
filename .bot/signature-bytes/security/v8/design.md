# signature-bytes v8 — 566cbf08e0 (merged at 1db022e2cd): a layer is taken only under a signature reader

Diff read: `data/reader/this.cs:102` now `reader.Arrival != null && IsSigned`, the view is not asked; the signature-as-a-value reader (`signature/serializer/Reader.cs`) gives its read a non-top Out arrival, so the record right under a signature that is a value may hold a layer, and it returns `Sender` with `data.Signature = null`.

Probe (throwaway partial, deleted; git status clean): Eve signs a run (`snapshot`) whose body holds Bob's signed message
- raw as a value in the body: arrives as Eve's; reaching it answers `ReservedKey '@schema'` (read as a dict, refused); no Data holds Bob's signature.
- in a list in the body: the same.
- as a value of the type `signature`: arrives; the nested value is a signature item; `%x!sender%` null, `%x!signature%` empty: the Data holds none, as stated. `verify` checks its bytes.
`got!signature.identity` is the one top signature on each (the sender's).

Result: no layer a Data takes as its own signature comes from a stranger unchecked. The difference from v7 (a run's body read when asked) is fine for that reason. `EncryptionTests` 788 run, 0 failed on this commit when run alone. One run with my probe added showed `ASignatureThatIsAValue_OverAForgedLayer_SaysNothingOfIt(dict)` red once and green on rerun without it: look for a test-order or shared-state flake in that row (not a way in).
