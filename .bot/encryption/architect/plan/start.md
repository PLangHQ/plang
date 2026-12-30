# encryption: a value only the right one can open

Branch `encryption`, from runtime2 once `birth-cost` is in. Not started: this is the plan. Worked the heavier way (Ingi, 2026-12-28): security reads the design before a test is written, and each stage is reviewed before the next one starts, since an encrypted value lives in files for years and a mistake in its shape can't be taken back.

## Why

plang can't encrypt. `crypto.encrypt` and `crypto.decrypt` are in the vocabulary and refuse (501). v0.1 can, for the app itself and with a password, but not for anybody else. An app that keeps something private, or sends something only one friend may read, has no way to do it.

## What the developer sees

```plang
/ for the app itself, with its default key
- encrypt %order%, write to %secret%
- save %secret% to 'order.enc'
- read 'order.enc', write to %secret%
- decrypt %secret%, write to %order%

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
- save %key% to 'friend.key'

- read 'friend.key', write to %key%
- encrypt %message% for %key%, write to %secret%

/ with a password, which the app never saves
- encrypt %x% with password %password%, write to %secret%
- decrypt %secret% with password %password%, write to %x%

/ another algorithm, for the run or for one step
- set %!crypto.setting.encryption% = 'aes-256-gcm'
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
- A channel can encrypt what goes through it: `set channel 'friend' call Send, encryption %key%`. The channel starts it, and the data encrypts itself.
- There is no delete: what a deleted key closed would be lost for good.

## The shape

Everything new is the crypto module's and a new `key` module's. In the locked core nothing is added: `data.Encrypt` and `data.Decrypt`, which do nothing today, get their work and a new shape, and a channel's `Encryption` becomes the key itself (decision 13).

**A key** (NEW, `module/key/type/key/this.cs`) follows `Identity` (`module/identity/type/identity.cs`): a name (saved, never sent), an id, a public half (sent), a secret (`[Store, Sensitive]`), when it was made. A friend's key is the same type with no secret and no name, as a friend's identity is.

**Data encrypts itself** (Ingi, decision 13). What is closed is the Data whole, and only the Data knows what that is, as it knows how to write itself and give its digest (`data.Digest(view, kind, context)`: the Data gives itself, the kind does the math). So `data.Encrypt(key)` writes itself and hands the bytes to the key, and answers the Data that holds the encrypted value; `data.Decrypt()` asks the encrypted value it holds. Both exist today and only hand back what they are (`data`, the transport file); here they get their work. Their shape changes (a key, a context, a task), which is a change to the locked `data` and part of what Ingi says yes to.

**Whoever starts it calls that one door:** the `encrypt` step, and a channel that has a key (`channel`'s `Encryption`, a text nobody reads today, becomes the key itself: also locked, also his). A channel encrypts what it writes after the events before the write have run, and decrypts what it reads before anybody gets it.

**The key does the math,** and each kind of key its own: one with its secret closes for the app itself, one with only a public half closes for its owner, a password makes a key that is saved nowhere. So `with key 'work'` and `for %key%` are one option of `encrypt`, and nobody asks which kind it is.

**The app's keys** are an own setting of the System's, as the identities are (`module/identity/setting/this.cs`): the ones in use, the first the default, and the archived. The two want the same class for "a list of named things, one of them the default, some archived", so the coder looks first at how one can serve both. A second copy of those hundred lines is not the answer; nor is a new core type without asking.

**An encrypted value** (NEW, `module/crypto/type/encryption/this.cs`) follows `archive`: an ordinary value, `{"@schema":"data","type":{"name":"encryption","kind":"xchacha20-poly1305"},"value":{…}}`, its kind the algorithm. In its value: the nonce, the closed bytes, and what the opener needs (the key's id; for a friend also X-Wing's part; for a password the salt and the rounds). No new `@schema` layer, which would be an addition to the locked serializer.

**What is closed** is the value as plang writes it, whole: type, value, properties. For the app itself it is written as plang's store writes it, secrets and all. For a friend it leaves the app, so `View.Send` judges it first: a secret the step names goes, one inside something bigger stops the step and is named.

**The algorithms** are kinds, as a hash's are (`module/crypto/type/hash/kind`), so the kinds are the list, a DLL can bring more, and `%!crypto.setting.encryption%` is a choice of them, as the signing setting's `Hash` is.

| What | With | From |
|---|---|---|
| the value | XChaCha20-Poly1305, or AES-256-GCM | NSec 26.4.0 has both |
| a key to a friend | X-Wing (ML-KEM-768 and X25519) | libsodium 1.0.22, which NSec brings; NSec has no door to it, so plang calls libsodium itself |
| a key from a password | to settle with security: PBKDF2-SHA256 at 600,000 rounds as v0.1, or Argon2id, which libsodium has | |

**The lock** (NEW, `module/crypto/code/ILock.cs`, an `ICode`): closes a key's secret when it is saved and opens it when it is read. plang ships `none`, which leaves it as it is. A saved key says which lock closed it.

## What must hold

1. Every failure to open is one error, `DecryptFailed`, whatever was wrong, so nobody learns from the difference. A key the app doesn't have, and a password that is missing, are said plainly: they tell nothing about what is inside.
2. The algorithm, the key's id and everything else outside the closed bytes is bound into them, so none can be swapped.
3. A nonce comes from the machine, never from `%GUID%`, and never twice.
4. A lock that is named and not loaded stops the step. It never falls back to `none`.
5. A password is never saved, never shown, and is in no error. An empty one is refused, and never becomes the default key.
6. A secret stays a secret: `****` where it is shown, and after `decrypt` what was `sensitive` is so again.
7. What can't be encrypted stops the step. Nothing plain ever comes back as if it were encrypted.
8. What arrives plain on a channel that encrypts is refused, never passed on as if it had been closed.
9. No name from outside is ever taken (decision 14). A key or an identity that arrives has no name here until this app's own people give it one, and what is shown to a person who must trust it is the public key.

## For security, before a test is written

1. A friend can close my signed message again for somebody else, who then thinks I wrote to them. Is the receiver's key bound into what is signed?
2. What does the key's id give away: two values made with one key can be seen to belong together. Is that fine for a friend's key?
3. `none` and then `mylock`: what happens to the keys saved already, and to the copy of them that lay open?
4. `code.setDefault` and `%!crypto.setting.lock%` both choose a provider. Which one is the answer?
5. PBKDF2 or Argon2id, and with what cost.
6. The X-Wing standard is a draft (11, September 2026). Which draft does libsodium follow, and what do we do if the last one differs? The kind's name could say it.
7. Is a friend's key taken only when it is signed, and what does the developer check it against?
8. With a password: is a value written as the store writes it, or judged as something sent?
9. Where does plang take or show a name from outside today, beyond an identity that is sent whole? Every place where a person is asked to trust somebody is looked at.

## Stages, each reviewed before the next

| Stage | What | Ends with |
|---|---|---|
| 0 | security's answers to the nine; the builder measures the wordings above against actions that only have their teaching | this plan says what holds, and every wording builds right 9 of 10 |
| 1 | keys: the type, the setting, the six actions and `get`, the lock with `none`; an identity's name stays in | keys made, named, archived, saved and read back |
| 2 | `encrypt` and `decrypt` for the app itself, both algorithms, the setting, `.enc` | a value closed in one run opens in the next |
| 3 | for a friend | two apps, one message, nobody else |
| 4 | with a password | |
| 5 | a channel that encrypts what it writes and decrypts what it reads | two apps over a channel |
| 6 | docs, teaching, a move of the tests into the concept tree | merge |

## Tests

One plang test for each thing under "What the developer sees", at `test/plan/encryption/`, in words, built by the builder. The two-app ones run a sub app in a folder of its own. In C#: each rule under "What must hold", each with one byte changed in every field that lies outside; published test vectors for XChaCha20-Poly1305 and AES-256-GCM, and for X-Wing those of the draft libsodium follows; a file written by this branch, kept, so a later change that can't open it goes red.

## What goes

- `encrypt` and `decrypt` as they are, with their two 501 errors and what the docs and the teaching say of them.
- The name in what an identity sends, and the reading of one.

## Not in this branch

A provider that really locks the keys. The identity's own key behind the same lock. Encrypting the whole store. Taking a key out of the app, which waits for critical actions, as an identity's does. Reading what v0.1 encrypted.

## Patterns

| Piece | Pattern | How |
|---|---|---|
| the Data closes itself | the value answers | the step and the channel both call `data.Encrypt(key)` |
| the key's math | a type per kind | no `if` on what kind of key it is |
| algorithms | a type per kind, decided at birth | a kind each, as a hash's |
| the encrypted value | saved data maps by its tags | `[Out]` and `[Store]` on its members, no envelope of its own |
| the default key | the first asker loads it | made at the first `encrypt`, never at start |
| keys and identities | one concept, one birth | one class for the named list |

## Decisions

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
12. Mine: a `key` module beside `crypto`, as `identity` is beside `signing`; one option of `encrypt` for "with key" and "for"; the type `encryption` and no new schema layer.
13. Data encrypts and decrypts itself, and a channel starts it. (Ingi: "shouldn't data know how to encrypt it self, and decrypt? And isn't it channel that initiates that encryption that's calls data") I had asked to remove both from the core; that was wrong, and they get their work instead.
14. No name is accepted from outside, for anything: only the public key. (Ingi: "if we ever start to accept name, somebody can start to call him self "Ingi" ... now we have 2 Ingi with different public keys")
