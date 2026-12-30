# Encryption 2a read in the code (security v10)

Code at 0a74f17fb (the architect's 119c4603b on top: only the plan). Read: `module/crypto/type/encryption/{this.cs,bound/,kind/,serializer/}`, `data/schema/{encryption,signature}.cs`, `data/this.Transport.cs`, `data/this.cs`, `data/this.Navigation.cs`, `Opened` in `wire/kind/plang/this.cs`, `module/crypto/{encrypt,decrypt}.cs`, `crypto/setting/this.cs`, the key's `Encrypt`/`Decrypt`/`Derived`, `View.cs`'s dump change. Two probes in a test file I wrote, ran and removed (nothing of it committed). Pattern: **saved data maps by a view and its tags**, **a value that arrives is named by its receiver**, **the first asker loads it**.

Verdict: **pass**, no critical or high open. I ran `EncryptionTests` as it stands: 99 tests, the same ten red that decision 31 rules on (they are the plan's, not mine).

## Tried to open what should stay closed (reading, and the coder's own tests that I checked cover it)

- One byte of any field changed, a field added, missing, twice, written another way: one error; the AAD holds version, algorithm, part, id, salt and nonce each after its length; the subkey is HKDF over the own part with the salt, the algorithm and the part. Right. A layer from a url or a message, a stranger's file, a file under another's signature (stays closed unless trusted), an unsigned layer, a layer inside a json field, a nested layer: each stays closed (`Opened` returns the layer as read; `Decrypt` reads the inner bytes with `Wire` and never through `Decode`).
- The window: `Opened` opens only when the view is the store's, or when the origin says no end (a file). The wire gives neither. A url or a message answers a window, so it stays closed.
- The key: `Encrypt` refuses an archived key, a key whose lock isn't the one the setting names (this also answers my S1: a goal that says `none` can't close with a key `mylock` closed, it stops), an algorithm this machine can't do, and what is over the cap. The key found for a layer is found by its id from the app's own setting, never from what arrived.

## Your questions

1. **Can a text somebody typed become a live variable?** No, run. A text `a %pw% b` written with `\%` (so literal characters) in a dict and as a value: encrypted, saved, read back: `a %pw% b`, as the same text saved with no encryption and read back. A live `%pw%` in a nested value is rendered at `encrypt` (`Settle` runs with the signature taken off), so what is closed holds no reference; what is read back is read as the store reads, where a text is literal. Nothing opens a reference at the open.
2. **Wiping.** What a lock answers is wiped by the asker, the derived key too (in a `finally` on the open, not on the close: S-a). The plain bytes that are closed and opened are the value's own serialized form: the opened Data holds them as strings and objects as long as the program holds it, and a string can't be wiped, so wiping the byte array buys nothing. Right as it is.
3. **The cap after the closed value is read.** Good enough for what comes from outside: a body from outside is held to the channel's own cap before the reader sees it, the reader walks each character once (no decode, no KDF), and an own-part layer from outside never opens at all. What the cap guards is a file the app itself or a trusted signer wrote; there 100 MiB means about half a gigabyte for one open (the base64 text, its bytes, the plain bytes, the parsed Data) and parallel reads multiply it (S-d).
4. **A kind made up by a sender** (your backlog item). The layer's `type` is a new door onto it, and it is before any signature check: run, 500 layers with 500 different `type` strings (200 characters each), read in the store's view, left 500 more kinds kept in the type list (6 before, 506 after), and the same through a message, since the signature layer reads what is under it before it checks. It costs the sender a byte for each byte kept, which is why I rate it low, but the layer's reader is the one place where it can be avoided without touching the locked core: an algorithm this app has is looked up, and one it doesn't isn't coined (S-b).

## Findings

- **S-b (low, here and cheap): the layer's `type` coins a kind for any text a stranger sends.** `data/schema/encryption.cs` calls `Kinded(algorithm)` for every `type` it reads, before the signature is checked. The own part opens only with an algorithm this app has, so for any other the value only needs to stay closed: keep the name as a text on the value (the layer writes it back as it came), cap its length (32) and its characters (`a-z`, `0-9`, `-`), and call `Kinded` only for a known one. The same cap on `key` (the id): it is held per value, not coined, so only a length.
- **S-a (low): a failed close leaves its derived key unwiped.** In `key.Encrypt` the `Derived` bytes are wiped after the layer is made, not in a `finally`; an exception from the algorithm (a bad length, a processor that can't do it) leaves them. And `ILock.Close`/`Open`'s answer is wiped by the one who asked, so a lock that answers a cached array would have it zeroed under it and every later open fails (closed, never open). Say in `ILock`'s summary that each answer is a fresh array.
- **S-c (the gate, not a finding of the code): while 2b is not in, a value opened at the read is saved open.** `read 'order.plang'` opens it; `save %order%` (and a snapshot, and the cache) write its plain form with nothing said. That is 2b's (rule 29, C3), and 2a alone must not reach apps: files saved by 2a stay good, but a program written for it will believe an encrypted file stays encrypted. It is the architect's to say so in the stage's release.
- **S-d (low): the default cap, 100 MiB, is large for one open.** A smaller default (16 MiB) and the setting stays the developer's; or one open at a time over a size.
- Noted, nothing to do: `DecryptFailed` is one error for a layer that isn't the app's, a key that isn't there and bytes that changed, so a stranger learns nothing of which; a key id that isn't there answers before the AEAD does, a difference in time of one lookup, of an id the file itself names.

## Conditions

- **L-C1** S-b before the layer is read from any message (the reader is already on the wire path).
- **L-C2** S-a, with the `ILock` sentence.
- **L-C3** S-c: 2a doesn't ship without 2b's closing write.
- S-d any time.
