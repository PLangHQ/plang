# Encryption stage 3 as built (771f50eec, merge of 7e5108256 + 4f1a165c3), security v13

Read: `XWing.cs`, `key/Half.cs`, `key/pair/this.cs`, `key/this.cs`, `data/this.Transport.cs`, `data/schema/encryption.cs`, `Opened` in `wire/kind/plang/this.cs`, `sign.cs`, `module/key/code/Default.cs`. Ran: a probe file (test code, removed, never committed) on the real app, `EncryptionTests` 170 tests with it. Patterns: a value that arrives is named by its receiver; one door; the value answers.

Verdict: **PASS**. Nothing critical or high. One red suite to fix (S1), two lows.

## Ways tried (a line each)

| Way | Result |
|---|---|
| caught Bob→Anna layer, sent in by Eve under Eve's outer (real wire path, coder test `CaughtAndSentInByAThird…`) | stays closed: Eve's `sign` writes the layer as a value in a data (rule 33), not as the root layer. Passes. |
| same layer, explicit `decrypt` | opens (success). The known replay of v12 §4: medium by design, by decision 35 has no end and no `written`. Unchanged. |
| Bob closes what Anna wrote for him again for Carol | opens only as Bob's, if signed for Carol's pair: coder test passes. Hand-forged (explicit decrypt): signed for Bob's pair or by Anna → `DecryptFailed`. |
| the app's own file (own part) sent as a message | stays closed (`Own.Opens` needs `kept`; coder test passes). |
| a friend's message saved, then read | the file is a value in a data, not the layer: closed on reading (kept, `XWing.Opens` needs `!kept`). B1/B2: signed by the app and looped back as a message → closed; explicit decrypt opens (the app's own act). |
| one signed for another pair | `DecryptFailed` (explicit decrypt of a hand-made layer) |
| inner signer is not the layer's `identity` | `DecryptFailed` |
| no contract, two contracts | `DecryptFailed` |
| Eve claims Anna wrote it, inner by Eve | `DecryptFailed`; under Eve's outer it can't open by itself either (identity ≠ outer) |
| Anna's app signs a layer and loops it | closed (outer by the app, layer by another; own signer is `IsOwn`, refused) |
| a layer inside a layer for Anna | one layer opens by itself; the inner stays closed (`ReadBuffered` never opens, only `Decode` does); a second `decrypt` peels it. No recursion, no depth to guard. |
| `sign` with `plang encryption for …`, `PLANG ENCRYPTION` | `ContractReserved`, the message left unsigned (`!signature` none after), nothing cached (`Cacheable = false`), and nothing written between: the refusal is asked of the signed copy, which is dropped. |
| `sign` with ` plang encryption` (leading space), two spaces, a zero-width space | allowed, and harmless: the opener compares the one contract **exactly**, so no spelling that isn't the exact word opens. |
| a bad half: all zero, random 1216 bytes, 1215, 1219 | `EncryptionKeyInvalid` or `CreateItemDeclined`; no throw. |
| key record out of a dict / a file | a friend's key (coder tests pass); a whole key read in `Out` view comes back a `Half` (no secret): by code. |
| libsodium | see below |

## libsodium by plang itself

- Lengths: `Encrypt` checks the half is 1216 before the call, `Decrypt` checks ciphertext 1120 and secret `secretkeybytes` before it; a wrong one is `null`, never a call. `crypto_kem_xwing_enc` returns -1 for a half it refuses (zero and random were refused: `EncryptionKeyInvalid`); `_dec` always answers 0 (implicit rejection), so only `check` tells a wrong pair, which is how it is built. `sodium_init` is asked at each pair's birth and a failure is thrown, not ignored.
- Wiped: the lock's secret (`secret.Value`, the array the pair held), `shared` and `derived`, on every path including the `shared == null` return and the `finally` in `Closed`. Not wiped: `plain` (the app's own value, held as a string anyway) and the 16-byte `check` (it is written in the layer).
- A bad half from outside can only hurt the sender who passes it to `encrypt`.

## Findings

- **S1, test suite (the one to fix): six of the forged-layer tests are red at this commit, the control among them** (`OneMadeByHandAsThePlanSays_Opens` ×2, `SignedForAnotherPair…`, `AnInnerSigner…`, `WithNoContract…`, `WhatWasWrittenForBob…`). Cause: their `Sent()` signs the layer with `identity.Sign`, and since a28b8a16e a signed arrived layer is written as a value in a data (`@schema` = `data`), so the message they check isn't the root layer. So **the by-itself verdicts for hand-made layers are not proven by the suite** (the control doesn't open). I ran the same layers through the explicit `decrypt`, which asks the same `XWing.Decrypt` (inner check, signer, one contract, exactly), and every refusal held and the control opened; by-itself adds only `Opens`, which I read. Fix: put a hand-made layer on the wire the way its writer's own code would (the layer as the signature's value), or open a test door for it; not `Sign`. Until then those six are reds nobody should merge over.
- **S2, low: an opened friend value saved is saved open** (probe A1–A3, the v10 S-c gate): `save %got%` writes the plaintext as a value in a data under the app's signature; after the next run `%r!encryption%` is none and the signature is the app's. Rule 29's whole-closing is Ingi's, so this is the same one carried, but note what it adds for a friend: **Bob's words become app-signed** and who wrote them (`got!encryption.identity`) is gone after the save. A docs sentence, until 2b.
- **S3, low: only `AppException` and `JsonException` are caught at the open** (`encryption/this.cs` `Decrypt`). `DllNotFoundException` / `EntryPointNotFoundException` from `pair` (a key row copied to a machine with no libsodium) would escape the read of a stranger's message. Needs a keyed app on such a machine, so low; answer it as `failed`, or ask libsodium once at boot as stage 1's self-test does.

## Carried, unchanged

v12 §4 replay on explicit `decrypt` (medium by design; decision 36 names the age fact), pairs tried per stranger (latent until a real lock), E3 Ingi's.
