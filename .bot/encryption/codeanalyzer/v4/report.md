# encryption stage 2a

**Verdict: FAIL.** Read and run at 119c4603b (the production code of 0a74f17fb). The branch has moved to ba87ef909; its production commits are security's and were not reviewed, and they touch none of the files below.

## Findings, by pattern

### 1. A birth fact, not a search: signing again leaves a caught layer under the app's own signature (blocking)
`data/this.cs:87-91`, `module/identity/type/identity.cs:128`.

The setter drops an arrived value's mark when a signature is **removed**, not when it is **replaced**. Rule 33: once the signature it came with is gone and the app signs it, it is a value in a `data`.

Probed: a stranger's file holding the app's own layer is read and stays closed; `sign %got%, write to %signed%`; `save %signed% to 'again.plang'` writes the bare layer under the app's signature; the next run reads it **open**. So a goal that signs what it is handed and keeps it gives whoever caught a layer its content at the next read.

Fix tried and reverted: `settled.Signature = null;` before `identity.cs:128`. Arrived then signed is written as `data`; what `encrypt` made and was then signed stays a layer; `encrypting` has the same ten reds of 100, signing 208 and identity 123 green. In the setter instead it would hold for any later signer. `EncryptionTests.Places` has no `sign` step: that is the test to add.

### 2. One concept, one birth: a literal drops the mark
`set %a% = {"form": %back%}` and `set %b% = [%back%]` (`%back%` opened from a file): `%a.form!encryption%` and `%b[0]!encryption%` are empty, and a dump of `%a%` shows the content (rules 29, 32). Set afterwards (`set %c.form% = %back%`), or by `list.add`, the mark stays and the dump is closed. In 2b this one would be saved open. This is the sixth place. I have not read the render to name the line, nor checked whether a signature survives it.

### 3. A value with no encryption pays
`type/item/wire/kind/plang/this.cs:104`: `await Opened(...)` for every read.

| Bytes per op | parent | 2a |
|---|---|---|
| read, Store / Out | 12,944 / 13,288 | 13,328 / 13,672 |
| write, Store / Out | 19,977 / 26,305 | 20,008 / 26,400 |

`read.Encryption is null ? read : await Opened(...)` takes the read to 13,064 / 13,408 (tried, reverted). The other 120 B and the write's came with the branch; I infer the new field on `data`.

### 4. One question, one answer: identity's two doors differ on a number
`{"publicKey": 5}`: a program's is refused (`identity.cs:197`), an arrived one is taken as the identity `'5'` (`Identity.Read`, then `Wrong` asks only the length). From 9717507ea; before it both took it.

### 5. Names (not blocking)
- `crypto/type/encryption/this.cs:63`: `Id` is the key's id, not this value's. It is `key` in the layer: `Key`.
- `crypto/type/encryption/key/this.cs:113`: `setting.Lock.ToString()` for a text's value; ask its `Letters`.

## Your two questions
- `Data.Decrypt`'s `value is Encryption` (`data/this.Transport.cs`): right as it is. Another owner answering would need a virtual on `item`, which is locked core.
- The key asking its setting whether it is archived: right. Archived is which list it is in, and the setting owns the lists; the key passed in has been loaded through that setting.

## Bench (bytes only, load 9 to 28)
| | sub birth | root birth | sub request | root request |
|---|---|---|---|---|
| c7b68f615 | 35 KB | 2,067 KB | 171 KB | 3,147 KB |
| 119c4603b | 35 KB | 2,058 KB | 172 KB | 3,161 KB |

Root request +14 KB, the rest inside their bands. I did not take the 14 KB apart; finding 3 is part of what a request pays if it reads rows. Times were not read.

## Run
encryption 83, identity 123, signing 208 green. `encrypting` 90 of 100, the ten being the test designer's. No full run, no `plang --test`.
