# Trace 5: stage 3, for a friend

Read at c01490984 (decision 34 as fixed with v12). Three throwaway tests were run and deleted (marked **run**); the rest is reading. No production code.

## What doesn't fit the plan

**1. "`encrypt` refuses a friend's key that holds no signature" shuts out every key an app has stored. (run)**

| Where `%key%` comes from | Signature on it |
|---|---|
| `read 'friend.plang'`, and a copy of that variable | yes, the friend's |
| `{"name": "Anna", "key": %key%}` | no |
| the same dict saved to a `.plang` file and read back | no: the file is signed by the app, the key in it by nobody |
| `get my encryption key`, in the app itself | no |

So an app with an address book could never encrypt for anybody in it, and a key kept in a database would have none either (read, not run). I suggest the refusal goes. By decision 17 whose key it is, is asked by the goal (`if %key!signature.identity% is %anna%`), when the key arrives; after that the app has chosen to keep it.
If it stays, it is asked in `Encrypt.Start`, in the branch for a key with a public half, of `(await Key.Follow(Context)).Signature` after the key was read. The option's own Data holds none: only the variable gets what the read brought (run).

**2. The writer can't name an end.** Decision 34 checks "the end its signer named", but `encrypt` has no option for one, so there is never one. v12 counts on it as the writer's way to stop an old message. Either an `Expires` on `encrypt`, as `sign` has, or the sentence goes. It would be a new option, so I only ask.

**3. Two checks can't come where decision 34 puts them.**
- **The size isn't among the first.** `Decode` checks the outer signature before anything else, and that hashes the whole layer. The cap still comes before a character is decoded or a secret touched, as rule 10 says.
- **The lock opens before `check`.** To try a pair, its lock must first open the pair's secret. With `none` it costs nothing. With a real lock, a message that fits none asks it once for each key. v12 has said this of locks.

**4. In a new run the app's keys may not be read yet when a message comes.** `System.Setting.Get<key.setting>()` answers a setting whose rows nobody has read; only the key provider's own door loads them. Tried without that, a message would stay closed and nobody would know why. So the trying belongs with the provider (below).

**5. A name in the closed bytes gets in. (run)** The hash never covers a Data's name, so one put there by the writer passes the check, and the Data is called that. `Decode` drops it for what arrives; `Decrypt` reads with `Wire` and must drop it itself. (Rule: no name is accepted from outside.)

## `encrypt %message% for %key%`, from the step to the bytes

1. **`Encrypt.Start`**: a key with a public half is a friend's, a text is one of the app's own. One of the app's own whole keys (`%keys[0]%` out of `list encryption keys`) has a public half too, and is used by that half alone. No question of archived or of the lock: this app opens nothing with it.
2. **`Data.Encrypt(key, algorithm)`**, the signature it has today. The body changes in one way: it asks the key how the Data is written for it, so there is no `if` in it:

| Asked of the key | The app's own part | A public half |
|---|---|---|
| its view | `Store` | `Send` |
| what the inner signature asserts | nothing | the one contract |

3. **The judging comes first**, `view.Judge(this)`, before the Data is copied or its variables are read. Afterwards nobody can tell what the step named. (`Store` judges nothing and answers the Data itself.) What it answers is copied, and content not read yet is read.
   **Run:** `%pw%` goes with its characters and comes out as a secret again; `%box%` with a secret in it stops with `box.in is a secret, name it by itself`.
4. **The signature is made here, not in `Encode`:** `identity.Sign(copy, view, null, contracts, context)`. `Encode` signs only what has no signature, so it writes this one. That is how the contract gets in, with nothing changed in `Encode`. For the own part it is the call `Encode` makes today.
5. **`Encode(bytes, signed, context, view)`**, in the view the judging answered.
6. **`key.Encrypt(bytes, identity, algorithm, context)`**: X-Wing gives the ciphertext and the secret; from it the value's key and `check`; everything outside is bound. `identity` is taken from the signature just made (`signed.Signature.Identity`), so the layer and what is inside can't name two. Then the cap. The secret and both derived keys are wiped.

**The contract:** `plang encryption for <SHA-256 of the 1,216 bytes, base64url>`. The word is yours to choose.

**Where `sign` refuses the word:** in the action, `sign.Start`, and only there. `Identity.Sign` is the door `Data.Encrypt` itself uses, so it can't refuse; every other caller passes no contracts. The contracts are read once there and what was read is handed on, since a variable may answer something else the second time. Any case of the letters is refused.

