# Trace 4: stage 2a, the layer

Read at 7dbd73b2a. Two throwaway tests were run and deleted (marked **run**); the rest is reading. No production code.

## What doesn't fit the plan

**1. An opened value can't keep the signature that was inside. (run)**
The own part closes in the store's view, so the inner signature covers the stored form. A value signed in `View.Store`, read back and then encoded in `View.Out` keeps that signature, and the receiver answers `DataHashMismatch`. Seen for a dict and for an identity; a plain text got through, since both views write it alike.

```
Store  {"@schema":"data","name":"lines","type":{"name":"dict"},"value":{"total":9}}
Out    {"@schema":"data","type":{"name":"dict"},"value":{"total":{"type":{"name":"number","kind":"long"},"value":9}}}
```

So `read 'order.plang'`, then sending or saving `%order%` unchanged, would give something nobody can read. The inner signature is checked at the open and then not put on the answer; the next write signs afresh. The price: `%order!signature%` is empty on an opened value, also for one let through by `crypto.setting.signer`, where who signed is worth asking.
The same mismatch exists without encryption for any Data read from a store row and sent on. I have only made it happen in a test. For the backlog.

**2. `!encryption` on a file that isn't opened yet needs three more lines, in places the plan doesn't name.**
`read 'order.plang', write to %order%` answers an unread file. `!signature` works there because it is named in four places, each of which needs `Encryption` beside it:

| Place | What it does for `signature` | Without it for `encryption` |
|---|---|---|
| `variable/code/Property.cs:25` | a sent property never answers it, and it can't be set | rule 31 fails |
| `item/content/this.cs:24` | decodes the file to answer | empty, in the plan's own example |
| `item/file/this.cs:59` | a file of another format isn't read for it | a `.json` file is decoded to say "none" |
| `item/source.cs:352` | raw characters aren't read for it | the characters are parsed for nothing |

All are inside existing bodies: no new member, no signature changed. I count them as part of "`Encryption` seen as `!encryption`", but it is yours to say.

**3. `data.Encrypt(key)` has nowhere for the algorithm, and `data.Decrypt()` nowhere for a password.**
`encrypt %x% with aes-256-gcm` is one step's choice, and `key.Algorithm` is already the pair's kind. Both signatures are locked once made, so they should be right the first time: `Encrypt(key, algorithm)` and `Decrypt(key)`, with no key for one the value names itself. A password's key goes in the same slot in stage 4.

**4. Rule 21 separates a file from a url, and `Decode` isn't told which.**
`origin` is set for both. What tells them apart exists: `path.Window(setting, context)` answers no end for a file and a message's window for any other path (`path/this.cs:216`, `file/this.cs:70`). "Kept, not sent" is the same question. So the own part opens when the view is Store, or when `origin` has no window. No type check and nothing new.
A `.plang` unpacked from an archive has no origin (`archive/…/compression/this.cs:52`), so it is read as a message, and what is encrypted in it stays closed.

**5. Taking the signature off has to take the mark off too, or a taken value gets the app's own signature.**
Rule 33 says a value that arrived closed is a layer only under the signature it came with. The stream channel drops that signature (`channel/type/stream/this.cs:72`) and `Encode` then signs with the app's. If the mark is still there, a layer somebody caught goes out bare under the app's own signature, and saved it opens by rule 28.
So the encrypted value knows from its birth whether it arrived, as a signature knows its arrival. `Data.Signature`'s setter and `Changed()` drop the mark when the signature goes and the value is an arrived one. One that `encrypt` made keeps it. A row with no signature gets no mark at its read.
What follows: a friend's message passed on by `write out` loses the friend's signature, as every signed value does there today, and is then a value inside a `data`. Rule 33's "passed on is still from the friend" holds for a file and an http body, not for a stream.

