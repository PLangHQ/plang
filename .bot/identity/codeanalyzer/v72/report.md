# codeanalyzer v72 — identity-immutable ea952d8d5 "a use never writes the holder"

Verdict: **PASS with one open decision** (the second door, below). Behaviour is right; mutations: guard-open red, carry-drop caught by one test.

## Mutations (announced, reverted, tree clean)
- A: `Value(asker)` without `Carry(use)` and the `_item` write: only `SignedSnapshotTests.APlangReadThroughAFile_GoesOn` red. AFailedUse, ArrivedSignature, VerifyAction and ListKey stayed green: no NonceReplay red in those classes. The carry is pinned by one test.
- B: the guard opens the binding with plain `Value()`: `AFailedUseTests.AVariableWhoseUseFails_IsReadAgainAtItsNextUse_ThroughAnActionThatOpensIt(crypto·hash(Data=%doc%))` red. Pinned.

## 1. Pattern 12 — second door?
Yes: `data.Value(asker)` is a second answer to "open this binding" beside `Value()` on the locked `data`. It is `internal`, so not plang-visible, but it is a member others call: a proposal for Ingi, not built on judgement. Who still opens with plain `Value()`: every holder of the stored binding that does not go through the variable's door: `context.Variable.Get(x)` then `.Value()` (12 `Variable.Get(` sites in `PLang/app`, not individually audited), a handler whose slot is the binding itself. Those keep the sticky failure; only a `%x%` slot read through `variable.Value(data)` is protected.
## 2. The guard
Opening the slot is enough: `prop`'s item is the variable, `variable.Value(data)` is the door (`variable/this.cs:209-229`), which already gives the use its own Data. The `IsVariable && Code.IsLookup` test stays, so a method-calling variable is still left to the action (the guard never reaches `Value()` for it). The guard then needs no `Start` and no door of its own, and `Value(asker)` has one caller, the variable. Not tried: one difference to check is that a typed `Data<T>` slot's `Value()` converts to T, so a type mismatch would answer earlier than the null check does today. The guard already returns `slot.Error` on a failed read (the comment says the action answers; the code refuses), so the failure path is unchanged.
## 3. The carry
Not a new kind of write: plain `Value()` already narrows `_item` on the binding (`data/this.cs:391-392`) and the item writes the failure on it; `Carry` adds Error/Signature/Attachment of the same read. All are caches that give every run the same answer (the allowed exception). Memoizing the decode on the content item would not do alone: `Copy` of a signed Data takes `_item.Copy()`, so a copy does not share the item's memo; that is why the carry is needed. The root-level change is that a failed read does not write onto the Data it was asked through (the item answers, the Data decides): locked-core size, not for this branch.
## Shape I'd choose
Guard calls `prop.Value()`; `Value(asker)` stays private to the variable's door (or the variable builds its own use Data inline and carries). Pin the carry with its own NonceReplay test (A shows one).
