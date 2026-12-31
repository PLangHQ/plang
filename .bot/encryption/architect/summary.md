# encryption: the architect's log

## 2026-12-31: done, ready to merge

A value can be encrypted for the app itself, for a friend and with a password, and it opens by itself where it is read. With it came what the plan calls 2b: who signed the data (`%x!signature.list%`) and who sent it (`%x!sender%`) are two things, what is about a value (`%x!note%`) stays in the app, and an identity's name no longer goes out. The last two rules are mine: what is closed with the app's own key is signed over the form it reads back in (64), and a value a step wrote is opened before the app signs it (65), which mended a number that couldn't be read back.

Every stage is done. The gates on 11a630bdb: C# 12,970 with the standing root one red, plang 600 of 601 with one skipped, the llm tests live 13 of 13; codeanalyzer v15 and security v30 PASS; the docs, the release notes and the teaching are in, and the plan's tests are moved to the concept tree.

Known and left: json an api answered, sent on unread, can't be read back from the file it is saved in. runtime2 does the same. It goes with the signature over the bytes as sent (62), the next branch, whose first red rows are in `.bot/encryption/coder/json-rows.md`.

For Ingi, none of it in the way: whether `append` to a `.plang` file should stop the step (my suggestion is yes); a `.plang` file read twice in a run; what `!` in a `.plang` file should do (60, to look at later); quantum-safe signatures (undecided, in the backlog).

## 2026-12-30, later: `!encryption` (Ingi, decision 18)

A value that came encrypted opens where it is read, from a file too, holds `!encryption` beside `!signature`, and is encrypted again when it's saved as `.plang`. It replaces the file half of decision 16. Security read it (v6): PASS with rules 21 and 28 to 32. Its rule 28 bound the file's path in; Ingi said no (decision 19): the signature over it must be the app's own, with a setting. That rule let a taken value in through a field of what somebody sends, so rule 33 is new, and both are with security (v7). Ingi said go before going to sleep (decision 20): stage 0 and stage 1 start now, stage 2 waits for v7.

## 2026-12-30: designed with Ingi, one question at a time

The plan is [plan/start.md](plan/start.md), with his decisions 1 to 11 at its end. Security reads the design next, before a test is written; nothing is built. The branch starts from runtime2 after `birth-cost`.

