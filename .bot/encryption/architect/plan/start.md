# encryption: a value only the right one can open

Branch `encryption`, from runtime2 with `birth-cost` in it. Ingi said go 2026-12-30 (decision 20). Worked the heavier way (Ingi, 2026-12-28): security reads the design before a test is written, and each stage is reviewed before the next one starts, since an encrypted value lives in files for years and a mistake in its shape can't be taken back.

## Why

plang can't encrypt. `crypto.encrypt` and `crypto.decrypt` are in the vocabulary and refuse (501). v0.1 can, for the app itself and with a password, but not for anybody else. An app that keeps something private, or sends something only one friend may read, has no way to do it.

## What the developer sees

```plang
/ for the app itself, with its default key
- encrypt %order%, write to %secret%
- save %secret% to 'order.plang'

/ read again it is open, changed and saved it is encrypted again
- read 'order.plang', write to %order%
- write out %order!encryption%
- set %order.total% = 9
- save %order% to 'order.plang'

/ the app's keys: each has a name, for people, and one is the default
- create encryption key 'work'
- set 'work' as default encryption key
- rename encryption key 'work' to 'office'
- list encryption keys, write to %keys%
- archive encryption key 'office'
- unarchive encryption key 'office'
- encrypt %order% with key 'work', write to %secret%

/ for a friend: at the friend's app, then at yours
- get my encryption key, write to %key%
- save %key% to 'friend.plang'

- read 'friend.plang', write to %key%
- encrypt %message% for %key%, write to %secret%

/ with a password, which the app never saves
- encrypt %x% with password %password%, write to %secret%
- decrypt %secret% with password %password%, write to %x%

/ encrypted in the step that saves it, with all that `encrypt` can say
- save %report% to 'report.plang', use encryption
- save %report% to 'report.plang', use encryption with key 'work'
- save %report% to 'report.plang', use encryption with password %password%

/ another algorithm, for the run or for one step
- set %!crypto.setting.encryption.algorithm% = 'aes-256-gcm'
- encrypt %x% with aes-256-gcm, write to %secret%

/ another way to lock the keys themselves
- load code 'mylock.dll'
- set %!crypto.setting.lock% = 'mylock'
```

- Any value can be encrypted, and the same value comes back: an order an order, a decimal a decimal.
- `%secret%` shown is scrambled text. It says that it is encrypted and how, never what is in it or its type.
- `decrypt` needs no key named: the value says which one it was made with, by an id. A renamed or archived key still opens what it closed.
- With no key yet, the first `encrypt` makes the default one, as the first signature makes the default identity.
- A key's name never leaves the app, and no name is taken from outside: a key or an identity that arrives is its public key and nothing more, whatever the bytes say. The same for an identity, from this branch on.
- A channel needs nothing said to it. What is encrypted goes through it as anything else does.
- What a friend sends encrypted over the wire is there to use, with no `decrypt`. So is what is read from a file the app encrypted. `%order!encryption%` says that it came encrypted, and how, and it stays when the value is changed: saved to a `.plang` file again, it is encrypted again.
- Only plang's own format holds encryption, as only it holds a signature. Saved to a `.json` file, a value is plain json.
- `decrypt` is for a value closed with a password, for `%secret%` as `encrypt` just made it, and to take the encryption off, so the next save is open.
- There is no delete: what a deleted key closed would be lost for good.

## The shape

**Encryption is a layer of plang's schema, beside `signature`** (Ingi, decision 15; the shape is his from 2026-06-15, `.bot/compare-redesign/coder/schema-layer-design.md`, "Confirmed layer convention"). `@schema` says which layer, `type` says which algorithm, and the layer below lies in `value`:

```
{"@schema":"encryption", "type":"xchacha20-poly1305", …what the opener needs…, "value":"<the closed bytes>"}
   the closed bytes: {"@schema":"signature", …, "value":{"@schema":"data", …}}
```

The closed bytes are plang's own format, whole: a Data closes itself with what `Encode` writes and opens with what `Decode` reads. `Encode` signs every Data that has no signature, in every view, so what is closed is always signed, for the app itself too.

**What the locked core gets** (Ingi, decision 20): a reader for the layer in `data/schema/`, beside `signature`'s; `Encryption` on `data`, beside `Signature`, seen by plang as `!encryption` and set only by a read; and `data.Encrypt` and `data.Decrypt`, which do nothing today, get their work: `Encrypt` takes the key and the algorithm, and both are awaited (a password's key comes to `Decrypt` in stage 4). Everything else new is the crypto module's and a new `key` module's. Anything more in the locked core waits for Ingi.