## A message that arrives, from `Decode` to `%message%`

| # | Check | Where |
|---|---|---|
| 1 | the fields: the exact set, lengths, base64url | `data/schema/encryption.cs`, during the read |
| 2 | the outer signature: hash, signer, window, nonce | `Decode`, `signature.Check(read)`, as today |
| 3 | it has one (`UnsignedPlang`) | `Decode`, as today |
| 4 | it is a message | `Opened` |
| 5 | the outer signer is `identity`, letter for letter, and is none of the app's own | `Opened`, no secret used yet |
| 6 | the size | `Encryption.Decrypt` |
| 7 | each pair, in use and then archived: lock, X-Wing, `check` | the key provider |
| 8 | the value | the key |
| 9 | the inner signature holds, its signer is `identity`, and it has exactly the one contract, for this pair | `Encryption.Decrypt` |

**A message or a file** is told by the question `Opened` asks today: whether what it was read from has a window. A file and the store have none; a url has one; no origin at all is a message. The own part opens where there is none, a friend's where there is one. Content unpacked from an archive has no origin and counts as a message, which is safe: the outer signature must be fresh.

The answer has no signature, holds the `Encryption`, and gets the receiver's name. Any "no" from 4 on answers the closed value, with no error.

**A thing to know:** if the writer's app gets another default identity between `encrypt` and the send, 5 says no and the message stays closed at the friend's, who can still `decrypt` it. For the docs.

## An explicit `decrypt` of a friend's file

`Data.Decrypt()` needs no change. `Encryption.Decrypt` does steps 6 to 9; 4 and 5 are not asked, since somebody else may have handed it in.

- The closed bytes are read in `View.Out`, never the store's (F-C1), by `Wire` and not `Decode`, so only one layer comes off.
- The trying is **one new member on `IEncryption`** (the key module's, not locked): the app's keys open a closed value, the own part by its id and a friend's by trying. It loads the rows first (point 4), and never makes a key. It takes the place of the lookup `Encryption.Decrypt` does itself today.
- X-Wing's call may answer an error for a bad X25519 half. That is "this pair doesn't fit", as a wrong `check` is.
- The closed characters are decoded once, and only for the pair whose `check` fits.
- The error's text says today that the value "isn't one of the app's own". It needs words that fit both.

## Does `signature.Check(context)` do what 34 says?

**Yes. (run)** For a Data read out of bytes in `View.Out`:

| | `Check(context)` | `Check(read)`, the arrival's |
|---|---|---|
| asked twice | holds both times | counts the nonce |
| past the window | holds | `Expired` |
| one word changed | `DataHashMismatch` | |

Dropping the signature afterwards is needed for one more reason than v12's: `verify %message%` would have failed every time with `ContractMismatch`, since it takes our contract for one the step didn't ask for (run).

## The encrypted value's shape

Its fields differ by part: `key` and `salt` for the own, `identity`, `ciphertext` and `check` for a friend, and a password's in stage 4. With all of them on one class, each write, bound and read asks which part it is. I suggest a type for each part, decided at birth: `module/crypto/type/encryption/part/`, one class each, holding its own fields, writing them and binding them. `%order!encryption.key%` and `%message!encryption.identity%` read as in the plan. The own part's layer stays byte for byte as it is, and the kept file of 2a proves it.

`identity` is an identity and not a text, so `if %message!encryption.identity% is %anna%` works by itself.

## New names

| Name | Where | Locked |
|---|---|---|
| `encryption.part.@this`, one for the own part and one for `xwing-11` | `module/crypto/type/encryption/part/` | no |
| `Identity`, `Ciphertext`, `Check` | the friend's part | no |
| the view and the contract a key asks for | `encryption.key` | no |
| `Encrypt`, `Decrypt` on the pair (libsodium's `crypto_kem_xwing_enc` and `_dec`, both in the one that ships) | `encryption/key/pair/` | no |
| the one member on `IEncryption` | `module/key/code/` | no |

**In the locked core, bodies only:** `Data.Encrypt`, plang's `Opened`, and the layer's reader. No member is needed there.

## For you to decide

1. Point 1: does the refusal of a key without a signature go?
2. Point 2: an end on `encrypt`, or not?
3. The contract's word, and a type for each part.