| Stage | What | Status |
|---|---|---|
| 0 | the wordings measured | done: all 10 of 10 (fdd6357a4) |
| 1 | names from outside, keys | done; the last fix is 9717507ea; f1011ef9b's gate is green but for the standing root one |
| 2a | encrypt and decrypt for the app itself, and a file opening where it's read | **done** (551ffb10e): security PASS (v11), the review's findings fixed, the full run green but for the standing root one (C# 12,381, plang 582 of 583, one skipped). Not run: the llm tests live |
| 2b | closing it again when it's saved, and `save … use encryption` | his go is there (decisions 42 and 43, 2026-12-30): the shape is on `encryption-shape` (ecb2e79af), the trace is ruled on (44), the tests are there (12c1a8551, 41 red), the coder builds, the builder measures the wordings |
| 3 | for a friend | **done** (b290288e1): security PASS (v13), the reviewer PASS (two things to tidy go in with stage 4, decision 39), the full run green but for the standing root one (C# 12,417, plang 583 of 584, one skipped). Not run: the llm tests live |
| 4 | with a password | **done** (8dadd7cca): security PASS (v15), the reviewer PASS (b452e519f) after two findings (decision 41), the full run green but for the standing root one (C# 12,483, plang 586 of 587, one skipped). Not run: the llm tests live |

For Ingi, one at a time, before stage 2b:

1. Answered (decision 42): the report is a new value and is saved open; `save` gets an option, an object, for encrypting. The object is the setting class `crypto.setting.encryption` (`algorithm`, `key`, `password`), the same one `encrypt` uses; he has said yes to it.
2. The setting that lets others through: a list of public keys (security's, and mine), not one switch that lets everybody through.

3. Not needed any more: the save closes the value, so plang's format is told nothing (decision 42).

4. Answered (decision 48): opening strips no signature. `%message!signature%` is the one next to the data (who wrote it), `%message!encryption!signature%` the top one (who sent it).

4b. Answered (decisions 50, 54 and 57): what a friend encrypted opens by itself whoever sent it; a signature on the data ends only when its signer named an end, and only the nonce of the one on top is checked.

5. `append` to a `.plang` file leaves the value open after the first one, in an encrypted file too, and nothing reads it back (run, decision 45). Shall the step stop with an error? My suggestion is yes.

5b. Answered (55): start fresh; no signature made before 2b verifies, and nothing reads one.
6. May a goal ask `%message!signature.created%`, `.expires%` and `.contracts%`? They are there in C# and not marked for plang (decision 49). My suggestion is yes.

7. Answered (decisions 55 and 56): signing the data and sending it are two things. `%x!signature.list%` is who signed the data, at most 256; a send puts the app's on top and touches none of them. Who sent it is `%x!sender%` (his). Only the sending counts once (57). Later: a `.plang` file read twice in a run.

With the webserver, not now: who signs for a visitor with no key, and whether bytes saved to a `.plang` name are written as a value.

Example:

```plang
- encrypt %order%, write to %secret%
- decrypt %secret%, write to %order%
```

### What was weighed on the way (moved from the backlog)

- **Its own branch, after the cleanup** (Ingi, 2026-12-22: "yes encryption is its own branch, it should be a new key stored in system.sqlite. p256 is no longer recommended, so p3xx is needed"). So the key is a new one, never the identity's, kept in the System's store (today `.data/setting/data.sqlite`, table `setting.system`; there is no `system.sqlite` in v0.2). This replaces "keyed from the identity key provider".
- **Worked the heavier way:** a review after each stage, security in from the design on (Ingi, 2026-12-28: "Okay, that sounds good"; why, in `.bot/json-append/claude-md-proposals.md`).
- **What the developer sees** (Ingi, 2026-12-30: "Yes"): `encrypt %order%, write to %secret%`, save it, read it, `decrypt %secret%, write to %order%`. Any value can be encrypted, and what comes back is the same value: an order is an order, a number a number. `%secret%` shown is only scrambled text.
- **The two mistakes in the plan's first shape** (Ingi, 2026-12-30: "you just made 2 fundamental huge mistakes that would have taken this task in a very wrong direction"): the work was put on the key and `Data.Encrypt` was to go; and a shape was made beside `@schema`, with a channel that encrypts. Ingi had settled the layer on 2026-06-15, and four comments in the code name it (`signature/this.cs:316`, `writer.cs:71`, `IWriter.cs:80`, `this.Transport.cs`). The plan was then checked against the signature layer from its write to its read, which found four more things (the table "How it stands on the code").
- **It follows plang's schema** (Ingi, 2026-12-30: "I think it should follow plang schema, so we have all the type info"; I agreed): what is encrypted is the whole value as plang writes it (type, value, properties), so the type is inside and `decrypt` reads it back. My shape for the outside, not decided: an ordinary value of a type the crypto module owns, its kind the algorithm, as `archive` is with `gzip`, and no new `@schema` layer, which would be an addition to the locked serializer. To look at on the branch: a value of a schema the friend's app doesn't have.
- **The encryption key is never the signing key** (Ingi, 2026-12-30: "It should be separate from signing key, it is good security practice not to use the signing key as encryption key"). Where it is made and kept, and whether it hangs with the identity, he wasn't sure of, and asked how v0.1 did it.
- **How v0.1 did it** (read on `main`, 2805d249a, `Services/EncryptionService` and `Documentation/Encryption.md`): one random AES-256 key for the app, made at the first `encrypt`, kept plain in `.db/system.sqlite` in a list (default, archived) and found by its hash. Nothing to do with identity. It could encrypt for nobody else. Beside it, `encrypt %x% with key %key%`: a password the app is given and never saves (PBKDF2, 600,000 rounds).
- **The keys are the app's, not the identity's** (Ingi, 2026-12-30: "that would be the responsibility of the developer that makes the app to think of those types of connection, but we need to be able to create, archive, delete keys(not sure about delete even), keys should have name on them, and one should be default"). So an app may have several, each with a name, one the default; which key goes with home and which with work is the developer's. That is what the identity module does already (create, list, get, rename, set default, archive, unarchive), so the keys follow its shape. They are made at the first ask and kept in the System's store, and an identity only signs the public half when it is handed over.
- **No delete** (Ingi, 2026-12-30: "Agree no delete"): what was encrypted with a deleted key is lost for good. An archived key isn't used for anything new but still decrypts.
- **A key's name never goes out** (Ingi, 2026-12-30: "We give key a name because we want to say, "- set 'work' key as default encryption key", name should not go out, it is only for internal use, for humans"). So the name is saved and shown to the app's own people, and is in neither the public half that is handed over nor an encrypted value. What an encrypted value holds to find its key is an id that says nothing, so `decrypt` needs no name and a renamed or archived key is still found.
- **An identity's name stops going out too** (Ingi, 2026-12-30: "Yes stop sending identity name, it's just for internal"), on this branch. Today it's sent to another app (`SentIdentityTests` pins it), so that test's name line changes with this decision.
- **Mine, told to him:** one name covers both, the key for the app itself and the pair for friends.
- **Encryption with a password is kept** (Ingi, 2026-12-30: "Yes"), written `encrypt %x% with password %password%`, as `with key` names one of the app's keys. The app never saves the password.
- **For a friend: X-Wing** (Ingi, 2026-12-30: "Yes"), in place of the P-384 he named on 2026-12-22: NIST treats every curve alike (below), so P-384 lasts no longer than P-256. X-Wing is ML-KEM-768 and X25519 together, so a message stays closed while either one holds. No OpenSSL 3.5 is needed: libsodium 1.0.22, which plang ships through NSec 26.4.0, has it for every platform (`crypto_kem_xwing_*`, seen in the linux-x64 file); NSec itself has no door to it, so plang calls libsodium directly. The other way, .NET's `MLKem`, needs OpenSSL 3.5, which Ubuntu 24.04 doesn't have; BouncyCastle 2.7.0, also in plang, has ML-KEM but no X-Wing. X-Wing is still an IETF draft (11, September 2026), so an encrypted value names its algorithm. To check on the branch: which draft libsodium follows.
- **The value itself: XChaCha20-Poly1305** (Ingi, 2026-12-30: "I was also thinking, what is it called chacha something"; I agreed), for the app itself, for a friend (X-Wing gives the key) and with a password. It replaces the AES-256-GCM I had written. Both have 256-bit keys and no end date. An app's key is used for years with a random nonce for each value: libsodium's page gives AES-GCM 2^32 values for one key and XChaCha no practical limit, and libsodium's AES needs the processor's own AES while XChaCha runs everywhere. NSec 26.4.0 has it. What AES has over it is speed on a server, and NIST's own approval.
- **The algorithm is a setting, from a list** (Ingi, 2026-12-30: "Agree on xchacha as default, but this needs to be a setting so developer can change, and we need some list of encryption standard they can choose from"). As the signing setting's `hash` does it today: a choice of the type's kinds, so the kinds are the list; `encrypt %x% with aes-256-gcm` for one step, as `hash %x% with sha256`; and an encrypted value names its own, so it is opened with the one it was made with whatever the setting says later. The list is XChaCha20-Poly1305 and AES-256-GCM (Ingi, 2026-12-30: "Those 2 are enough"); a loaded DLL can bring more kinds. The examples only `set` the setting: no `save` step is needed (Ingi: "No new to save setting, btw"), as a set in the app's start holds for the run.
- **The keys lie unencrypted for now, behind a provider** (Ingi, 2026-12-30: "Yes, unencrypted for now, I think we need some code provider that decrypts the keys, for now that provider is "none" or something like that, then anybody can write their own, and override"none" in setting"). A code interface of the crypto module's that locks a key when it is saved and opens it when it is read; the one plang ships is `none`. The setting names the one to use.
- **Mine, to look at with security:** each saved key says which provider locked it, so the setting can change and the old ones still open; a provider that is named and not loaded stops the step, and never falls back to `none`; what happens to the keys already saved when the setting changes; two ways to choose a provider, this setting and `code.setDefault`, must not become two answers; the identity's private key could use the same provider later.
- **The first version does both** (Ingi, 2026-12-22: "both local and for friend on encryption"): `encrypt %password%` for the app itself, and `encrypt %message% for %friend%`. To design on the branch: how the app gets a friend's public key (the identity's own key signs, it doesn't encrypt), and what a Linux without OpenSSL 3.5 does. What was weighed: Only the app itself: AES-256-GCM with a random key, no curve at all. Someone else too: a public key is needed. NIST IR 8547 (October 2026, tables 4-6, read at the source): every elliptic curve, P-256 and P-384 alike, is deprecated after 2030 and disallowed after 2035; ML-KEM-768 is NIST's default for key establishment, and a hybrid with a curve is allowed; AES-256 has no end date. .NET 10 has `MLKem`, but on Linux it needs OpenSSL 3.5 (this container has 3.0.2).

## 2026-12-30 — my own reading of 2b as built (13d8322db), to lay beside the codeanalyzer's

- `IsKept` and the local `held` are banned words, and `held` in plang's `Encode` is four questions in one condition that the signatures should answer themselves.
- Whether something was sent is asked in two ways: `Arrival.Sent`, and `arrival.View == Out` in `Check`.
- The most that may stand on the data is asked in two places: `IsFull` in `sign`, and the length in `Identity.Signed`.
- `Identity.Signed` works out a digest only for what it throws when a secret is inside, so the data is hashed for nothing on every send over others'.
- 1000, the json writer's levels, stands in `signature.list.Depth` and in the json writer.
- `Identity.Signed` is long, with a function handed in that decides what it lies over: do `Sign` and `Send` each have a part that is theirs?
- From security's v24 (PASS), for the coder's one list: the nonce is remembered with its signer (`nonce:{key}:{nonce}`), so nobody can use up another's by signing with it first.
- Security's B2 (a friend's data through the store loses its writer) isn't what I read: a test decides, by plang-test-designer. B4 (a default contract `C0` is gone) isn't so: only a comment ever said it.
