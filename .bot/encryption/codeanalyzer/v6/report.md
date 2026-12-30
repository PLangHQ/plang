# encryption stage 3, for a friend

**Verdict: PASS.** Nothing found that behaves wrong. Four things to tidy, the first two before the password's part.

## Findings

Numbered; each names its OBP pattern.

### 1. A choice belongs on the element: the reader still knows each part's fields
`data/schema/encryption.cs`, the `if (part == …) else if (part == …)` after `field.Count`. It asks which part once, at birth, which is right. But it also holds each part's field names, count and lengths, while the part writes them (`Layer`) and binds them (`Bytes`): one list, three times, two files. A password makes it a third branch with a third list. Let the reader pick the class by the word and each class read its own fields, answering null when they aren't its set, so `Malformed` stays one error. (With it: the reader births the writer's `Identity` by initializer, `signature.cs` through `Identity.Create(text)`; one of them.)

### 2. A compound of names: `Closed` is two things, and one is another's
`encryption/this.cs` `Closed` is the closed bytes: what it holds, fine. `encryption/key/this.cs` `Closed` (and `Public`'s override) is what each part does to encrypt: it answers an `Encryption`, not a key that is closed. It is the body of `Encrypt` under the other one's name (and `encrypt.cs` has a private `Closed` too). Either `Encrypt` is the virtual one, and the two checks around it (algorithm supported, size cap) are asked by its one caller, `Data.Encrypt`; or it takes a name that says it closes a value.

### 3. Data flows as far as it can: `encrypt` for the app asks for the crypto setting twice
`key/this.cs`, `Encrypt` and `Closed` each `Setting.Get<crypto.setting>`: 456 B of the 1.25 KB below.

### 4. Bytes, before (22be2a055) and after (5467f8611), per call, twice each

| | before | after |
|---|---|---|
| read a signed message that isn't encrypted | 15,478 · 15,280 | 15,281 · 15,260 (no change) |
| `encrypt` for the app itself | 55,390 · 55,386 | 56,635 · 56,635 (+1.25 KB, 2%) |
| the same, on the wire | 1,208 · 1,213 | 1,208 · 1,218 (no change) |

456 B of the +1.25 KB is finding 3. The other 0.8 KB I haven't taken apart; I infer the signing that moved from `Encode` into `Data.Encrypt` and one more async method.

## The order of the checks, against 34
As 34 says: fields (the reader), outer signature (`Decode`), for one that opens by itself the signer against `identity` and none of the app's own (`XWing.Opens`), then each pair: its lock, X-Wing, `check`, the value; then the inner signature holds, its signer is `identity`, its contract is this pair's alone. One swap: the signer is asked before the size (34 has size first). Neither costs a secret.

## Which part is it
Asked once, in the reader. `Opens`, `Decrypt(key)`, `key.View`, `key.Contracts` and the key's close are each the class's own. `encrypt.cs` asks `key.PublicKey.Length > 0`, which is "a name, or a key with a half", as before; a password doesn't pass there.

## Bench
| | 22be2a055 | 5467f8611 |
|---|---|---|
| root birth, KB | 2,068 · 2,060 | 2,086 · 2,083 |
| root request, KB | 3,157 · 3,158 | 3,186 · 3,189 |
| sub birth, sub request, KB | 35, 174 · 173 | 35, 171 |

The root's +35 KB (birth alone: 2,050 → 2,083) arrives with fb17bcfbe and is not stage 3's code: **one empty class added to 22be2a055 costs the same** (2,083 to 2,088). Something in the app's birth resizes at this class count (I haven't found which), and the two later commits add two classes for nothing. No action on this branch; times are unusable, the load was 20 to 90.

## Also
- `sign` with a contract beginning with the word, in any case: `ContractReserved`, and neither the variable nor the answer holds a signature.
- At 5467f8611 six forged and by-hand tests were red. At bc30a893f, with the helper and the names landed, encrypting 169, encryption 84, signing 208: all green. The bytes and bench numbers are from 5467f8611; the commits since change names only in `PLang/`.