**A key** (NEW, the type `encryption.key`, `module/crypto/type/encryption/key/this.cs`; `key` alone is a dict's key already, `type/item/dict/key/this.cs`) follows `Identity` (`module/identity/type/identity.cs`): a name (saved, never sent), an id (the same), the pair's kind (`xwing-11`, sent, since a later draft's halves look alike), a public half (sent), a secret (`[Store, Sensitive]`), when it was made. A friend's key is the same type with no secret and no name, as a friend's identity is.

**Data encrypts itself** (Ingi, decision 13). What is closed is the Data whole, and only the Data knows what that is, as it knows how to write itself and give its digest (`data.Digest(view, kind, context)`: the Data gives itself, the kind does the math). So `data.Encrypt(key)` writes itself and hands the bytes to the key, and answers the Data that holds the encrypted value; `data.Decrypt()` asks the encrypted value it holds. Both exist today and only hand back what they are (`data`, the transport file).

**A channel knows nothing of encryption** (Ingi, decision 15). It writes bytes and reads bytes. What `encrypt` closed is written as the layer it is; what came encrypted is closed again by the save (decision 42), never by the format or the channel. What it reads goes through plang's format, which sees `@schema: encryption` as it sees `@schema: signature`, and from that knows what it holds.

**It opens by itself where it is read, and the Data remembers it** (Ingi, decision 18). A message a friend encrypted for the app, and a file the app encrypted, are read as what they hold. The Data then holds `Encryption` beside `Signature`, reached as `%order!encryption%`: the algorithm, and which of the app's keys. A change to the value makes the signature invalid, and it goes (`Changed`); the encryption says how the value is kept, not what it is, so it stays. A write in plang's format to a file or the store asks for it, and closes what it writes again, signed first by the app. A program can't set it, as it can't set who signed.

Mine, told to Ingi before he said go: sent or shown, the value goes out open (signed, as all that is sent), since the receiver has no key of the app's; a friend's message, saved, is closed with the app's own default key; a value that holds something that came encrypted (`%report.order%`) is saved open unless the step says to encrypt it (decision 42). What is taken out of it (`set %total% = %order.total%`) is a value of its own and isn't encrypted: a limit for the docs.

**The key does the math,** and says how the Data is written for it (its view), so the step doesn't choose that.

**A named key has two parts, each with a secret of its own,** and the developer sees one key:

| Part | What | Closes | Ever handed out |
|---|---|---|---|
| its own | 32 random bytes | for the app itself, written as plang's store writes it, secrets and all | never, and it has no public half to hand out |
| for others | an X-Wing pair | nothing here; a friend closes with its public half and this app opens | its public half, by `get my encryption key` |

A friend's key is the public half alone. A password makes a key that is saved nowhere. Which part closed a value is said by the value, bound into it, and is what `decrypt` trusts by (rule 8 below). So `with key 'work'` and a friend's key are one thing, `key`, in what a step says of its encryption, and nobody asks which kind it is.

**The app's keys** are an own setting of the System's, as the identities are (`module/identity/setting/this.cs`): the ones in use, the first the default, and the archived. The two want the same class for "a list of named things, one of them the default, some archived", and can have it with nothing added to the core (the coder's trace 1): an abstract setting of named things in `module/setting`, from which both derive, each keeping its own two lists and its own `[Own]`. What changes such a setting (one change at a time, on a copy, saved once) is shared the same way.

**An encrypted value** (NEW, `module/crypto/type/encryption/this.cs`) is what a Data holds after `encrypt`: its kind the algorithm, and in it the nonce, the closed bytes, and what the opener needs (the key's id; for a friend X-Wing's part; for a password the salt and the numbers). It writes itself as its layer.

**What is closed** is the value as plang writes it, whole: type, value and what is on it (`%x.note%`). For the app itself as its store writes it, with what is about it too (`%x!note%`, decision 60). For a friend, and with a password, it leaves the app: `View.Send` judges it first, so a secret the step names goes, and one inside something bigger stops the step and is named. For a friend the hash of the friend's public half is in what is signed, as a contract of the signature: contracts are in its signing bytes already, so nothing in the signature changes.

**The algorithms** are kinds, as a hash's are (`module/crypto/type/hash/kind`), so the kinds are the list, a DLL can bring more, and `%!crypto.setting.encryption.algorithm%` is a choice of them, as the signing setting's `Hash` is. The crypto module has no setting today, so this is its first.

| What | With | From |
|---|---|---|
| the value | XChaCha20-Poly1305, or AES-256-GCM | NSec 26.4.0 has both |
| a key to a friend | X-Wing (ML-KEM-768 and X25519) | libsodium 1.0.22, which NSec brings; NSec has no door to it, so plang calls libsodium itself |
| a key from a password | Argon2id: 64 MiB, 3 passes, a random salt, a setting | NSec has it. The numbers are written in the value, and a value that asks for more than 1 GiB or 10 passes is refused |
| every single value | a key of its own, derived with HKDF-SHA256 from the key, a random salt and what it is for | NSec has it. No key is ever used as it is, so two algorithms or two uses never share one |

**The lock** (NEW, `module/crypto/code/ILock.cs`, an `ICode`): closes a key's secret when it is saved and opens it when it is read. plang ships `none`, which leaves it as it is. A saved key says which lock closed it.

## How it stands on the code (read 2026-12-30, from the write to the read)

| In the code | What it means here |
|---|---|
| `plang`'s `Encode` signs a Data with no signature and keeps one it holds (`type/item/wire/kind/plang/this.cs`) | `encrypt` signs a copy of its own, always: an order somebody else signed would go to the friend under a signature that isn't for them |
| the outer signature hashes what `data.Output` writes, and the write goes the same way (`data/this.Output.cs`, `View.cs` `Record`) | a Data that holds an encrypted value is written as the layer, with no `@schema: data` around it, in one place that both pass. Where is the coder's to trace first in stage 2; it is private, inside the locked serializer |
| a signature kept as a value is a row whose value is its layer, read by the layer's own reader (`type/item/signature/serializer/Reader.cs`) | an encrypted value inside a dict or a list (`%order.card%`) is written and read the same way, and stays closed until `decrypt` (rule 26) |
| a property holds a value and refuses any layer but `data` (`data/Properties.cs`), and its writer puts `data` around what it holds | an encrypted property works as it is |
| `Decode` for another's bytes counts the nonce once, and the same bytes again are `NonceReplay` | `decrypt` of the same value twice would fail the second time. An encrypted value is opened once and keeps what it opened to, as a file's content does (`content.Decoded`) |
| `copy` copies a file's bytes, and a json file read and saved unchanged is its bytes (`KeptFileTests`). A `.plang` file read and saved is opened and written again (`content.Open`), against that rule | not needed here, as what a file held encrypted is still encrypted when it's written again. In the backlog |
| the same `.plang` file read twice in one run is `NonceReplay` today, unless the read says to ignore it | the same for an encrypted file; not changed here |
| a channel, a file, http, a program's lines and the store all read through `Decode` | the layer is met in one place |

**From the coder's trace 2** (`.bot/encryption/coder/trace-2-the-root-layer.md`), for stage 2:

- The root is written in one place and read in one, plang's `Encode` and `Decode`. The pass that hashes the value for its signature meets every record in it, so it can note that something inside came encrypted. A write with nothing to close costs what it does today, and one that closes costs one pass more.
- `Encode` can't tell a file from a message, and needn't: the save closes the value before it is written (decision 42), so nothing is added to the format.
- Whether a value stands as the file's own layer is the Data's to say, by its own `Encryption`: `encrypt` and the closing write put the layer there, as a signature stands on its Data, and a Data whose value arrived encrypted has none. An opened `%order%` has one too, so what is asked is whether the value is that same layer. No type check, no new virtual, and a copy that loses it is written as a value and stays closed (rule 33). Confirmed by reading in the coder's trace 3; `Clone` and a retype make another object, so each gets a test.
- A list that came encrypted and is added to another joins without its Data (`list.Enroll`, `Spread`). By decision 42 nothing looks for it there, so it stays as it is.
- A snapshot is written by the goal's format, and what its variables hold is in it open, as in any value that isn't encrypted itself (decision 42). It lies in the app's own store, which the file system's setting would cover one day.

## What must hold

Shape, which can't be mended once a value is saved:

1. Everything outside the closed bytes is bound into them, as one fixed string of bytes with lengths and a version (`v: 1`), never as json text: the algorithm, which part closed it, the own key's id, the salt, X-Wing's part, a password's numbers, and for a friend the writer's public key. The layer is read strictly: a field it doesn't know, one given twice, or a name, properties or a signature on it is refused.
2. An own key's id is random and says nothing. A value for a friend carries no id: the one who opens tries their pairs, those in use before the archived, and the tag says which fits.
3. **Who a value is for is signed with it**, as a hash of the whole public half it was closed with (a contract of the signature), compared with the pair that opened it, never as an id the friend's key came with: an id somebody chose for themselves is a name from outside, and Bob could give his key Carol's.
4. The value for a friend is signed first and closed after. The other way round, anyone can take the signature off and sign it as their own.
5. X-Wing's kind is `xwing-11`, the draft that libsodium 1.0.22 follows byte for byte (security ran the draft's test vector). A later draft is a new kind, and this one stays for good. plang calls libsodium's `crypto_kem_xwing_*`, never the general `crypto_kem_*`, which may change under it.
6. The encrypted value carries nothing of what is in it: no name, no property, no type, no signature of it. Its length shows, and the docs say so.

Opening:

7. Every failure to open is one error, `DecryptFailed`, whatever was wrong. X-Wing's own answer is never trusted: a changed one gives another secret and no error, and only the tag tells.
8. **What a friend or a password closed is from outside**, and is read as anything that arrives from another app is (never in the store's view): its signature checked, and a variable, a path or an action in it reaches nothing here. The nonce and the window are the outer signature's, not the inner one's (decision 34). Only what the app's own part closed is read as the app's own.
9. A value for a friend that isn't signed, or was signed for another key, is `DecryptFailed`. One closed with a password is signed by whoever wrote it, for nobody in particular, and is believed no more than anything from outside.
10. A size is capped (a setting, as `archive`'s `max`), before its characters are decoded and before any key is worked out, and nothing is allocated by a length the value only claims. How many passwords are worked out at once is capped too.

Keys:

11. A nonce, a salt and a key come from the machine, never from `%GUID%`.
12. Two first `encrypt`s at once make one default key.
13. A lock is always asked for by the name in the setting, and `code.setDefault` refuses one. One that is named and not loaded stops the step, and never falls back to `none`.
14. A key whose lock isn't the setting's opens what it closed and closes nothing new. An `encrypt` that would use one, named or the default, stops and says so. The lock's name and the key's id are bound into what it closes. A new setting locks new keys; locking the old ones is a step of its own, which comes with the first real lock. (Tests: stage 1 pins the closing, `KeyTests.Lock`, with a lock of the test's own. Stage 2 pins what uses a secret: `Open` gets the same bound, only the key's own lock opens it, and such a key closes nothing new.)
15. A secret stays a secret: `****` where it is shown, and after `decrypt` what was `sensitive` is so again. A password is in no error and no property, and an empty one is refused, never the default key instead.
16. What can't be encrypted stops the step. Nothing plain ever comes back as if it were encrypted, and an algorithm this machine can't do (AES with no support in the processor) is an error, never another one in its place.

Names (decision 14):

17. A name that arrives is dropped by the reader of the type that owns it: an identity, a key, one inside a permission. What a person who must trust somebody is shown is the public key, at least 20 characters of it; an app that asks for a permission is shown by its folder (18). One whose signature covers a name is refused, since the hash is of the value as it is read, with no name in it. That is right: nothing is kept that an older app signed with its name. Deep inside a dict the same identity arrives, since unread content is hashed by its bytes, and its name is dropped when it's read. Neither way does the name show (`NameFromOutsideTests`), so the difference stands.
18. (Out.) The question that asks for permission stays as it is: it names the app by the folder it is in, and never by its key (Ingi, `identity` 199, 2026-12-22: a bare key tells a person little, and the app can't make its folder up). Security's N2 and I had asked for the key to be shown, without reading that decision first. The path is safe too: in quotes, and one that could forge the question is never asked for.

The layer (decision 15):

19. A channel, a file and a message have one way in, plang's `Decode`, and it alone meets the layer. No channel has an option, a rule or a refusal of its own for encryption.
20. What goes to another app is signed on the outside too, as all that crosses is. The outer signature says who sent it; only the inner one says who wrote it.
21. **Which part closed it says where it opens by itself** (decision 18; security v6):

    | Closed with | Opens by itself | Otherwise |
    |---|---|---|
    | the app's own part | from a file or plang's own store, when the signature over it is the app's own (rule 28) | stays encrypted, and never opens from the wire |
    | the pair, by a friend | from the wire (a message, an http body, a url's content, a program's line), by rules 25 to 27 | stays encrypted: a file has neither the wire's 5 minutes nor its nonce, so an old message somebody caught would open from one |
    | a password | never | |

    What stays encrypted opens with `decrypt`.
22. Each `decrypt` proves its key against the closed bytes again, and takes off one layer, never two. A second `decrypt` with a wrong password fails, whatever the first one did. What the app's own part closed is opened again each time and nothing of it is kept, since no nonce counts there, nor for what a friend closed (decision 34). A value that never was encrypted is refused (`NotEncrypted`): a goal that says `decrypt` believes it was.
23. After a `decrypt` step, `%secret%` is still what it was: saved, shown, sent and asked its type, it is the encrypted value.
24. `encrypt` signs a real copy. `%order%` holds the signature it had before, so two friends get two values, each signed for them. A signature somebody else had put on it doesn't travel (docs).
25. **It opens by itself whoever sent it, once** (decision 50). The signature over it holds, as on anything that arrives. The one inside is by the writer the layer names, for this key, and is not past an end its writer named (54); the nonce that counts is the one on top (57). A message that is late, or was seen before, is an error at the read as any message's is (`Expired`, `NonceReplay`), and the error holds it still encrypted (decision 52). Neither the one who sent it nor the one who wrote it is the app itself: what the app closed is rule 28's, and a file of its own that was taken and sent back would otherwise open. `decrypt` asks for neither the time nor the nonce.
26. **Only the whole of what is read opens by itself:** a file's own layer, a store row's, a message's. An encrypted value inside it, however it is written, stays closed until `decrypt`. Whoever sent it wrote the json, and the signature above says who wrote the record, not where each field came from. So a taken value in a form's field never opens, whether the app saves the form as it came or changes it first. An `encryption` field on a data record is ignored. The size is capped before anything is opened.
27. What doesn't open stays an encrypted value, and the answer is the same whatever the reason: no key for it, a password, another signer, too big. (One that opens and is late, or was seen before, is an error: rule 25.) That is no error, as the app may only be passing it on. Only a layer that is malformed is one, the same error whatever is wrong with it.
28. **The signature over it must be the app's own** (decision 19). From a file or the store, what the app's own part closed opens by itself only when the signature above it holds and is by one of the app's identities, in use or archived (the identities' setting answers that today, `IsOwn`; a sub app asks its own). Signed by somebody else, it stays encrypted, and `decrypt` opens it. A file with no signature is not read at all, as any `.plang` without one isn't (`UnsignedPlang`), and encryption changes nothing there; a row of plang's own store that has none is read, and stays encrypted. `%!crypto.setting.trust%` (NEW) is a list of public keys the app lets through besides its own, empty at first. It changes nothing for what a friend or a password closed.
29. `Encryption` goes with the Data wherever `Signature` does, also when the Data holds no signature (a changed value has none), and a change leaves it. Only an encrypted value that arrived is otherwise: its mark is there while the signature it came with is (rule 33). A path that forgets it would save the value open and say nothing, so one C# test goes through every member that makes a Data from another. Only the value that is saved is asked, by its own `!encryption`: one that holds something that came encrypted, in a dict, a list or a property, is a value of its own, and is saved open unless the step says otherwise (decision 42).
30. A write that has to close and can't is stopped, and never writes the value open: no such key, a lock not loaded. A sub app has keys of its own and closes with those (pinned since 2a). An archived key closes nothing new, so the default closes it.
31. `!encryption` is answered by the Data alone: empty when it has none, never by a property of that name that was sent, and setting it is refused as `!signature` is.
32. A dump (`--debug`, a log) shows how the value was encrypted and not what is in it, as a secret there is `****`. Otherwise `--debug` leaves on disk what the file kept closed.
33. **An encrypted value that arrived and stayed closed goes on as it came, or as a value.** While its Data holds the signature it arrived in, it is written as the sender sent it, under that signature: a file it is saved in stays closed by rule 28, and a friend's message passed on in a file or an http body is still from the friend. Sent on over a channel, it goes the same way, with the app's own signature on top (56). Once that signature is gone (a property set on it, one field taken out and saved alone) and the app signs it, it is written as a value inside a `data`, and never opens by itself (rule 26). The mark goes when the arrived signature does, or is replaced: a goal that signs what it was handed (`sign %got%`) puts the app's own signature over it, and a layer somebody caught would go out as the app's own and open at the next read. It goes before the hash is taken, so that what is signed is what is written. So the layer stands as the whole only where `encrypt` or a closing write put it, or under the signature it came with. A path that loses the mark writes it as a value, and it stays closed. (The coder's trace 3; security's D3. Ingi, 2026-12-30: "No because his form would be signed".)

## Security

`security/v1` to `v5/design.md` in this branch's `.bot` hold the reading, 2026-12-30, with the reasons for every rule above. PASS at 8a8d40630, once E1 (rule 8 and the two parts) and E2 (rules 3, 4 and 9) were in; and again on the layer at c776e31c1, if nothing opened by itself. Ingi decided otherwise for the wire (16), and rules 21 and 25 to 27 for it are PASS (v5), with its two corrections in rule 25. Not taken: opening only for senders the app has been told of. A signed message from a stranger is read today, and a stranger who has the app's public half was given it to write with; whoever cares asks who signed. Rule 3 is mine in one point: it proposed the friend's key id in what is signed, and an id is the friend's own word.

v6, on decision 18: PASS with rules 21 and 28 to 32 in, where rule 28 bound the file's path in. Ingi said no to that (decision 19), and the signature over it tells instead.

v7, on 19 to 21: PASS, with rule 26 as it now stands, rule 33's "say so at birth", and a list of keys in rule 28 where I had a word that let everybody through. Not taken: that only the identities in use count as the app's own. An archived one is still the app's (`identity`'s setting says so), and otherwise archiving an identity would leave every file it signed closed, and the goals that read them broken. What that leaves is a file taken from the app and handed back as raw bytes: saved as they are, they carry the app's own signature and open. Ingi's answer is that what comes in unsigned gets a signature (decision 21). It has to say who handed it in: with the app's own on it, rule 28 would let it through. runtime2 takes no uploads, so for those it is built with the webserver; for today's raw doors (a download, an unpacked archive, `save` of bytes, `copy`) it stays open, since a restored backup is the same bytes, and the docs say it. A `binary` saved to a `.plang` name could be written as a value instead of as its bytes; that changes what `kept-values` decided, so it goes with the webserver's talk. Not taken: that sending on what a friend encrypted for the app should stop unless the step says it may go. Whoever is told something may pass it on, and the goal says so itself.

A limit for the docs: an older encrypted file put back in place of a newer one opens, as it is genuine.

Another: a goal that decrypts what it was handed, and answers with what was in it, opens other people's messages for whoever hands them in.

v8, on stage 1 as built: PASS. Taken: the pair's kind and a hash of the public half are bound into what a lock closes, so a half swapped in the row fails at the open; the plain bytes of a secret are wiped once it's closed; and for stages 2 and 3, an archived key only opens, a friend's key is checked at its birth (a kind plang knows, its characters, its exact length), and what a step names decides which part closes: a text is one of the app's own keys, a key is a friend's, and never the other way.

Not taken, and why:
- That the default key made at the first ask is closed by the System's lock, not the asker's. A goal that says `set %!crypto.setting.lock% = 'mylock'` and then encrypts would get a key closed by `none`, and nothing would say so. The one who can say `none` is a step of the app's own. Code from outside is another matter, and it goes with `from-outside`.
- A version in the row. A row without one is the first form, and the second one can say so.
- Deriving the public half again at the first open. The bound hash does that with a real lock, and with `none` whoever writes the store reads the secrets in it too.
- Refusing a key's name that came from outside. It can only pick another of the app's own keys, which closes it no less.
- A check of libsodium at the start of each run. It comes with the package at one version, so the draft's vectors are a C# test, which goes red when the package moves.

v9, on the layer's fields for the app's own part: PASS, all of it taken. No check value for the own part, now or later, and none is to be added for symmetry: it matters only where somebody who knows the keys makes bytes that open under two of them, and nobody but the app holds an own part. A friend's part and a password's may need one, in stages 3 and 4. The fresh salt for each value is what makes AES-GCM's random 12-byte nonce safe. The fields say no more than they must: that it is the app's own, a random id (files closed with one key can be seen to be), and by its length how long the value is. The inner signature is held to rule 28 as well, never only to being a valid one. For the docs of `%!crypto.setting.trust%`: a file signed by one in it has no end.

v10, on 2a as built (0a74f17fb): PASS, with probes run. A `%secret%` somebody typed comes back as those characters and never as a live variable; a url's, a message's and a stranger's layer stay closed. Taken: an algorithm the app doesn't know is kept on the value as its characters and never made a kind, since each made-up one was kept for as long as the app ran; its length and characters are held (32, `a-z`, `0-9`, `-`), and a key's id to the form ids are made in; the derived key is wiped whatever happens. Not taken: a cap of 16 MiB in place of 100. Opening one of 100 MiB takes about half a gigabyte, but only the app's own files open, and a developer who encrypts a film's worth of bytes meets an error that names the setting. 2a alone never reaches an app, since a value opened and saved would be open (stage 2b).

v11, on the fixes (e31a9e182): PASS. The hole the review found (an arrived value signed by the app) is closed, and so is every other way tried by running: a dict, a list, `encrypt` of it, a snapshot, a setting, the cache. A call to a sub app and its answer was read, not run. The ways that were run are kept as tests.

v13, on stage 3 as built (771f50eec): PASS, with probes run on forged layers through `decrypt`. The same layers opening by themselves were proved by reading only, since a test helper was wrong; it is being put right. A friend's message opened and saved goes to the disk open and under the app's own signature, and who wrote it is lost: that is 2b's, and nothing merges before it. Not taken: catching a missing libsodium when a message is opened. NSec checks every signature with that same library, so a machine without it never gets that far, and one whose package is broken is plang broken, which is to be loud.

v15, on stage 4 as built (5069d0ffa): PASS, with probes run, a machine without ICU among them. A password's characters show nowhere, each number was tried at its edge and past it, nothing is worked out for a value that costs too much, and no word of somebody else's comes out as the app's. Carried, for the docs: a password proves nothing of who wrote a value; and a goal that decrypts what strangers hand it gives each one up to 256 MiB of work.

For a real lock, later: it is never asked inside the change of the keys, one that needs a person never serves a first ask, and it can say "needs a person" apart from "wrong".

**Whose key it is** is asked as it is of anything that arrives, and encryption adds nothing for it (decision 17): the key is signed, nobody can sign as Anna, and a goal that must have hers asks `if %key!signature.identity% is %anna%`. `encrypt` takes a key that holds no signature (decision 35): one kept in a dict, a file of the app's or a database has none of its own, and the goal asked whose it was when it arrived. The docs show the check in the example of encrypting for a friend.

## Stages, each reviewed before the next

| Stage | What | Ends with |
|---|---|---|
| 0 | the actions as classes that only refuse, so the catalog has them (coder); the builder measures the wordings above against them | this plan says what holds, and every wording builds right 9 of 10 |
| 1 | names from outside (rule 17); keys: the type, the setting, the six actions and `get`, the lock with `none`; an identity's name stays in | keys made, named, archived, saved and read back |
| 2a | `encrypt` and `decrypt` for the app itself, both algorithms, the setting, the layer and its reader, a file the app encrypted opening where it's read, `!encryption` (rules 1, 2, 6 to 8, 10 to 16, 19, 21 to 24, 26 to 28, 31 to 33) | a value closed in one run opens in the next, by itself from its file |
| 2b | what came encrypted is closed again when it's saved, `save` has an option for encrypting, and both actions hand on to the provider (rules 29 and 30, decisions 42 and 43). First the shape on a branch of its own, `encryption-shape`, where the builder measures the wordings; the trace beside it; then the tests and the build | changed and saved, it is closed again; nothing merges before this, since 2a alone would save it open |
| 3 | for a friend: opens by itself over the wire (rules 25 to 27), not from a file (rule 21) | two apps, one message, nobody else, through a file and over a channel |
| 4 | with a password | |
| 5 | docs, teaching, a move of the tests into the concept tree: what each must say is in [docs.md](docs.md) | merge |

The actions, as `identity` has them, so a developer who knows one knows both:

| Action | Options |
|---|---|
| `key.create` | `Name` (`default` when none is said), `Default` |
| `key.rename` | `Name`, `NewName` |
| `key.setDefault`, `key.unarchive` | `Name` |
| `key.archive` | `Name`, `Force` |
| `key.list` | none |
| `key.get` | `Name`, the default when none is said; answers the public half |
| `crypto.encrypt` | `Value`; `Key` (one of the app's by name, or a friend's); `Password`; `Algorithm` |
| `crypto.decrypt` | `Value`, `Password` |

## Tests

One plang test for each thing under "What the developer sees", at `test/plan/encryption/`, in words, built by the builder. The two-app ones run a sub app in a folder of its own. In C#: each rule under "What must hold"; one byte changed in every field that lies outside, each refused; Bob giving his key Carol's id and closing again for her; a record with a name in it, read as every type that has one; the same value decrypted twice; again with a wrong password; saved, shown and asked its type after `decrypt`; one inside a dict, a list and a property, saved and read back; one value for two friends; a friend's message caught and sent in by a third, and one of the app's own files sent in, neither of them opened; one of them in a field of a record somebody sends, which the app saves and reads; the same file under another's signature, with its key in the setting and without; one bare in a field of json a sender wrote; an arrived one copied, set, added to a list and saved, never the file's own layer; an `encryption` field on a data record; a report with an order in it that came encrypted, saved and read back; one copied and moved, still opening; a sub app's `encrypt`, which makes a key of its own, and its maker's file, which doesn't open there; published test vectors for XChaCha20-Poly1305 and AES-256-GCM, and for X-Wing those of the draft libsodium follows; a file written by this branch, kept, so a later change that can't open it goes red.

## What goes

- `encrypt` and `decrypt` as they are, with their two 501 errors and what the docs and the teaching say of them.
- The name in what an identity sends, and the reading of one.

## Not in this branch

A provider that really locks the keys. The identity's own key behind the same lock. Encrypting the whole store. Taking a key out of the app, which waits for critical actions, as an identity's does. Reading what v0.1 encrypted.

## Patterns

| Piece | Pattern | How |
|---|---|---|
| the Data closes itself | the value answers | `data.Encrypt(key)`, as `data.Digest` gives itself to a hash |
| the layer | a reader never answers another type | a reader of its own in `data/schema/`, beside `signature`'s |
| the key's math | a type per kind | no `if` on what kind of key it is |
| algorithms | a type per kind, decided at birth | a kind each, as a hash's |
| the encrypted value | the value answers | it writes itself as its layer |
| the default key | the first asker loads it | made at the first `encrypt`, never at start |
| keys and identities | one concept, one birth | one class for the named list |

## Decisions

| Replaced | By | What changed |
|---|---|---|
| all `Properties` cross, signed, in a message and in a `.plang` file; 48 and 55 where they say so | 60 | `!` stays in the app, `.` is signed and sent |
| 59's shape, a response held in the value's history | 60 | not built: what stays in the app can stay where it is |
| 56's guard, that the one a closed value or a run came in under stays on it | 61 | the app's word stands only over what it closed or took itself |
| `resume` asks that the first signature asserts no contract | 61 | that the first says the app's word for a run |
| 12, "no new schema layer" | 15 | encryption is a layer beside `signature` |
| 16, "what is read from a file needs `decrypt`" | 18 | a file the app encrypted opens at the read, and is encrypted again when it's saved |
| rule 18, the asker's public key in the permission's question | `identity` 199 | the question stays as it is, by the app's folder |
| rule 28, a file's path bound in | 19 | the signature over it says whose it is; nothing is needed when a file is copied or moved |
| 13, "a channel starts it" | 15 | a channel only moves bytes; `encrypt` starts it going out, the layer says it coming in |
| 29, a value holding something that came encrypted is closed whole | 42 | only the value's own `!encryption` is asked; anything else is encrypted when the step says so |
| 37 and 38, the name `%!crypto.setting.password%` for what a password costs to try | 44 | `%!crypto.setting.argon2id%` |
| 12, `encrypt` with an option of its own for the key, one for the password, one for the algorithm | 43 | one option, the setting class, on `encrypt` and on `save` |
| 30 and 35's "the opened value holds no signature" | 48 | it keeps the one next to the data as `!signature`; the top one is `!encryption!signature` |
| 2a's kept files, never made anew; the app's own part asserts nothing | 51 | the signature inside the app's own part says its key as a friend's does; the files are made anew once more, before anything is merged |
| 50 and 52, the signature inside is good for a message's five minutes, and its nonce counts once | 54 | the five minutes are the sending's; the data's own signature ends only when its signer said so |
| 53, the app's own signature on the value is replaced by the send, with a `sign` step's contract and end going along; 55, who sent it is the last in the list, and `encrypt`'s and the sender's count toward the 256 | 56 | the send only puts its own on top, the list is of those who signed the data, and who sent it is asked by itself |
| 50 and 54, the nonce of a signature on the data is checked, when it names an end | 57 | only the nonce of the one on top is checked |
| 49, and 53's path for who sent it: `%message!encryption!signature%`, `%message!signature!signature%` | 55 | `%message!signature.list%`, one list for every value, encrypted or not |
| 48's last point, 33 and 50's test: an opened value sent on is signed anew by the app, and the writer's signature stays behind | 53 | the app's signature goes on top, and somebody else's stays under it |
| 25, it opens by itself only when the one who sent it wrote it | 50 | whoever sent it, once: the signature inside is checked for its time and its nonce |
| 38, one semaphore for the passwords worked out at once, made anew for another number | 41 | one count of those at work, and each asker waits for its own number |

1. An encrypted value gives back the same value. (Ingi, 2026-12-30: "Yes")
2. It follows plang's schema, so the type goes with it. (Ingi: "I think it should follow plang schema, so we have all the type info")
3. The encryption key is never the signing key. (Ingi: "It should be separate from signing key, it is good security practice not to use the signing key as encryption key")
4. The keys are the app's: several, named, one the default; create and archive. Which goes with home and which with work is the developer's. (Ingi: "that would be the responsibility of the developer that makes the app")
5. No delete. (Ingi: "Agree no delete")
6. A key's name never goes out. (Ingi: "name should not go out, it is only for internal use, for humans")
7. Password encryption is kept from v0.1, written `with password`. (Ingi: "Yes")
8. X-Wing for a friend, in place of P-384. (Ingi: "Yes")
9. XChaCha20-Poly1305 is the default, as a setting with a list. (Ingi: "Agree on xchacha as default, but this needs to be a setting so developer can change, and we need some list of encryption standard they can choose from") The list is that and AES-256-GCM. ("Those 2 are enough")
10. The keys lie open for now, behind a provider called `none` that anybody can replace, chosen in the setting. (Ingi: "for now that provider is "none" or something like that, then anybody can write their own, and override"none" in setting")
11. An identity's name stops going out. (Ingi: "Yes stop sending identity name, it's just for internal") The test that pins it changes with this.
12. Mine: a `key` module beside `crypto`, as `identity` is beside `signing`, for the actions and the setting, and the type `encryption.key` beside `encryption`, since plang has a type `key`; one option of `encrypt` for "with key" and "for"; the type `encryption` and no new schema layer.
13. Data encrypts and decrypts itself, and a channel starts it. (Ingi: "shouldn't data know how to encrypt it self, and decrypt? And isn't it channel that initiates that encryption that's calls data") I had asked to remove both from the core; that was wrong, and they get their work instead.
14. No name is accepted from outside, for anything: only the public key. (Ingi: "if we ever start to accept name, somebody can start to call him self "Ingi" ... now we have 2 Ingi with different public keys")
15. Encryption is a layer of the schema plang has, and a channel is told nothing. (Ingi: "doesn't current schema shape work? It's not about encrypted channel, channel just sees that incoming @schema is encryption, so now it know it's encrypted, the channel is not a special encryption channel, only thing channel know is to write out bytes") I had planned a shape beside the one he settled on 2026-06-15, and a channel with a key of its own. Both are out, and with them security's D2 to D5.
16. What arrives over the wire opens by itself; what is read from a file needs `decrypt`. (Ingi: "Decrypt should only be on file, if a friend sends me encrypted message over the wire, ... I should not have to decrypt it that comes from external") I had suggested that nothing opens by itself. My first reason, that a copied file would be saved open, was wrong (Ingi, the same night: "copy should just copy the bytes and only if we would modify the data would it actually deserialize it"): `copy` copies the bytes. What stands for a file: read, changed and saved, it would be saved open with no step having said so.
17. Nothing new for whose key it is. I had proposed `signed by %anna%` on the step, required. (Ingi: "How can see claim that, every I/o is signed, eve cannot sign as Anna") So Eve can only send a key signed as herself, and who signed is already there to ask. The option is out; it would have been a second way to ask it.
18. A value that came encrypted opens by itself, from a file too, and holds `!encryption`; changed and saved, it is encrypted again. (Ingi, 2026-12-30: "what if the data that comes in has the property !Encryption, so %order! Encryption% tells us that it was encrypted in x way, we then don't need to decrypt the file and when we save it after changing it, we know to encrypt it") Replaces the file half of 16. Only plang's own format has it: I had asked whether a save to `.json` should stop with an error, and it shouldn't. (Ingi: ".json can't be encrypted, it doesn't go through the plang channel")
19. A file isn't tied to its path. It opens by itself when the signature over the encryption is the app's own, and a setting lets others through. (Ingi, 2026-12-30: "No, don't like it. ... the person that uploads it has a signature, we might as if there is a signature on encryption(above the signature layer, not underneath, which would be mine) and that doesn't match with mine, we would have to define a setting to allow that")
20. Go. (Ingi, 2026-12-30: "If nothing's stops you, you can start this after next merge, going to sleep"; `birth-cost`, the merge he waited for, was already in.) I had named three things for the locked core and asked for his yes with the go: `Encryption` on `data`, his own idea; `Encrypt` and `Decrypt` getting their work; the layer's reader. This go is taken as that yes, for those three and no more.
21. What comes in without a signature gets one. (Ingi, 2026-12-30, on the signature over the encryption: "If it isn't, we will add it, that's how plang works, everything is signed, everything is traceable") Whose it is, for a visitor with no key of their own, isn't said; mine is that it is never the app's own.
22. Mine: a file a step saves is outside, for an identity as for a key, so neither one's name is in it. Saving to a file is how both are handed over (`save %key% to 'friend.plang'`). The name stays in the app's own store, and `%MyIdentity.name%` reads it as before.
23. Mine, from the review of stage 1: the only one in use is never archived, a key or an identity, not by `force` either; the error says to make another first. `force` is for the default when others are in use, and the next one becomes the default. Before, an app that forced its only one had none, and could never make another: the first ask makes `default`, and the archived one had the name. An identity's app could then sign nothing. Making one under another name was the other way, and it would change who the app is with nobody told.
24. Mine: a key is made from a record only when the record holds a public half: a kind plang knows, base64url, the kind's exact length (security's v8 for stage 3, taken now, since it is the same place). Any other record is refused, and never an empty key that could be read as "no key given". A text is the name of an app's own key only where a name is kept: in the views that show the key's `Name` (the store, a snapshot), as with the name inside a record. Anywhere else a text typed as a key is refused. A key held by its name alone is written there as that name and read back so; sent out it stops, since a name never goes out and there is no public half to give. A key with its public half is written whole in a snapshot, without its secrets, and not as the text that finds it, as an identity is: that text would be read back as a name.
25. Mine: `[Named]` on a code interface (a lock has no default) is not the locked core. What is locked of the modules is `app.module` and `app.module.list`, as the surface golden says; `app.module.code` is the `code` module's own. `IEncryption` keeps its name: a provider's kind is named by its interface alone, and `key` is already signing's `IKey`.
26. The bench for stage 1: a root app's birth +28 KB (2,021 to 2,050), a root request +51 KB (3,100 to 3,152), a sub app's birth the same, a sub request +5 KB. Of the root's, 22 and 35 are the seven `key` actions and the new options of `encrypt` and `decrypt`, the rest the types, the setting and the lock: the price of 12's module.
27. Mine: stage 2 is two. I had let both open questions hold all of it, and they hold only what closes a value again when it's saved. (Ingi, 2026-12-30, on what was left to talk about: "this shouldn't stop you")
28. Mine: a saved run (a snapshot) keeps a key's name and id, so decision 22 doesn't cover it. 22 is about what a step hands over, a key or an identity in a file of its own. A run's state is the app's own, only the app reads it back, and it holds every variable the program has: `list encryption keys, write to %keys%`, a question to a person, and `%keys[0].name%` must still be there the day after. The day a run is given to somebody else to hold (a channel that keeps no state), the whole of it has to be closed for the app itself, not only a name left out.
29. Mine, from the coder's trace 4 (`.bot/encryption/coder/trace-4-the-layer.md`), which is how 2a is built where this plan says less:
    - The fields for the app's own part: `v`, `type`, `part`, `key`, `salt`, `nonce`, `value`. (`part` is `secret`, decision 36.) Each part has its own exact set, so a friend's and a password's come with nothing changed here. They are fixed: security has read them (v9).
    - `!encryption` answers for a file nobody has opened yet, as `!signature` does, in the four places that name `signature`: lines in bodies that are there, inside decision 20.
    - The app's own part opens where the bytes were kept: the store, or a path that says a signature on it has no end (`path.Window`), which is a file and never a url. A `.plang` unpacked from an archive says no place, and stays closed until `decrypt`.
    - The list of rule 28 is `%!crypto.setting.trust%`, not `signer`: a setting has a `Signer` already, the one who signs its row.
    - The key provider's one more member is `Get(key, context)`, as the setting's own `Get` of one it holds. An archived key is found, and only opens.
    - `encrypt` settles the value first: what `%n%` holds is closed, never the characters `%n%`.
    - `Algorithm` is a choice of the kinds, as a hash's is.
30. For Ingi, with 2b: an opened value holds no signature in 2a, so `%order!signature%` is empty. The one inside covers the form the store writes, and sent on with it nobody could read the value (`DataHashMismatch`, run). To keep it, so that who signed can still be asked, the write has to know that a signature it holds was made over another form, and sign again: one small internal member on `signature`, which knows the view it arrived in. The same would mend what happens today to any Data read from a store row and sent on. My suggestion: yes.
31. Mine, on 2a as built (0a74f17fb): the reader looks at each character of the closed value before the size is asked, and decodes none, so a value over the cap that isn't base64url is malformed, and that is right: it costs one walk over what is in memory already. A stranger's encrypted file saved before anybody opened it is written as a value in a `data` signed by the app, where rule 33 says it goes on as it came. It stays closed, so it is safe, and it is how every signed file is saved unopened today; it is mended with those (backlog).
32. Mine, from the review of 2a (`codeanalyzer/v4`): all five findings are taken. The first is rule 33's (`sign` on an arrived one). By the second, `!encryption` goes along into a dict or a list written with the value in it (`{"form": %back%}`), as when it is put there afterwards; in 2b such a one would have been saved open. By the third, a read of what was never encrypted costs nothing for this. `Data.Decrypt` asking whether it holds an encrypted value stays: another owner would need a virtual on `item`.
33. Mine, from the second review of 2a (`codeanalyzer/v5`): a variable in a literal is asked by `Follow`, never `Settle`, which copied the Data for every variable, encrypted or not. One still to be read is read through a Data of its own and carried back, so a read that fails is the dict's and never the variable's (the coder's; by `Follow` alone a file that was gone left the variable failed). What 2a costs a program that encrypts nothing (the reviewer's, against the parent): a literal of 8 variables is 5 KB less (36,185 to 31,161 bytes for a dict, 32,545 to 27,531 for a list), one with none 64 bytes more, and a read of plang's format 128 more. The two that grew are, as far as the reviewer can tell, the one new field on `data`, which is what Ingi asked for (decision 18). `encryption.Key` keeps its name, the layer's word, though the reviewer took back the suggestion.
34. Mine, for stage 3, read by security (v12, PASS) and fixed with it. The friend's layer, its exact set:
    ```
    {"@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"xwing-11", "identity":"<the writer's public key>",
     "ciphertext":"<X-Wing's>", "check":"…", "nonce":"…", "value":"<the closed bytes>"}
    ```
    - `part` is the pair's own kind, so a later draft is another part with a set of its own, and nothing says "pair" beside it. `identity` is the signature layer's word for who signed, `ciphertext` the draft's own. No key's id (rule 2), and no salt, since X-Wing gives a new secret each time.
    - `check` is 16 bytes made from the same secret with an info of its own. A pair that doesn't fit is told by it, without going over the whole value. It is the one field that could not be added later.
    - The lengths are exact: `ciphertext` 1,120 bytes, `check` 16, `nonce` the algorithm's. `identity` is base64url of at most 4,096 characters, since a signer can be another's code and its keys another length; it is compared, letter for letter, before any secret is used.
    - The value's key: HKDF-SHA256 of X-Wing's secret, info `plang encryption key 1`, the type, the part, and the SHA-256 of the public half's 1,216 raw bytes. Everything outside is bound as raw bytes, as for the own part.
    - The exact bytes, each a form and its fields, every one after its length as 4 bytes, big-endian, as the own part's are:

      | What | Form | Fields, in order |
      |---|---|---|
      | bound into the closed bytes | `plang encryption 1` | `type`, `part` and `identity` as their characters (UTF-8); `ciphertext`, `check` and `nonce` as raw bytes |
      | the value's key, 32 bytes | `plang encryption key 1` | `type`, `part`, the public half's hash (32 raw bytes) |
      | `check`, 16 bytes | `plang encryption check 1` | the same three |

      Both are HKDF-SHA256 of X-Wing's secret with an empty salt, and the last two rows are its info.
    - Who it is for (rule 3) is a contract of the inner signature that holds that same hash after a word of plang's own. Exactly one is there, and it is the hash of the pair that opened. The `sign` action refuses that word from a program.
    - The order when it opens: what costs nothing first (the fields, the size, for one that opens by itself the outer signer against `identity`), then each pair by `check`, then the value, then the inner signature: it holds, its signer is `identity`, and its contract fits.
    - **The inner signature is checked as a value's is** (`signature.Check(context)`, there today): its hash, its signer, the end its signer named, and neither a window nor a nonce. Those two are the outer signature's, which is by the same one where it opens by itself (rule 25). So a message encrypted today and sent tomorrow opens, and a friend's file is decrypted in every run.
    - (Replaced by 48: it keeps the inner one, and the write signs anew, which is what the danger named here asks for.) **The opened value holds no signature**, as in 2a. With the inner one kept, Bob who sends Anna's message on would write it to Carol under Anna's own signature, for five minutes in a message and for good in a file (security, v12). Who wrote it is `%message!encryption.identity%`, which the layer names and the opening has checked. `%message!signature%` comes with decision 30, if Ingi says yes.
    - For the docs: what `decrypt` opens was written by Anna at some time, for this app, and never "sent by Anna now". Who handed it in is on the encrypted value itself: `%got!signature.identity%`.

    Not taken from v12:
    - A cap on the pairs tried and on how many open at once. With `check` a message that fits none costs one X-Wing opening for each key the app has made, which is the app's own number, not the sender's. And a cap would leave an old file closed, where rule 2 says that an archived key opens what it closed.
    - A `Delivery` fact on `!encryption`: the encrypted value still holds the signature it came with after `decrypt` (rule 23), so a goal can ask already.
    - A list of senders it opens for by itself: whoever cares asks who wrote it, as in v5.
    - An open that waits on a person is never made for a message nobody asked for: that goes with the first real lock, with the rest that is said of one.

    E3 (whose key it is) isn't open: Ingi's decision 17.
35. Mine, from the coder's trace 5 (`.bot/encryption/coder/trace-5-a-friend.md`), which is how stage 3 is built where this plan says less:
    - A friend's key needs no signature. The refusal was mine, and no address book would have worked. Whose key it is, is asked when it arrives (decision 17).
    - `encrypt` has no option for an end. The check honours one that is there, and nobody can name one yet (backlog).
    - The outer signature is checked before the size is asked, since `Decode` does so for all that arrives, and what a channel takes in is capped before it. A pair's lock opens before `check` can be asked. Both stand.
    - The keys open a closed value: `Decrypt` on `IEncryption` (the key module's) loads them, walks those in use and then the archived, and asks the value whether it opens with this one. The own part says no by the id, with no lock opened; a friend's by `check`. So nobody asks which part it is, and it takes the place of the lookup the value does itself today.
    - A type for each part, decided at birth. Each one is the encrypted value itself, as an error's classes are errors, and holds, writes and binds its own fields: so `%order!encryption.key%` and `%message!encryption.identity%` are one step away, and no part object stands between. The own part's layer stays byte for byte (2a's kept files say so).
    - The key says how a Data is written for it, its view (`Store`, `Send`), and what the signature inside asserts (nothing, or the one contract). `Data.Encrypt` asks it and has no `if`.
    - The contract is `plang encryption for <the hash, base64url>`. The `sign` action refuses one that begins with `plang encryption`, in any case of letters. (`ContractReserved`.)
    - A name inside the closed bytes is dropped by `Decrypt`, whichever part closed them: no hash covers a name, so a writer could put one in (run).
    - For the docs: an app that changes its default identity between `encrypt` and the send finds that the message stays closed at the friend's until `decrypt`.
    - When a friend wrote it can't be asked yet (security, v12's second afterword, medium): after an explicit `decrypt` of something a third one sent in, `!signature.created` on what came in is the third one's. With a yes to decision 30 it is `%message!signature.created%`, with who wrote it, and nothing more is needed. With a no, the inner signature's `created` becomes a fact of `!encryption`, in the crypto module. Either way it is in before the merge, and the layer doesn't change for it.
36. Mine, on stage 3 as built (771f50eec), about names, while the format can still change (nothing has been saved but in tests):
    - The app's own part is `"part":"secret"` in the layer, where it was `own`, and its class is `Secret`. `own` is a word Ingi doesn't want in the code, and it says whose where `xwing-11` says what. `Secret` is what the key calls that part already, and what the lock binds. The value's key is derived with the same word, so the two kept files are made anew.
    - A public half alone is the class `Public`, where it was `Half`: a key's member that answers it is `Public` already.
    - What tells a file from a message is `sent`, never `kept`.
    - `%order!encryption.algorithm%` can be read, as `.key` and `.identity` can: "tells us that it was encrypted in x way" (Ingi, decision 18).
37. Mine, for stage 4, read by security (v14, PASS) and fixed with it. The password's layer, its exact set:
    ```
    {"@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"argon2id", "memory":65536, "passes":3, "salt":"…",
     "check":"…", "nonce":"…", "value":"<the closed bytes>"}
    ```
    - `part` is what makes the key from the password, as `xwing-11` is for a friend. `memory` is in KiB and with `passes` a whole number, bound as 4 bytes, big-endian; The salt is 16 bytes. The word `argon2id` means version 1.3, one lane and 32 bytes out; another way is another word, never another field.
    - A value that asks for more than 1 GiB (1,048,576) or 10 passes, or for less than Argon2id takes, is malformed, so nothing is worked out for it. `encrypt` makes none under 19 MiB (19,456) and 2 passes, and none over what can be read, whatever the setting says: it stops and says so.
    - **An app opens what asks for up to four times its own setting,** in memory and in passes (256 MiB as it ships). More is an error that names the setting, before anything is worked out: the numbers are the writer's, and a stranger's value could take a gigabyte for each one an app is handed. Security asked for two settings more; this needs none.
    - **A password's bytes** are its characters in Unicode's composed form (NFC), as UTF-8, and nothing else is done to it: no trimming, no case. The same `á` typed on two machines can be two different runs of bytes, and a file closed on one would never open on the other. It can't be changed once a file is saved. Characters that make no text (half of a pair) stop the step, since they would all become the same one; so does an empty password. The bytes and what Argon2id gives are wiped. Test vectors hold it: `ð`, `á` in both forms, a Hangul syllable, two marks on one letter, and nothing newer than Unicode 14 (decision 38).
    - The exact bytes, as decision 34's are:

      | What | Form | Fields, in order |
      |---|---|---|
      | bound into the closed bytes | `plang encryption 1` | `type` and `part` as their characters; `memory` and `passes` as 4 bytes each, big-endian; `salt`, `check` and `nonce` as raw bytes |
      | the value's key, 32 bytes | `plang encryption key 1` | `type`, `part` |
      | `check`, 32 bytes | `plang encryption check 1` | the same two |

      Both are HKDF-SHA256 of the 32 bytes Argon2id gives, with an empty salt.
    - `check` is 32 bytes here and not 16: a password is guessed, and somebody who knows many may try to make one value that opens under two of them.
    - The inner signature asserts one contract, `plang encryption with password`, and exactly that. Without it, whoever knows the password could take what Anna closed, signed by her and saying nothing of where it was, and hand it on as a plain message of hers.
    - It never opens by itself (rule 21). It is read in the view of what crosses, and a password proves nothing of who wrote it, which the docs say. Who did is asked as when it was written is (decision 35, last point): by `!signature` with a yes to decision 30, else as a fact of `!encryption`.
    - A wrong password, a changed value and a value closed with a key are one error, `DecryptFailed`. `decrypt` with no password of a value that needs one says that it does (`PasswordNeeded`): the layer says so to anyone. Memory that can't be had is an error of its own, never an exception out of the step.
    - The password is a key saved nowhere, so `encrypt` asks it what it asks of any other: its view (`Send`) and its contract. `Data.Decrypt` takes a key, none for the app's own; that is `Decrypt` getting its work (decision 20).
    - `%!crypto.setting.password%` holds the two numbers for new values, and how many are worked out at once in an app (`memory`, `passes`, `parallel`): 2, so 128 MiB as it ships.
    - The order: lengths and ranges, four times the setting, a place among the two, the work, `check`, the value, the inner signature and its contract.

    Not taken from v14: trying a wrong password a second time as it was typed. NFC of a character that has been assigned never changes (Unicode's own promise), so only one too new for this machine could differ, and each wrong password would cost twice. And answering `Busy` when many wait: what strangers may ask of an app at once is the webserver's to hold, for every kind of work.
38. Mine, from the coder's trace 6 (`.bot/encryption/coder/trace-6-a-password.md`), which is how stage 4 is built where this plan says less:
    - **`Password` is a `sensitive`, on both actions.** As a `text` it refused the one kind of password a program should use, `ask "password?" secretly, write to %pw%` (run). A text is taken too. The surface golden's two lines move by this decision; the actions are the crypto module's, not the locked core.
    - A machine that has no ICU (.NET's small container images) composes nothing and says nothing. There a password with a character from U+0300 up is refused, by an error that says why; `á` and `ð` as one character are below it and work.
    - `Key` and `Password` in one step is an error: somebody asked for two who can open it, and would get one.
    - With a password only the password is tried, never the app's keys after it. On a value that is open already it is `DecryptFailed`, since it proved nothing.
    - **What the value answers when a key is tried** (`Open(key, context)`; `Decrypt` is the door around it, with the size and the one error) has three outcomes and needs no pair of values: nothing (it doesn't open), a failed Data (what the step is to be told: a password is needed, too costly, no memory), or what was closed. A failure somebody closed inside is the first, since `encrypt` never closes one, so nobody's words are read as the app's own.
    - The key provider does the work and holds the places, through one more member of `IEncryption`, `Derive`. The provider counts those at work, and each asker waits until fewer work than its own setting says (decision 41).
    - The errors, each by its key: `PasswordEmpty` (no characters in it, or a variable set to nothing; one never set is `VariableNotFound`, as in every option, and says its name), `PasswordNotText` (half of a pair), `PasswordNotComposed` (no ICU), `KeyAndPassword`, `PasswordSetting` (`memory` or `passes` under the floor or over the ceiling, `parallel` under 1; the message names the one), `PasswordTooCostly` (more than four times the setting; it names `%!crypto.setting.password%`), `PasswordNoMemory`, `PasswordNeeded`. All else is `DecryptFailed`.
    - For the docs: an app that lowers its setting may have to raise it to open its older files; a container with a memory limit may kill the process rather than say no; a password written in quotes in a goal is in the `.goal`, in the `.pr` and in what `--debug` prints.
39. Mine, from the review of stage 3 (`codeanalyzer`, PASS at fbc307713). Taken, before stage 4 is built: each part reads its own fields out of the layer, as it writes and binds them, and the layer's reader asks each in turn, so a third part is a class and no third list; the key's math is `Encrypt` with the setting handed to it, where it was named `Closed` as the value's bytes are, and the setting is then asked for once.
    - What stage 3 costs: a message that isn't encrypted, nothing. `encrypt` for the app itself, 1.25 KB more (55,386 to 56,635 bytes): 456 of it the setting asked twice, which goes, and the rest, as the reviewer reads it, the signing that is now asked for by the Data, so that a contract can go with it. A root app's birth is 35 KB more, and one empty class added to the commit before costs the same: something that holds every class grows a step at this count, and the next classes are free (backlog).
40. Mine, on stage 4 as built (5069d0ffa): right as it is. A layer whose number is no JSON (`019456`) is refused by the JSON reader before any layer is read (`PlangDeserializeError`), and that stands. A setting born inside another now gets its declared defaults (`type/item/setting`, a private body; its comment said so already), which `%!crypto.setting.password%` is the first to need.
41. Mine, from the review of stage 4 (`codeanalyzer` v7, not passed at 8bb9b0daf). The limit on passwords worked out at once is one count of those at work, and each asker waits until fewer work than its own number: the coder's design in trace 6, which I had turned down for a semaphore made anew when the setting changes. That one gave no limit: two settings taking turns got a place each time, 8 of 8. An asker with a low number may wait long while others with a higher one go in, and that is accepted. A key's `Contracts` is answered by the friend's key and the password, and is empty on the base. `encrypt` with no algorithm named asks for the crypto setting twice (520 bytes), and stays so, since handing it on would change the core's surface. The 25 KB a root request grew by wasn't the crypto setting, which no request builds (counted by the coder): filling a nested setting's defaults read whether each member of its class may be null, 8 KB once for a class, and `call`'s setting has two such inside it. That is now read only of a member that is null, for every settings class: 3,178 to 3,181 KB, where it was 3,186 before the stage (2f653a5b4; the bench, b452e519f).
42. A new value isn't encrypted because something in it was: a report that an encrypted order is put in is saved open, unless the step says otherwise. `save` gets an option for that. (Ingi, 2026-12-30: "report wouldn't be encrypted because report is a completely new variable. It doesn't have the exclamation encryption property on it. So now it's up to the user to encrypt it. What we should have is a property on the save which allows us to encrypt it in that step ... I don't think it's wise for us to kind of crawl every object") The option is an object: "we could, in theory, define which encryption type, if we want a password, you know, that kind of information. Whatever property encryption has."
    - It follows that the save closes the value, so plang's format is told nothing more, and the fourth thing in the locked core isn't needed.
    - The object is the setting class, never a type of its own beside it. I had shown him one named `encryption.option`, and it was wrong: "You are creating now a new name for settings. It should be the same object as the encryption setting ... everything that you can do when you do encrypt something, you should be able to do the same thing on that property using the same class as the encryption module does." `read` beside `save` does it so already: its `Signature` is the signing module's setting class, laid over the settings for that one read.
    - The class (Ingi, 2026-12-30: "Yes, this is correct"): `%!crypto.setting.encryption%`, today only the algorithm, becomes a setting class (`crypto.setting.encryption`, nested as `crypto.setting.password` is) with `algorithm`, `key` and `password`. `save`'s option is that class, and so is `encrypt`'s one option (decision 43). The algorithm for a run is then `%!crypto.setting.encryption.algorithm%`. The password is never saved with the setting (decision 7). A file that isn't `.plang` can't hold encryption, so a step that asks for it there stops.
    - For the coder's trace, from laying a step's choice over the settings: a step that says a password while the run's setting names a key takes the password, and is no `KeyAndPassword`; a password the step says and that turns out empty is `PasswordEmpty`, never the app's key in its place (the setting remembers what it was named with, `Named`); an app composed with no call frame encrypts too, where `read` then only judges as the settings stand.
    - For the coder's trace: a variable in the object (`{"password": %password%}`) with a secret in it; a value that came encrypted is closed for a file and not for a url; one place that both `encrypt` and `save` ask.
43. An action hands on and does nothing itself: `encrypt` and `decrypt` are one line to the module's code provider, which finds the key and the algorithm and has the data encrypt itself; `save` hands its value and its encryption to the same provider, and saves what comes back without knowing what it is. (Ingi, 2026-12-30, on code I had shown him where `save` laid the settings and the setting class chose the key: "It should just change the data, and file should not know anything about the data ... Encryption action shouldn't know anything. It should be a one-liner that just sends everything to the code provider ... How the provider is doing things is up to it")
    - So the choosing of the key, in the `encrypt` action today, moves to the crypto module's provider (`ICrypto`, beside `Hash` and `Verify`), and laying what the step names over the settings is done there too.
    - What came encrypted is encrypted again with the default key, without the step saying so. (Ingi: "Encrypted again with yes, default without the step saying so. Yes, I agree")
    - The setting class has the short method that makes it from what the step says, as the signing setting's. (Ingi: "Okay, I guess so")
    - `encrypt` takes the same one option, `Encryption`, in place of `key`, `password` and `algorithm`, so both actions hand the provider the same thing. The words of a step stay; the llm is measured first, and the goals are rebuilt. (Ingi: "Yes")
    - Open, and not critical now (Ingi: "if it has encryption, should we append automatically .plang to it? It's a tricky thing. We need to kind of decide on this at some point"): what a file that isn't `.plang` does when the step asks for encryption. Until he decides, the step stops, since the other way is a file its developer believes is encrypted.
    - For the coder's trace: a failed encryption is never saved in the value's place (a failed Data is written as any other); an option whose variable holds nothing (`Encryption=%nothing%`) must not save the value open without a word.
44. Mine, on the coder's trace 7 (`.bot/encryption/coder/trace-7-save-encrypts.md`), read with the shape (`encryption-shape`, ecb2e79af), which is right.
    - A. What a password costs to try is `%!crypto.setting.argon2id%` (`memory`, `passes`, `parallel`), after the algorithm whose numbers they are. As `%!crypto.setting.password%` it had the name of `decrypt`'s option, and plang answers an option a step leaves out from the module's setting of that name: once the crypto setting was saved, every `decrypt` without a password failed (run). The name was mine. So that it isn't made again, a test goes over the whole catalog: a module's setting has no member with the name of one of its actions' options, unless it is of the option's type.
    - B. The provider says what `save` saves: encrypted as the step says, or because it came encrypted and is open, or as it is. It is asked at every save, so `save` checks nothing itself: it asks, stops on a failure or a wait, and saves what came back. This is one step from what Ingi said yes to, where `save` checked whether the step had the option: that check can't tell what came encrypted. The provider is given the value, the option and the path, never `file.save`'s action: `condition`'s evaluator, the one provider two modules share, is asked so by `assert`.
    - Only a `.plang` file holds encryption. Asked for anywhere else, a url too, the step stops (decision 43). What came encrypted and is saved anywhere else is written open (decision 18), and one still closed is saved as it stands.
    - C. "The default key" is the app's, whatever key or password the run's setting names, or a file would stop opening by itself with no step saying so. The algorithm is the setting's.
    - D. The write gate comes after the encryption. A refused save has then read its value and may have worked a password out once; nothing is written and nothing leaves. Asking the gate twice would run the app's events on it twice.
    - E. `file.read` with a variable in its `Signature` is refused today. It is older and fails closed: backlog.
    - F. Nothing is refused: a key holds its secrets as its lock closed them, so saved in the crypto row they are as closed as in the key's own. Security reads this.
    - G. Formal's reader takes the short name its writer writes for a setting class. A behaviour fix in the core, in a commit of its own, and the test's row that was taken out comes back for `Encryption`.
    - `set %!file.setting.encryption% = {…}` would encrypt every save, by plang's own lookup. Nobody asked for it, and nothing is built or taught for it; it goes to Ingi with the file system's setting.
    - For the docs: what came encrypted and is saved to a `.json`, sent to a url or appended is open there.
45. Mine, on security's v16 (2b's design read: PASS, six points).
    - Taken: whether a file is a `.plang` file is asked as the file's channel asks it, `path.Kind(context).kind`, never by reading the extension a second time. Two answers would let a value lie open in a file its developer believes is encrypted. A step that asked for encryption gets an encrypted file or an error.
    - Taken, for the docs: what is encrypted is the value that's saved, so a report made from an encrypted order is open unless its step says otherwise; a password written in quotes is in the goal, in its `.pr`, in `--debug` and in what the builder sends to the llm, so it is asked for with `ask`, secretly; a key of the app's given as a variable (`create encryption key 'work', write to %work%`) is used as a friend's is, by its public half (v8's rule: a text is one of the app's own keys, a key is a friend's), so such a file opens with `decrypt` and not by itself.
    - `append` to a `.plang` file, run by the coder (2026-12-30): every one succeeds without a word, and the value lies open after the first one, in an encrypted file too. A read gives the first alone, and says it came encrypted. So the value is open, and lost to the app. Older than the branch, but until the branch no such file was encrypted. `.json` has a rule of its own (the file is a list and the value joins it, `kind/json` `Append`); plang's format has none and gets the default, bytes at the end. Asked of Ingi: the step stops with an error, for every `.plang` file. My suggestion is yes. It is an override on plang's format, in the locked core. Joining a list as `.json` does would need the whole file opened, signed and encrypted again, which a goal can say today with read, add and save.
    - Not taken: the gate asked first and its place handed on (44, D stands). It needs a new door on `path`, which is locked, and it isn't what keeps a stranger from the cost: a path inside the app costs the same and is allowed. The count of passwords at work is what holds there.
    - Not taken: `save` checking that what came back is encrypted. Ingi: "file should not know anything about the data" (43). It wouldn't hold off a bad provider either, since that one has the value and the password and can encrypt with a key it knows. Which provider is loaded stays the app's own choice.
    - Not taken: a warning when what came encrypted is sent to a url. The step says to send it, and an order read from its file and sent on is ordinary work; a warning at each would be learned away. It is in the docs (44).
    - Not taken: a setting that keeps only a name or a public half (44, F stands: as closed there as in its own row).
    - A and G are in (36ac665e6, 2565972d8, 5fcf9f9f8), and F held when it was run: a key's secrets have the same characters in the crypto row as in its own.
46. Mine, on the test designer's 2b tests (`encryption-shape`, 12c1a8551).
    - A saved run keeps `!encryption`. Today a value that was opened before the run was saved comes back without it, so a save after the resume writes it open, and an `ask` is enough to save a run. Decision 18 says that a value that came encrypted is encrypted again when it's changed and saved, and says nothing of a run that stops on the way. The row of a saved run holds the mark beside its value, whole, so `%order!encryption%` answers the same after the resume. It is written in the snapshot's view alone and read in it alone: in any other an `encryption` field on a record is still ignored (rule 26). It is a behaviour fix in the serializer. If it takes a new member on something locked, it goes to Ingi first.
    - The value itself still lies open in the saved run, as decided (42).
    - The provider opens the value before it asks whether it came encrypted, since an unread one doesn't say. It does so only for a `.plang` file; anything else is saved as it is, unopened.
    - A value still closed, saved with the step's own encryption, is encrypted as the step says, as `encrypt` does with one: two layers, and `decrypt` takes off one. Without a word in the step it is saved as it stands (44).
    - Encryption asked for anywhere but a `.plang` file is `PlangFileNeeded`, as `PasswordNeeded`. A key that is gone, archived or locked gives the save the same error key that `encrypt` gives.
47. Mine, on the builder's measuring of 2b's wordings (1885b3d30, ten builds each, first answer): all 10 of 10, a bare `use encryption` as `Encryption={}`, and a plain `save` never gets the option. One doesn't hold: a password in quotes is refused 10 of 10, on `encrypt` and on `save`, though the llm answers right.
    - By reading: the build's check asks the answer's values whether one holds what the step quotes (`Holds`). An option with no variable in it is read into the setting there, and the setting shows its password in no view, so nothing holds it. With a variable it is kept as the record the step wrote (trace 7, question 3).
    - So an option is always the record the step wrote, with a variable in it or not, and the setting is made from it at the run. One way instead of two; the setting is as it was, and shows its password nowhere.
    - To be seen in a test, through a saved `.pr` and a run of it: the password a step writes in quotes is in the `.pr`, and it is what closes the value. Lost there, the value would be closed by the app's own key without a word.
    - `AnotherAlgorithmBySetting` sets `%!crypto.setting.encryption.algorithm%` now (43).
48. A signature is asked of what it signs, and opening strips none. (Ingi, 2026-12-30: "So we should not strip it. It should be added to the property of the object of the variable, the exclamation signature", and on my having the two swapped: "Who sent it? That's actually on the encryption, because that's the top layer. The message signature ... that's actually the one that lives next to the data")

    | Layer | Read as |
    |---|---|
    | signature, the top one: who sent it | `%message!encryption!signature%` |
    | encryption | `%message!encryption%` |
    | signature, next to the data: who wrote it | `%message!signature%` |
    | data | `%message%` |

    - A message that wasn't encrypted has one signature, next to its data: `%message!signature%`. So a goal asks who wrote a message the same way for both.
    - My question to him was wrong: I had said that the signature couldn't be there. The top one is checked before anything is opened, the one inside is checked too, and the code then takes both off.
    - What `decrypt` opens keeps the one inside in the same way, so who wrote it and when can be asked after a password too (35 and 37 left that open). It needs no rule of its own.
    - A change to the value drops `!signature`, as always, and leaves `!encryption!signature`, as it leaves `!encryption`.
    - What it is written with: replaced by 53. (It was: signed anew by the app, and never under the signature it came with.)
49. How `%message!encryption!signature%` is answered. By reading: two `!` in one path are read today (`%!event!item.name%`), and `!signature` on a value whose Data holds none asks the value itself (`Fact`), so `encryption`, the crypto module's own type, answers with the signature it came under, whether it is closed or has been opened. It gives nothing of the content away: that one is over the closed form.
    - On a value still closed `%got!signature%` is the top one, as today: what lies next to it is the encryption. So it is the same one as `%got!encryption!signature%`, and the older pins stand.
    - `!signature` answers `identity` and `expired` alone in a goal today (run, plang-test-designer): `created`, `expires`, `contracts` are there in C# and not marked for plang. I had told Ingi that `!signature.created` could be asked. Marking them is a plang-visible addition, so it is his to say; my suggestion is yes, to those three.
50. What a friend encrypted opens by itself whoever sent it, and the signature inside is checked as a message's own is: whether it has expired, and whether its nonce was seen before. (Ingi, 2026-12-30: "the sender can be different than the creator of the data. I think that's valid. And I don't see why we should need to decrypt it specifically", "that's the responsibility of the developer to know that", and "Yes, I think we should do also the same check on inner signature, both if it's expired and if the [nonce] is repeated")
    - That the sender had to be the writer was security's rule for messages, which I took and never asked him about. His own rule, that a signature which isn't the app's keeps it closed (19), is about what the app encrypted for itself, and stands (28).
    - Replaced by 52: one that has expired or was seen before is an error, and the error holds it still encrypted. I had let it stay encrypted with no error.
    - Mine: neither the sender nor the writer may be the app itself. The old rule said the second by the first, so it has to be said now.
    - A goal can go on with such a one: the step's `on error` decrypts what the error holds (52).
    - By reading, `signature.Check(bearer)` is that check and `Check(context)`, which the opening asks today, is the one without the time and the nonce.
    - How long one is good: decision 54. (I had used the message's five minutes until he said.)
    - He held it a while to see the JSON and the flow, and then settled it (Ingi, 2026-12-30): "Yeah, I think we should remove that rule."
    - Which goal a message is for isn't plang's to say here: "if there's no goal defined, or path defined, like on website, well, it's not going to be calling any goal ... the developer that receives that data decides what to do with it. And that's always going to be in the data information, which makes it signed. So Carol cannot change that data." On a website the path of a request is in the signature: that is `webserver`'s, in the backlog.
    - Security read it (v17): PASS, with seven points. By reading, the fourth is no hole: every signature that is read holds its arrival, the one inside too, so its nonce is checked; the test (the same one twice, the second stays encrypted) is still written.
        - For the docs: the signature inside says which app a message is for, not which goal. Anna's message meant for `/pay`, caught and sent by Eve to `/refund`, opens there and says Anna wrote it. A goal that acts on who wrote a message also asks who sent it, or the message says what it is for.
        - For the docs: whoever comes in first uses the nonce, and the real one then stays encrypted until `decrypt`. `%x!signature%` names a key and not a person. A step that ignores the nonce ignores this one too.
        - To test: a goal that reads the same message twice finds it open both times. An opened value sent on or saved is signed anew by the app, and never reads as Anna's file in another app (33, 49).
        - A signature made in the future: the backlog's, this is one more way to it.
51. Mine, on trace 8 (the coder's, with security's v18): how the two signatures are kept and told apart.
    - **How the write tells: decision 53.** I had it told by the signature's contract, with one member on `signature` for the four that ask. Ingi: "I don't see why we need is inside property. Each object is responsible for itself ... The signature belongs to the object it's signed ... It doesn't know that it is inside of something." So no such member, by any name.
        - Run by the coder on what is there today, with no encryption in it: a value read from a plain `.plang` file, used once and then posted in plang's format, goes under the file's old signature and is refused as `Expired` where it arrives; not used first, it is signed anew and arrives. And a plain message from Anna that Bob used and posted on says Anna sent it, under that message's nonce and time. A channel signs anew each time. So what a post signs is wrong for every value, and hangs on whether the value was read first.
    - **Nobody sends that word.** What arrives with it over the data itself is refused as it is read (`ContractReserved`), so only what this app opened holds it (security's S1). A signed value inside a bigger one is tested too.
    - **Who vouches:** a permission kept or counted, and a snapshot gone on with, takes a signature that asserts nothing (`Asserts` with none asked, there today). A contract says what a signature is for, so one with any is no yes to something else. Security's rule and mine, over the reserved word alone, which leaves the next word to be thought of. A permission or a snapshot a step signed with a contract of its own no longer counts; plang makes none.
    - **`verify`** passes on what this app opened, by itself or by `decrypt`, as on a message never encrypted. The mark isn't needed for it, since the word can't arrive. A signature that is a value itself still answers `ContractMismatch`.
    - **The app's own part** says its key as a friend's does (`key.Contract`), not a new word, and its opening asks for it. No branch for files without it: nothing is merged, so the kept files are made anew.
    - **The one over the encryption** is held on the encrypted value (the crypto module's class), set where the opening has both in hand, not by the signature's reader.
    - **A saved run keeps neither signature**, as it keeps none of a message that never was encrypted; `!encryption` stays (46). That a saved run loses who signed is older, and goes in the backlog for all of them.
    - **The writer isn't the app itself:** in use or archived, as is asked of the sender.
    - `!signature.expired` on an old file that a friend or a password closed is true five minutes after it was written, though a file has no such time. Backlog, and a line for the docs.
52. An encrypted message that is late, or was seen before, is an error at the step that reads it, `Expired` or `NonceReplay`, as a message that never was encrypted. (Ingi, 2026-12-30: "if we try to read a message that's expired or been used, it will throw an error. Right? ... So then we need to have some on error handler that would know how to do the decryption")
    - The error holds the message still encrypted, where a plain one's holds what arrived (`%!error.data[0]%`), so the handler decrypts it. What is in it stands nowhere in the error, its message or its causes.
    - Only for one the app opened: it has the key, and the signature inside holds. Any other stays encrypted with no error, as the app may only be passing it on (27).
    - The app's own files have no time and no nonce there, so none of it is theirs.
    - Security: it opens nothing worth a change, and a race lost to somebody who sent a caught message first is now seen, where it was silent.
    - For the docs: an app that answers this error to the sender tells them that the message was for this app, and whether it was seen before, as with any message. One that doesn't want to say so answers a plain refusal.
53. What the app sends is signed by the app. A signature of its own that the value already holds is replaced; somebody else's is kept, and the app's goes over it. (Ingi, 2026-12-30: "So the data is still signed by Anna. My message that goes over the wire is signed. It's signed by me ... don't we have to check if the data is signed by me already? Then we overwrite the signature of the data. If it's somebody else's, then we don't overwrite the signature, we just wrap it")
    - For every value, encrypted or not: it mends the two runs under 51 as well. A changed value holds no signature, so there the app's is the only one, as today.
    - It is a signature over a signature, which the reader refuses today ("a signature is over a value, never over another signature"). That is behaviour inside the locked core, by his word above. A new member there is still his to say.
    - How a goal asks who wrote it and who sent it: decision 55, one list. (I had `%message!signature!signature%` for who sent it.)
    - The time of the one inside: decision 54. (I had it good for five minutes, as a message's own.)
    - Mine: saved to a file, the same. Plang's own store is no send, and its rows stay as they are (a permission is kept as its giver signed it).
    - Mine: an encrypted value that arrived and stayed closed goes on with the signature it came in, under the app's. Whether it opens by itself is asked of the one next to the encryption, which is the stranger's (19).
    - What a `sign` step said is what the send signs with: its contracts, and its end when it named one. (Ingi, 2026-12-30: "if we want to ... get the wire to sign with some specific signature, we would set that signature in as a step in the goal before we write out the data") Still one signature of the app's, not two: the send makes it anew with those, a new nonce and its own time. Security says the same (v19): without it an offer signed for ten seconds would go out for five minutes.
    - From security's v19 (the rule passes), taken into the trace: every place that reads who signed is listed by whether it asks who wrote or who sent (a request's identity, the trust list and the opening ask who sent; a permission, `resume` and `!signature` who wrote). A chain has a limit, refused as it arrives. A signature inside that doesn't hold refuses the whole message, never leaves it standing as the sender's. Only what lies in the signature's own place counts as one, never a value that looks like it. Not taken: two new members, `Writer` and `Sender`; the path says it already.
    - Run by the coder: a decrypted value of the app's own, saved with the signature inside kept and the write as it is today, can't be read back (`DataHashMismatch`). So keeping that signature is never committed before this.
    - The coder traces it, security reads the trace, then it is built, in this branch, since 2b's send can't be finished without it.
54. The time limit is the sending's, not the data's. (Ingi, 2026-12-30: "Like some data shouldn't expire. I create a Word file, I sign it, it never expires. Some data has limited lifetime. Like ... submitting data from a website ... Me writing some text file and saving it, there's no lifetime limit on that, on the signature")
    - The signature on top, the one a message is sent under, is as today: good for `%!signing.setting.expiry%`, and its nonce counts once.
    - The one next to the data, under a sender's or inside an encryption, ends only when its signer named an end (`sign %order%, expires in 5 minutes`). None named, it never expires, wherever it was read from.
    - It takes `!signature.expired` on an old encrypted file with it (51's last point, and its row in the backlog).
    - Its nonce: decision 57, never checked. (He had said yes to checking it when the signature names an end.)
    - What a `sign` step said goes along when the app sends (53). In an encryption it stands by itself, since `encrypt` signs over it (55, F): an order signed for five minutes and then encrypted ends after five minutes.
    - From security's v20 (it passes as his rule), ruled:
        - A run goes on only from a snapshot that this app signed and nobody else sent: `resume` refuses one under a stranger's signature. Bare, one that somebody sent in was held by the five minutes and the nonce; wrapped, it would be held by neither. A run given to somebody else to hold (the channel that keeps no state) names an end when it is handed out: that branch's, in the backlog.
        - A permission stays as it is: the one who gives it says its end, or that it has none.
        - Not taken: that `encrypt` names an end by itself. A file or a letter to a friend would then be `Expired` the next day, which is what he said no to. It is told to him with the question: anybody who once got a message can send it on again, at any time, and a goal that acts on who wrote it alone does it again.
        - For the docs: a goal that acts for somebody asks who sent (`%Identity%`), or the writer names an end. A signed update can be sent again after a newer one, and only a version inside it tells.
55. All who signed a value stand in one list, `%message!signature.list%`. (Ingi, 2026-12-30: "there's a different way to get that identity depending on where it was in the layer. So I find this very unintuitive ... we would list out all the signatures that were used to wrap that data in the whole pipe flow ... let's say we want 3 people to sign data ... to get those signatures, it would just be data!signature.list")
    - `%message!signature%` alone stays the one next to the data, who wrote it (48). The list begins with that one and goes outwards, over an encryption too, so the last is who sent it: `%message!signature.list.last.identity%`. A value still closed lists what lies over the encryption.
    - The shape plang has for this already: `%dict!key%` is the first key and `%dict!key.list%` all of them. The list is the value's; no signature knows of it.
    - Mine, told to him: it is the one way to ask, so `!encryption!signature` and `!signature!signature` go. `!encryption%` still says how it came encrypted.
    - Somebody who only sent it on stands in the list as one who signed it does. What tells them apart is what each one signed to, its contract (`sign %contract% with contract 'I accept'`), so each in the list shows `identity`, `created`, `expires`, `contract` and `expired`. (Ingi, 2026-12-30: yes, and "Isn't that just properties on signature? Shouldn't it just work?" It is: a mark on each and nothing else, since a goal reads the members a type marks for it.)
    - `contract` and `contract.list`, not `contracts` (Ingi, 2026-12-30: "the name contract[s] is wrong. It should be contract and [.]list if you want"): alone the first, `.list` all. One name all the way: the member, the option of `sign` and `verify`, the field in the layer and in what is signed. Every signature made before no longer verifies, one with no contract too, since the word stands in the signed bytes either way (the coder's report on the build; this said "signed with a contract").
        - What that reaches, by reading: a `.plang` file saved before can't be read, and an app made with 2.0 before can't read its own identity, keys or settings. It stops with `SettingSignatureInvalid`, which says what to do: move the settings store aside and run again, and it gets a new identity. Nothing is overwritten.
        - Start fresh (Ingi, 2026-12-30: "Let's start fresh.", asked whether to do that or keep the old word inside the signed bytes alone). `contract` stands everywhere, and nothing reads an old signature. He had been told before that files already saved open as before, which was wrong, and was told so. The vault runs on 0.1 and isn't touched. For the docs and the release notes, by plang-tester's run of a runtime2 app on 13d8322db:
            - Two stores are moved aside, not one: the app's (`<app>/.data/setting/data.sqlite`) and the machine's (`~/.local/share/plang/.data/root/.data/setting/data.sqlite`), which every 2.0 app on the machine shares and which a read outside the app asks. Each error names its own. After both, everything goes on with a new identity, and permissions are asked again.
            - A saved setting is its default after the move, and nothing says so. An old `.plang` file answers `SignatureInvalid` until it is made again, with no advice.
            - Nothing old is changed by the new binary: the stores and the file stay byte for byte.
        - `contract` with its `.list` is a type of its own, `signature.contract`, made as `signature.list` is: it follows from his words above, and the golden is pinned with it.
    - Mine, on trace 9 with security's v21:
        - 53's "signed by me already" is the identity that signs now, and no other of the app's: an app that signs as 'work' and then as 'home' has signed twice, and neither is lost. `Sign` then asks for no list of the app's identities.
        - `encrypt` signs over what is held, the app's own too (F), so `encrypt` and `decrypt` give back what went in.
        - The contract `encrypt` made never goes along when the app signs anew (D). It isn't a step's word, and the place that refuses it in a `sign` step is the one that tells it.
        - `verify`, asked for no contract, passes what `encrypt` made for one of the app's own keys, in use or archived (G): told by the key the contract names, never by the word alone. So it needs no mark, holds after a `decrypt` step, and answers `ContractMismatch` at Carol, whom it wasn't written to.
        - The refusal of the word where it arrives goes (C), when every place that takes somebody's word for who wrote also asks that no contract stands there.
        - The nonce of the one inside: decision 57. (It counted when it named an end and came in a message or from a url.)
        - One over another signs what lies under it without the data again: its signer, hash and the hash's kind, contracts, times, nonce and the signature's own bytes. The hash there binds the data. Security: it holds, when those bytes carry a tag of their own (v21's H), and when the check always goes from the data outwards, never the one on top alone.
        - At most 256 over each other (Ingi, 2026-12-30: "yes, 256 is ok", from a measure in steps he asked for; he had found 32 too few and 1,000 too many). Refused as it arrives, before anything is hashed, and at the send; the json reader's levels follow it. A limit there must be: each lies inside the next, and a stranger chooses how many are checked.
            - Measured by the coder, on a small message, the machine loaded: 32 are 13 KB and read in about 0.01 s; 64, 25 KB and 0.02 s; 128, 50 KB and 0.06 s; 256, 101 KB and 0.09 s; 512, 201 KB and 0.11 s; 1,000, 393 KB and 0.20 s. A repeat is refused in 0.003 to 0.03 s. Read and written in a loop over the nesting, so the stack holds at 1,000 on a thread of 256 KB.
            - Security passes 256 and not 512. Raising it later breaks nothing, lowering it would.
            - Every one counts, whoever made it: a paper that holds 256 is refused at `encrypt`, and at a send that would sign over it.
            - The count is for one layer of signatures. A message that is encrypted and opens by itself has two, over the encryption and inside, so it may cost twice, and never more. One count for both would refuse a paper at the limit as soon as somebody encrypted it.
        - On the wire they lie one inside the other, each in the `value` of the one over it, as every layer does. Not taken: the coder's flat form, one layer with those under it side by side in a field `under`. It is a second way to say what `value` says, and a new field in the format.
        - The list is made from that nesting when it is asked for, and kept nowhere. (Ingi, 2026-12-30: "it should not change the signature on the wire ... We would have to use a mapping, which is not usually what we like to do in Plang. But mapping from the re[al] structure of the signature over to the flat structure of the property") So the coder's array beside the nesting goes: the value holds the one on top of its data and what lay over the encryption it came in, and `.list` walks them.
        - For the docs: many who sign one paper each sign it by themselves, and their signed papers are kept side by side, as rows in a table. The list is for those who sign over each other.
        - For the docs: a goal that needs all three signers looks at the whole list; `!signature` alone is the first.
    - The shape is the coder's, `.bot/encryption/coder/shape-signature-list.md`. Four things in it are locked, and Ingi has said yes to them (2026-12-30): the new type `signature.list`; `Data.Signature` answers it in place of one signature, so each place that asks says first or last; the json reader's `Location` becomes the arrival it is used for (internal); `created`, `expires` and `contract` can be read in a goal.
    - Mine on it: the tests that name a member of `.Signature` take `.First`, by the coder, in a commit of its own that changes nothing else, and plang-test-designer reads it. What many signed and could be sent can be read. A value closed with a password alone, that nobody signed before, answers `ContractMismatch` to a `verify` that names no contract: a password says nothing of whom it is for (it takes that much from 51).
    - A changed value has no signature left, who sent it included, as a plain message today. (Ingi, 2026-12-30: "If I change the message, all the signatures are gone. I agree")
    - Security on the shape (v22): PASS. Ruled:
        - The order of the check, so that a repeated message of many signatures costs one signature's math: how many there are; the times; the hashes, from the data outwards; the outermost one's math; its nonce; the math of the rest. (With security, who asked for the outermost first.)
            - The hashes stand before the nonce, since the outermost signs the record under it and not the data. Else anybody could send Bob's message with the data changed, and the true one after it would be `NonceReplay`. When all the hashes and the outermost's math hold, everything under it is what Bob signed, so what fails after that is Bob's own.
            - Only the outermost's nonce is presented (57), so there is no order among nonces to keep.
        - The app's own are taken off only from the top, up to the first of somebody else's (L2).
        - No list of allowed hashes (L1): a signature takes the two kinds there are, and both hold. A test pins which kinds a signature takes, so one who adds a weak kind is stopped by it and told why.
        - As many as the limit, with a value 60 levels deep, reads; one more is refused by its own error (L4). That is for a paper, sent or saved. One signature taken out of the list and kept alone holds as many as fit in the json's 64 levels, and more is refused at the save (`ValueTooDeep`), never first at the read. For more, seven files of the locked core would change, and nobody has asked for it. For the docs: save the paper, not its list.
        - The last in the list is the last who signed. For what an app sends that is the sender. Somebody who caught Anna's message can also send its bytes as they are, and it then reads as sent by Anna: once, and within the five minutes, since hers is the one on top (read in the code; v22 had it open for ever). After that they must sign over it, and stand last. For the docs.
    - To ask him later: by his word on repeats, a `.plang` file whose signature names no end could be read twice in a run without `ignore nonce` (his 169 in `identity`).
56. Signing the data and sending it are two things, and no signature is asked to be both. (Ingi, 2026-12-30: "I sign the data, and then I send the data. So signing the data is one thing, and then sending it is another. So aren't we mixing two things together?", and "I agree that sending data and then signing it specifically is two different things")
    - **Sending**: every send, and every save to a `.plang` file, puts one signature of the app's on top, with a message's time and nonce as today. It touches none that lies on the data and asks nothing about whose they are. So nothing is replaced in a send, and nothing of a `sign` step has to go along: what it said stands by itself, on the data.
    - **Signing**: `%x!signature.list%` is those who signed the data, `%x!signature%` the first. It stays a list, since many are to sign the same data. A `sign` step puts one over those there; one of the same identity on top is replaced, so signing twice as one is one.
    - **Who sent it** is a fact of its own on the value, `%x!sender%`, the signature it was sent under (Ingi, 2026-12-30: "I agree on sender"). It takes the place of `!signature.list.last` for that question.
    - The read takes the outermost for the sender's. Sent on, that one comes off and the next sender's goes on, so they never pile up.
    - Data nobody signed by a `sign` step keeps its first sender's as its own, so who wrote it is still known when somebody sends it on (as in 53, his). When that first sender is the app itself (its own saved file, read and posted), the new one takes its place: it says the same. So the app's stands twice on one value only when a step signed it, as he was told.
    - Mine: `encrypt`'s own signature is of the same sort as a send's. Where the data has one of its own it comes off when it has opened, and where it has none it stays as the writer's. So `encrypt` and `decrypt` give back what went in, and its contract never stands on data somebody signed.
        - From security, before the shape: `encrypt` signs always, with the contract that names the key, and it is checked before anything opens. So nobody can close Anna's signed paper for Dave in Anna's name. It comes off only after that check. Who closed it stays known: `%message!encryption.identity%`, there today. A goal that means "Anna wrote this to me in secret" asks that one, since `!signature` says only who signed what is inside. A test and a line for the docs.
    - Mine: the 256 are those on the data. The sender's and `encrypt`'s lie over them and aren't counted, so a full paper can be encrypted and sent on.
    - A changed value has neither (his, under 55).
    - The change of shape is the coder's, `.bot/encryption/coder/shape-sender.md`: one new member on `data`, the signature it was sent under, which he has said yes to. Ruled on it:
        - **A closed value and a snapshot don't change hands**, by a save, a send, a `sign` step or an `encrypt`: the one they came in under stays, below the app's new one, whichever of them makes it. (This said "by a save or a send" alone, and the coder's shape that a goal which signs what came vouches for it. The codeanalyzer ran it, v9: Eve sends in the app's own file, a goal signs it and saves it, and it opens by itself in the next run; after `encrypt` and `decrypt` too.) What lies under a new signature is asked in one place, for every one the app makes. Only a `decrypt` step makes it the goal's. Else a file stolen from the app, sent in by Eve and saved by a goal, would open as the app's own, which is what he ruled out in 19 ("the person that uploads it has a signature ... that doesn't match with mine"), and a snapshot of the app's would go on. It is rule 33, kept for both. Not taken: the same for all data the app has signed. My paper that Bob only sent back would then list Bob as one who signed it.
            - Security would keep the sender's at every save (v23, O1), so no list of kinds is needed. Not taken: a paper's list would then differ between the message and its saved copy, and Bob who only sent it on would stand in it. By the code (every place that asks a value for its signature, read 2026-12-30), what the app takes on its own word is these: the closed value, the snapshot, a permission (it counts by its giver's signature, which is on it whoever sent it) and a setting's row (made by the setting alone, in the store no goal writes to). A goal, a built file, an event and the code list are judged by no signature today; when they are, their gate asks who sent them, or they are kept as these two.
        - What is passed on unread keeps its content byte for byte and is never opened for it; only the sender's over it is new. An old file's value sent on arrives, since its sender signed it now.
        - A setting whose saved row is refused answers why, a member of it too, never an empty value.
        - For the docs: whoever adds a gate that takes the app's own signature for enough asks for the sender too.
        - Who signed the closed value by a step isn't in the list once it is open: they signed the closed bytes.
        - Inside what the app's own key closed, `encrypt`'s signature is the app's own, in use or archived. The trust list (19) lets another's stand over the encryption, never inside it: only the app has the key, so nobody else can have closed it (security's v23).
        - That signature's hash is made over the data as it crosses, for the app's own key too. What is closed is still written and read in the store's view, so nothing is lost: by the coder's runs a secret alone and one inside a dict come back with their characters, an identity with its private key, and a path as a path (1, 8). It is one way for every key, and it has to be: somebody else's signature under it was made over that form, and it goes along as the writer's when the value is sent on. It no longer covers what the store alone writes (a private key). The closing does, by a key only this app has. The kept files are made anew; nothing of it is merged.
        - Where somebody else signed the data, who closed it with a password isn't known after it opens. For the docs.
        - A secret inside data somebody signed stops the send and is named, on a channel too: `****` under a signature made over the characters would be refused where it arrives.
        - The same signed data posted twice arrives twice, until it ends: decision 57.
    - For the docs: a message that is only sent becomes a paper of its writer's when somebody sends it on, with no end of its own. Who means it for five minutes signs it so.
    - Not changed here: a `.plang` file fetched from a url is held to a message's time and nonce, as today (`identity` 205). In the backlog, for packages.
    - What asks who sent: the opening of the app's own part and the trust list, `resume`, and the cache's key beside who signed. What asks who signed: a permission, `verify`, `!signature`.
57. The nonce of the signature on top is checked, and never of one under it. Every signature keeps one. (Ingi, 2026-12-30, "Yes, let's do this", to: plang checks the nonce on the top signature, never on the ones under it)
    - So a signed paper may arrive as often as it is sent, each time in a new message, until it ends: the same offer posted twice, or again after a lost answer. The same message twice is `NonceReplay`, as today, an encrypted one too.
    - A signature on the data keeps its nonce, since there is one kind of signature and it doesn't know what it is used for; and sent bare by somebody, it is the one on top.
    - What it leaves to the goal, told to him: somebody who holds my signed paper can send it on in messages of their own, and `%x!sender%` says who. Whether an order is there already is the goal's to ask, by what the order says (his own word on it, under 50).
    - The one on top of a file counts once in a run, as today; that one is asked later (55).
    - Security's case: somebody who caught Anna's encrypted message, and can't read it, sends it to Bob in messages of their own as often as they like, and it opens each time. Its proposal, to count the nonce of the encrypted layer once, is not taken: with no end named it would be remembered for five minutes, so it comes once in every five minutes for ever; and the same `%secret%` posted twice, or again after a lost answer, would be refused. Told to Ingi, who had the case before him under 50. For the docs, in one place: a goal that acts on a command asks whether the writer sent it (`%message!sender.identity%` beside `%message!signature.identity%`), or the writer names an end.
    - Built: production f52efbafe, tests 83495f0d7, golden 13d8322db on `encryption-shape`. Gate: C# 12,665 with 2 red (the standing root one; two `.pr` that still say `Contracts`), plang 601 with none failed and 8 stale, all for plang-builder. No plang test has run on `!signature.list` or `!sender` yet.
    - Reviewed: security v24 PASS (the nonce is to be remembered with its signer); codeanalyzer v9 FAIL at 13d8322db, on the point above, a missing test for the sender in `Secret.Opens`, and a root request 16 to 21 KB bigger than its parent's with no reason told. Held by its mutations: 57 and the order of the check.
    - The review's nine points built: d81eeda5b, c26cf7486, tests e26a81587. Gate: C# 12,687 with 1 red (the standing one), plang 601 with none failed and 1 that runs out its time, the http fault of 59.
    - A root request is 16 to 21 KB bigger, by the coder's own probe: 14 to 15 KB is the type list at a root's birth, for the two new types `signature.list` and `signature.contract` (about 5.8 KB a type is the average there; not measured by taking them away) and 15 more classes read; 1 to 2 KB is loading the goal. Taken: they are what `%x!signature.list%` and `.contract.list%` answer, and a sub app shares its maker's list.
    - The new members on `signature` and its list that came after the shape are internal, and `signature` is none of the locked types: they need no yes, and their names are the review's.
58. There is one sender, the last one, and no history of them. (Ingi, 2026-12-30: "Yes, I agree", to my suggestion to leave it so.) It is as built (56); nothing changes.
    - Why, as told to him: whoever sends a message on could take one out of the history and nobody would know, so it would look like proof without being it; it would show a customer each app a message went through; and it would grow with each of them.
    - Who wants to stay on it signs it before sending it on (`sign %message%, contract 'approved by Bob'`), and stands in `%message!signature.list%` until the message is changed. For the docs, beside who signed and who sent.
59. What a response was (its status, headers, url, how long it took) is no part of the message it brought. (Ingi, 2026-12-30: "Yeah, of course, we don't want to sign that information.") Done by 60: http goes on writing them where it does (`Properties`), and the shape below isn't built.
    - Found by plang-builder's goal `AMessageSentOnSaysWhoWroteItAndWhoSentIt`, red 5 of 5 (`DataHashMismatch`), by reading: `get` writes those in the `Properties` of the Data that arrived, after its signature was checked. Properties are in what is signed, so a message fetched and posted on no longer fits its writer's signature. They also go out with it: whoever gets it next sees the headers and the url it was fetched by. It stood in the backlog since `identity` (K3.2, 2026-12-20).
    - My suggestion: the response is a value of its own, a type of the http module, and `%message!status%` reads it as `%config!path%` reads the file a dict came from. A developer reads the same as today. What changes: it doesn't go along when the message is sent on or saved.
    - By the coder's run: whoever gets the message next has, in its `properties`, the url with its whole query (a token in it too), the method, the request's headers, and the server's, `Set-Cookie` with them. A json or text answer nobody signed carries them the same way. (`set %message!note% = 'x'` drops the signatures as it should; that was my misreading.)
    - The coder's shape, taken, to be built on his yes: `response` in the http module holds status, headers (the content's among them), url, method and duration, and lies in the history of the value that arrived. `Describe` goes, and `RequestHeaders`, `ContentHeaders`, `ContentType`, `ContentLength` and `Charset` with it: no goal or teaching asks for them, and two of them told the request's as if they were the answer's.
        - No value an app shares gets a history: an empty answer gets a null of its own, and `true` and `false` are looked at too. A signed nothing sent on must still hold.
        - After a change to the value the facts are where a read file's path is.
        - A failed answer holds none of them: no step can read them there today. What a step may want of one (`Retry-After` on a 429) is in the backlog.
        - The cache's key takes url, method and status, never headers and duration: as a file's key takes its place and not when it was changed.
60. **What is about a value, `%x!note%`, stays in the app: it is neither signed nor sent. What is on it, `%x.note%`, is both.** (Ingi, 2026-12-30: "If we should only sign, I think, what's on the object itself", and on the whole rule: "Let's say yes to it, but I'm not fully happy to loose ! in .plang files, but we can look into it later, maybe I'm wrong about it".) It turns round the earlier rule that all `Properties` cross.
    - **Written** (`properties`) in what plang keeps for itself: its own store, a saved run, and inside a value closed with the app's own key. Not in a message, not in a `.plang` file, not inside what is closed for a friend or with a password. Nested values the same.
    - **Read** only there too. A `properties` field in anything else is nobody's and is skipped, as an `encryption` field is: it is under no signature, so somebody on the way could put it there and be believed.
    - Why: http's facts (59), an llm answer's whole conversation and cost, a program's path and stderr each went along when the value was sent on. And by a run (`webserver`'s security v1, F1): a stranger's `properties` on a value inside a list went out signed with the receiver's own key.
    - Writing `%message!note%` leaves the signatures, since it is under none of them. One made over a form that has it (a store row, a permission, a run) goes, as now.
    - To send one, it is put on the object: `set %answer.cost% = %answer!cost%`.
    - What it costs: an llm answer saved to a `.plang` file and read in a later run can't be continued, unless it was saved with `use encryption`; the error says so. A `%x!note%` of one's own is gone after such a save, and nothing says it.
    - The first of those costs nothing: by the test designer's run an llm answer saved to a `.plang` file doesn't read back at all today (`DataHashMismatch`), encrypted or not. A message's members are tagged `[Store]` and none `[Out]`, so each is `{}` in the signed form. With this rule both should read back (by reading), the encrypted one with its conversation.
    - The tests: cdf86b74d. Built: 2ee8c04ef, 3c569ad2c; both llm answers read back, the encrypted one with its conversation. Mine on it, sent back: a write asks the path whether it went through a `!`, and never hashes the value to find out; and bytes nobody opened aren't searched for the field, since no reader reads it.
    - Both corrections are in (d4c2ac90c, d0658b4c4), the gate on cbfb44c10 green but the root red, plang 600 and 1 skipped. In review.
    - Reviewed: v13 PASS (9dd893f01). No write through `!` changed what a signature covers and kept the signature. Taken from it: the read side asks the view too, whether it is one plang keeps, and a test for the action reader's guard.
    - Security (v29, by reading): yes to 60, and yes to the encryption mark standing outside the signature (ec77ce6da); no way found to use either. For the docs: when a closed value in a store row is opened, a `!` on the row takes the place of one with the same name inside; only who can write the store can use that.
    - A message whose signer wrote something plang wouldn't write (a field it doesn't know) arrives and verifies, but kept as it came, in a store row or an open file, it can't be read back. It fails loud, and goes with 62.
    - A field put inside a signed message on the way, under the top, is refused (`DataHashMismatch`); at the top it is skipped.
    - A run that is sent still carries what is about it and about its variables, http's facts among them, since a run is written in its own view. It belongs with 28: the day a run is given to somebody else to hold, the whole of it is closed.
    - **Ingi isn't at rest with the `.plang` file.** Looked at again later (backlog). Until then nothing is built that makes it harder to turn.
    - What a step reads in the app is as it was: `%page!status%` after `get`, `%answer!cost%` after a question.
61. Mine, passed by security (v26); the coder's shape comes before the build. What opens or goes on by itself lies under the app's word that the app made it, and the app gives that word only over what it made.
    - Why: the third way round 56's guard (codeanalyzer v10, by a run). Eve closes the app's stolen file again, for the app's public half; it opens to the old closed value, a goal saves it, and the next run opens it by itself. With no step at all; and through `decrypt %got.form%`, where no sender is on the value. The guard looks for a stranger to keep, and each way loses the stranger somewhere else.
    - The cause: the app signs all it saves, and `Secret.Opens` takes its signature over an encryption for "I closed this", where it says only "I saved this".
    - A closed value knows from its birth whether it was made here or read (`Encryption.Arrived`). Over one made here, the app's signature says its key's contract, the word no step may write (`ContractReserved`). Over one that arrived it says nothing, however it came: wrapped, in a form, through a list, by a step.
    - `Secret.Opens`: not sent, and the one it came in under is the app's and says that; or is one the setting trusts, as now. Who else signed isn't asked, and no sender is kept for it: the guard goes.
    - Plang's own store too: an arrived closed value isn't kept in a row under the signature it came with.
    - A saved run by the same rule, but its word (`plang snapshot`, reserved) stands in its first signature, from its birth: one on the send is lost when the run is saved encrypted.
        - Whether a run goes on is one question, on the snapshot, which `resume` and every new signature ask: the first signature says the word, it was made here or came in under a sender, and every one, the sender too, is the app's. Its end is asked by `resume` alone.
        - It goes on: the app signs over all of them, and the word stays. So one read from a file, or a callback that came back, can be saved, put in a row, and resumed later, as today.
        - It doesn't: when only the app's identities signed it, in use or archived, all the signatures go, and the word with them. With somebody else's among them it can never go on, so nothing is taken off for that, as 53 says. (The coder's, by a run. Mine, to take off only those of the identity in use, left a way round: an old run signed by the app's first identity, sent back by Eve once the app signs as its second.)
        - Nobody has signed it: a `sign` step says the word when the run was made by an edit here, since the goal vouches for its edit. Over one that was read (a run Eve wrote, inside her signed dict) it signs without the word, so that one doesn't go on (security, v27). A save or a send never says it.
        - What an edited run costs: saved without a `sign` first, it doesn't go on when it is read back. Today it does.
        - Reserved are the two words themselves, `plang encryption` and `plang snapshot`, asked of what was signed, a list's rows among them. Not all that begins with `plang` (security's proposal): the asking side compares exactly, and a program's own contract may well begin so.
        - `verify` with no contract takes the word on a saved run: it says only what the value is.
    - What it costs: a closed value that sat in a saved run, one that didn't open where it was read, or what is left of one encrypted twice, needs `decrypt` after it is saved again. `verify` by somebody else of a value the app closed for itself answers `ContractMismatch`.
    - Built in two parts: the closed value, then the saved run, passed by security (v27). They also said yes to the word outside naming the hash of the key's public half, and to `Secret.Opens` asking for any of the app's keys.
    - Security's three, kept: `Secret.Opens` still asks "not sent", since what the app sends carries the word too; the word hangs on the value the Data holds now and on the key that closed it, never on the Data's field; and a store row asks whether the value arrived before it asks what the signature covers (Eve's replay of a sent closed value, inside the five minutes, has the app's own word outermost).
    - For the docs: a goal that saves received bytes as a file can put back an older true file of the app's own, and it opens. The word has no end, as no file's signature has.
    - The tests: b7e1a4503, 16 red for the coder. By a run, before the build: a saved run Eve wrote herself, unsigned inside her signed dict, goes on in Anna's app, both taken out and saved and after `sign %got.run%`. By reading it is older than this branch, since a save signs all it saves; the merge mends it.
    - A value that came encrypted and is kept in a row of plang's own store holds `!encryption` there too, as in a saved run (46), so a later save to a `.plang` file closes it again, as 18 says. Today it is written open, without a word (the test designer, by a run). Not inside an encryption, where the value would answer with an older mark than the one it was just opened from.
    - Built: b3b8804d4 the closed value, fc3022600 the store row, 0c7d57454 the saved run. Not reviewed, and no full run yet.
    - What the built one refuses that went on before: a run encrypted and decrypted by steps in the same run (`SnapshotNotTheApps`).
    - A run taken out of a dict that was read from a file (`resume %job.run%`) is refused as it always was, `SnapshotUnsigned`: in a file only the outermost value holds a signature, on runtime2 too. (The coder and I had it as something this decision stops; the test designer's run shows not.) The error says that a run is saved by itself, and names the variable.
    - An edit of a run makes a new one, as a change does everywhere: it used to change the snapshot where it stood.
    - My reading of it, to the coder: a refusal that may answer null when the identities can't be listed, and null means that the run goes on; and a new flag on plang's writer (`Encrypted`) that one line where an encryption is opened does without.
    - Security passes it as built (v28), with the refusal that may answer null in two places, not one; both are being mended.
    - For the docs: a goal that edits a run and signs it vouches for the whole of it, whoever wrote it. And `verify` with no contract on a saved run says only that the signature holds: who signed is asked with `!signature.identity`.
    - Gate on 619ee7f26: C# 12,763 with 1 red (the standing one), plang 601 with none failed and 1 that runs out its time (the http fault, which waits for 60). `Writer.Encrypted` is gone. An unsigned run is refused by `resume` before it is read, which a test holds, so that answer stays there and not on the snapshot.
    - For the docs, not checked against the rule yet: `Documentation/v0.2/snapshots.md` ("What resume checks first", "Signed, in its own view") and `os/system/modules/snapshot/resume.description.md`.
    - The review (codeanalyzer v11, ac150e7a9): not passed. Eve finds no way in; the app's own run, once encrypted, didn't go on when it was kept again. Ruled:
        - **What a value came encrypted with is no part of what a signature covers**, as its name isn't: it says how this app holds the value, and the value is the same without it. The hashed record leaves it out, in every view. One inside the value stays covered, as a nested name does. Under two signatures a row's mark was outside them already, since those under are over the data as it crosses.
        - A run that goes on keeps, under a new signature, what any value keeps (`over`), and at the least its first one. So a `sign` step takes the place of the app's own last, as it says, and signing one run again and again no longer stacks up.
        - The app's own run signed by a step with a contract goes on: its first signature still says the word. That replaces "the first asserts no contract", from before the word was there. One a goal edited, and signs with a contract, doesn't: that signature says the contract, not the word.
        - `app.Snapshot` writes its bytes itself, as `wire.Of` does, to give them another type. It stays: one birth would need a new argument on a public method of the serializer.
        - Eight tests built on a run nobody can resume (`SavedRun()` read it from text) proved nothing; they are built on one the app took.
        - Built: ec77ce6da, 23cc8140c. With the mark out of the signature, one put onto a trusted signer's row would have opened another value in place of what they signed; plang's `Decode` opens only a value that is itself the closed one (the coder's, with a test). Left, for whoever can write the app's store: taking a mark off, and then the next save is open.
        - Gate on 23cc8140c: C# 12,775 with 1 red (the standing one), plang 601 with none failed and 1 that runs out its time (waits for 60).
    - Passed by the codeanalyzer (v12, c9431f365): nothing blocking. For the docs: whoever can write the app's store can take the mark off a row, and a later save is then open.
62. Not built here: **a signature is to cover the bytes as sent** (Ingi, with `ph-architect-plang-js`, `plang-js` decision 15), in a small branch of its own from runtime2 after this one, planned by `ph-architect-webserver` and reviewed by security. What here stands on a fresh write, told to them: a value closed with the app's own key (signed as it crosses, closed as the store writes it); a store row's signatures under its own; and the name and `!encryption`, which stand in the record and outside the hash. What it mends by itself: a message sent on is the bytes its writer signed (59's fault).
    - It must be in before 2.0b. Its first red rows are the four of 65 (an api's json, sent on unread, then read and saved; and the same never read, a row still to be written), with a number from a sender that writes no kind, and a message whose json is written otherwise than plang writes it (64).
63. `webserver` signs its requests with a contract of plang's own too (`plang request POST https://…`), so with a third word the list in `sign` gives way to one rule, that a contract beginning with `plang ` is plang's own. Built there, in its stage 3, after this branch. It turns 61's narrower form and the test that lets `plang meetup` through.
64. (mine) **What is closed with the app's own key is signed over the form it reads back in.** The test designer's run (eeace5f88): Bob's message and one of Eve's set as members of `%messages%`, nobody opens them, the list is saved `use encryption`, and the next run can't open the file (`DecryptFailed`): Bob's is lost with hers, and the save said nothing. It was signed as it crosses, where a part nobody opened is pasted as it came, and written as the store writes, where that part is read and written anew.
    - No attacker is needed (fa7ed7491): an escaped letter (`"\u0068ello"`) or a space in her part does the same, so any client that writes its JSON otherwise than plang does would.
    - A part nobody opened is read before the signing, as it is before the writing.
    - A part that doesn't read as the type it says (a long written `5.0`) stops the save with an error, and nothing is written. That stays.
    - Somebody else's signature over the data itself that isn't over it in that form (Eve's message alone, as it came) stops the encrypting with `SignedFormNotKept`, which names the signer's public key, and nothing is written. Whatever the key: for a friend or with a password `encrypt` said yes and the receiver couldn't open it. When 62 is built, the bytes are kept as they came and it goes through.
    - Built: 42b4fe413 (own key; the other two on their way), with one internal member, `View.Signed`, beside `Arrived`. It costs one more read and hash of a signed value (10,000 rows: 126 → 236 MB), nothing for one nobody signed.
    - `add %message% to %messages%` never had it: `list.add` reads her part. Nor has a friend's key or a password, which paste: Bob's beside Eve's opens.
    - Passed by the codeanalyzer (v14, 2c1eb5f93): nothing saved with the app's own key failed to open, and nothing refused would have opened.
    - Found beside it: a plain number Bob sends, read by a step and saved, can't be read in the next run. That is 65.
65. (mine) **A value a step wrote is opened before the app signs it, so it is signed in the form every later read of it holds.** `sign` has done that since before the branch; a send and a save didn't. Bob's step says `5`, nobody has read it, and it went out as `number`; Anna's step reads it and it is `number`, kind `long`, which isn't what Bob signed. Saved, her file can't be read in the next run (`DataHashMismatch`), and encrypted it is refused (`SignedFormNotKept`).
    - It is done where an identity signs, for a value a step wrote. `sign`'s own line stays: it opens whatever it is given, since who signs a value uses it, while who sends one on doesn't.
    - Corrected (2026-12-31): I had ordered it for all data nobody has signed, and that broke 61 tests (the coder's run). Content nobody has read goes out as it came, and stays so; broken json is passed on, not stopped at the sender. What somebody else signed, what plang's store keeps as written, and a failed result are left as they are too. A step's value that can't be read stops at the sender, with the read's own error.
    - Older than the branch (runtime2 bd90c71a3 does the same, the coder's run). Built here all the same: it loses a file without a word, and it changes what is signed, which costs nothing before the release.
    - Not taken: leaving the read number out of the variable, so that it keeps what Bob signed. By reading, it doesn't hold for a message read from a file, whose variable holds the file until it is used; and such a number would be parsed at every use.
    - Another sender than plang, that writes no kind, still meets it. That goes with 62.
    - What it can't reach: json an api answered, that Bob sends on without reading it. He signs it as `item`, kind `json`, as it came, which is right; Anna reads it, and it is a dict with typed values. Saved, it can't be read in the next run (`DataHashMismatch`); with the app's own key the save is refused (`SignedFormNotKept`). Run by the coder (7e480f127), four rows. It goes with 62, which keeps the bytes that were signed; until then it is a known fault, said in the release notes. runtime2 bd90c71a3 loses it too, in the same way (the coder's run, 303941316), so the merge makes nothing worse. It is lost as well when Anna never reads it: the save writes what is inside anew, under Bob's signature. Which line does it isn't traced.
    - 134 rows, every type sent, saved and read (723a30948): numbers are the one real fault. An image and a table were made in the test as no step makes them; prose and a parent aren't a program's to send (backlog).
