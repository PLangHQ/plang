# 82: the key row's order against its signer — the architect's own read

Written before reading the codeanalyzer's, to compare.

## The chain

1. A first run loops: the key row is saved first (#8), and its signer is the base answer, the app's identity, which asks the identity code; no identity row is saved yet, so the code makes again.
2. Why is the key row signed by the app's identity? It is an own row (`identity/key/setting/this.cs`, `[Own]`), read back only when signed by one of the app's identities (the base `IsOwn`, `type/item/setting/this.cs:131-140`, asks the identity list).
3. Why must the key row be saved before the identity row? So a failed save never leaves a default with no key (#8).
4. Why are they two saves at all? Decision 69 moved the key out of the Identity's written members into "a row of its own beside the identity".
5. Why did 69 need a row of its own? It didn't: 69's reason is that an Identity writes the same in every view, so a signature (66), a snapshot or a stored row never writes the key. That is about the Identity's members, not about which row the key sits in.

**Root:** one fact, a new identity and its key, is split across two rows, each saved and signed on its own. The order (#8), the second signer and the two failure points all come from the split.

## The three

- **a** undoes #8: a failed key save leaves a default that can't sign. Loud, but the app is broken until someone repairs it.
- **b** gives the key setting's copy a field naming whose key the change adds: state carried for one save.
- **c, at the root:** the identity setting holds the keys in a `[Store, Sensitive]` slot of its own beside `Identity` and `Archived`, by public key, as the key setting's dict does today. The Identity's members are untouched, so 69's reason holds: an Identity writes the same in every view and never carries its key. One fact, one row, one save, one signer (itself, 82). #8 holds by construction: the identity and its key are stored together or not at all. The key setting and `Keep` go; `Default.Key` reads the slot.
- c's cost: it reverses 69's "a row of its own" (not its reason), and removes a settings class added in stage 1.

## Comparison with the codeanalyzer's (read after this was pushed)

- **The same:** the conflict is real; a undoes #8; b is out.
- **Better in its:** b is worse than state carried: if the identity row's save fails after the key row's, the orphan key row is signed by a key the list doesn't hold, so the next read refuses it as foreign (SettingForeign, 403) and the app can't make an identity at all.
- **Where we differ:**
  - it reads c as a key slot on the Identity, which would put the key in every signature again (69). My c is a slot on the identity *setting*, beside `Identity` and `Archived`, a dict by public key as the key setting holds today; the Identity is untouched and a signature never carries it. Its own atomic fallback (a stored `identity.kept` type in the list) is the same one-row idea, with a bigger change.
  - its d (flow-local pending in the identity code, plus removing the first row when the second fails) brings back the pending state Ingi turned down in 82, and adds compensation for a split that c removes.
- **Lesson:** a proposal that names a slot must say whose slot; the coder's c read as either.