**6. One `decrypt` could take off two layers.**
`encrypt %secret%` closes an encrypted value. If the inner bytes are read through `Decode`, the inner layer meets rule 21 (Store view, the app's signature) and opens too, and what comes back isn't what went in. `Decrypt` therefore reads the inner bytes with `Wire` and `signature.Check` itself and never goes through the opening in `Decode`.

**7. `%!crypto.setting.signer%` has the name of a method on its base.**
`setting.@this` has `internal virtual Signer(context)`, who signs the row (`setting/this.cs:179`). A property `Signer` hides it and must be written `new`. It works, but two things have one name. Another word would be cleaner; the word is yours.

## The layer's fields, for the app's own part

```
{"@schema":"encryption", "v":1, "type":"xchacha20-poly1305", "part":"own",
 "key":"<the key's id>", "salt":"…", "nonce":"…", "value":"<the closed bytes>"}
```

- **Each part has its own exact set of fields.** A friend's and a password's get theirs in stages 3 and 4 with nothing changed here. A change to one of these sets is `v: 2`.
- `salt` is 32 bytes; `nonce` is as long as the algorithm says (24 or 12). Bytes are base64url, and one written another way is refused, as in a key.
- **Refused as malformed:** an unknown field, one missing or given twice, `name`, `properties`, `signature`, a wrong length, a `v` or `part` it doesn't know. A newer app's layer therefore can't be passed on by an older one: strict reading and rule 27 can't both hold for a form it doesn't know.
- **Not malformed:** an algorithm that isn't loaded, or a key the app doesn't have. The value stays closed.

**The bound bytes,** built as `key.Bound` builds its own: each field after its length (4 bytes, big-endian), the salt and the nonce as raw bytes:

```
"plang encryption 1" · type · part · key · salt · nonce
```

The key for one value: HKDF-SHA256 of the key's own part, with that salt, and as its info `"plang encryption key 1" · type · part`, written the same way. The id isn't in the info; it is in the bound bytes.

**One question for security, before the fields are fixed.** Neither algorithm commits to its key: somebody can make closed bytes that open under several keys. That matters where many keys are tried on what a stranger sent: a password, and a friend's pairs. The own part names its key, so I see no use of it there. As each part has its own fields, a check value can come with stages 3 and 4. Is that right, or should the own part have one from the start?

## The reader

- `data/schema/encryption.cs`, beside `signature.cs`, and one line in the registry (`schema/this.cs`). It is sync, so it only makes the closed value and marks the Data. It opens nothing.
- **`signature.cs`, the `value` case, changes:** today it reads what is beneath with the data reader whatever that is. It must read the layer by its `@schema`, and take only `data` or `encryption` there.
- A value inside a dict or a list is a row of type `encryption`, read by a small reader in the crypto module through the same layer reader, as a kept signature is (`signature/serializer/Reader.cs`). It gets no mark, so it stays closed (rule 26).
- Properties refuse any layer but `data` already.

## The write

`View.Record` gets `layer`, true only at the root. The bare layer is written when `layer` is true and the Data's `Encryption` is the very value it holds (trace 3). The hash and the write both pass there. An encrypted value put into a dict keeps its mark, and `layer: false` is what makes it a row.

## Where it opens

`plang.Decode`, after `signature.Check` and the `UnsignedPlang` refusal, when all of these hold:

1. the Data's `Encryption` is its value: a layer at the root;
2. `part` is `own`;
3. it is kept, not sent (point 4 above);
4. it has a signature, and that is the app's own or one let through (below);
5. it is no bigger than the setting's cap;
6. the key is there, its lock is loaded, and the bytes open.

Then `Decode` answers what `Decrypt` gave, with `Encryption` set. If any fails, the closed value is the answer, with no error and no word of which.

**Whose signature (rule 28):** `crypto.setting` is asked, `setting.IsOwn(read.Signature, context)`. That is the base's method, which asks the app's identities, in use and archived; it is what a saved row is asked today (`actor/setting/this.cs:461`). Then the list of others. As a `list<identity>` it compares by public key, and a text in it is a key.

## What `decrypt` keeps (rules 22 and 23)

For the own part, **nothing**. It is read in the store's view, where no nonce is counted, so opening it twice works by itself, and each `decrypt` proves its key because it does the whole work again. The kept answer is only needed where the nonce counts, in stages 3 and 4. I suggest it is built then. Until then no opened copy stays in memory inside `%secret%`.

`%secret%` is unchanged after the step because `Decrypt` answers a new Data. That one has no `Encryption`, so the next save is open. Only `Decode` sets it.

- `decrypt` of a value that was opened at its read (`%order%`) answers a copy with `Encryption` off.
- `decrypt` of a value that never was encrypted: the plan doesn't say. I would refuse it, with an error of its own and not `DecryptFailed`.

## `encrypt`

- **It must settle the value first. (run)** A step's option still holds its variables. Written in the store's view, `{"who": %n%}` is closed as `"%n%"` and not as `"Anna"`. `Value.Settle()` before the close gives `"Anna"`.
- Then a copy with no signature, `Encode` in the store's view (which signs it), and the key closes the bytes.
- `Algorithm` on the action is a text today. It should be a choice of the kinds, as a hash's is, which moves the action's page.

## New names

| Name | Where | Locked |
|---|---|---|
| `Encryption` | `data` | yes, decision 20 |
| `encryption` (reader) | `data/schema/` | yes, decision 20 |
| `encryption.@this`: `Version`, `Part`, `Key`, `Salt`, `Nonce`, `Closed` | `module/crypto/type/encryption/` | no |
| `encryption.kind.@this` with `xchacha20-poly1305`, `aes-256-gcm` | `module/crypto/type/encryption/kind/` | no |
| `Encryption`, `Max`, and the list of point 7 | `crypto.setting` | no |
| `IEncryption.Whole(key, context)` | `module/key/code/` | no |

`Whole` is needed because only `Default` gives a key with its secrets today. It takes a key held by its name or its id alone and answers the app's whole one, in use or archived. `encrypt … with key 'work'` and the layer's id both ask it.

## For 2b, seen on the way

`SetValue` is both "the value got a new member" and "the variable got another value" (`data/this.cs:402`, `this.Navigation.cs:70`). `Encryption` should stay for the first and go for the second. In 2a nothing is closed again, so it does no harm there.
