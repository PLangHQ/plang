# Encryption stage 3, the friend's layer (security v12)

Read: decision 34 and rules 2, 3, 4, 8, 9, 21 to 28, 33 in `plan/start.md`; in the code `signature/this.cs` (`Check`, `Window`, the nonce), `Opened` and `Decrypt` as built for the own part, stage 1's key. Nothing built, nothing run. Pattern: **a value that arrives is named by its receiver**; **one door**; **saved data maps by a view and its tags**.

Verdict: **pass**. No critical or high. The fields are right as they are. What I would have otherwise is below, in the order you asked, then the conditions.

## 1. The fields `v, type, part, identity, ciphertext, nonce, value`

- **None missing, none too many.** `part` as the pair's own kind is right (a later draft is another part with its own set). `identity` is worth its place: it lets the opener refuse a layer another one sent in **before any secret is used** (rule 25), and binds the writer into the closed bytes. `nonce` is not needed for security (the key is single use, a new X-Wing secret for each value) and costs 32 characters; keep it, so both parts have the same shape and an algorithm that wants a nonce has one.
- **Written exactly, before saving** (a change is `v: 2`, and a v1 file must open for ever, so the reader keeps v1): `identity` is base64url of exactly 32 bytes (an Ed25519 key), `ciphertext` exactly 1,120 bytes, `nonce` the algorithm's length, `type` the same cap as the own part, **checked before anything is decoded or any pair is opened**. The set for `xwing-11` has no `key`, no `salt`; a layer with the own part's fields and `part: xwing-11` is malformed, as any other mix.
- **The bound bytes** (the same `bound` builder, each field after its length): `plang encryption 1`, type, part, identity (the 32 bytes), ciphertext (the 1,120), nonce. Not the base64 text, so two spellings of one value are one.
- **The hash of the public half** is SHA-256 of its 1,216 **raw bytes**, never of the text (the key row's `PublicKey` is normalised text; a contract made from a text would break the day a spelling moves).

## 2. The value's key

HKDF-SHA256 of X-Wing's 32-byte secret, no salt, info = `bound`-style fields (`plang encryption key 1`, type, part, the 32 bytes of the hash). Fine: the secret is uniform and new for every value, so a salt adds nothing; X-Wing's own combiner already binds the ciphertext and the X25519 half into it, and the hash binds the whole half. The info must be the length-prefixed form, not text joined with a separator. Own part and friend part can't share a key: their `part` and their info differ.

## 3. A check value for this part

**Not needed for security, and I would still add one: it is the only thing that can't be added later without a v2.**
- Security: a check value matters where somebody who knows two keys makes bytes that open under both (the own part: no one knows it; a friend's part: the writer knows the secret for the pair they closed to, and decapsulating their ciphertext with another pair gives a secret nobody but that pair's owner has). And what is inside is signed for one public half (rule 3), so a tag that fitted a wrong pair would still fail the contract. No commitment problem.
- Cost, which is the real reason: X-Wing never fails on a wrong pair (implicit rejection gives another secret), so **every wrong pair costs a decapsulation and then an AEAD pass over the whole value**. A message that fits none costs pairs-in-use plus archived, times the size. With a 16-byte `check` (HKDF-Expand of the same secret, other info, written in the layer and checked before the AEAD), a wrong pair costs the decapsulation alone. It is derived from a secret the sender holds anyway, and it is bound with the rest.
- If you don't take it: cap the pairs tried (in use first, then at most 8 archived), one open at a time per message, and a semaphore on the opens in flight.
- A recipient hint (the first bytes of the hash in the clear) would end the trying altogether, but it is a pseudonym for the recipient for anybody who has seen the public half: the thing rule 2 left out. Not taken; revisit with a real lock, where each try is also a lock open (a prompt, an Argon2).

## 4. Rule 8 changed: the inner signature with neither window nor nonce

Where it opens **by itself** nothing is lost: the outer signature has the window and the nonce, it is by the same writer (rule 25: outer = the layer's `identity` = the inner signer), and a third party who sends the layer in under their own outer signature never reaches a secret. The nonce is remembered only in the cache, so a restart forgets it for the outer as it forgot it for the inner: no difference.

What is let through that rule 8 stopped, **all on the explicit `decrypt`** (the layer in a file, in a `data`, or caught and sent in by a third party, none of which opens by itself):
1. **A stale replay.** A third party T who caught Alice's message sends it again, weeks later, and Bob's goal says `decrypt %msg%`. The inner is genuine, the contract is Bob's, it has no end: it opens, and `%msg!signature.identity%` says Alice. Under rule 8 the 5-minute window refused anything older.
2. **A repeat.** The second arrival of the same layer opens again; before, the nonce was spent.
3. **The deliverer is lost.** After the open `Signature` is the inner one, so a goal can't tell Alice delivered it from T having delivered it. (When it arrived under a signature, that is the one the open replaces.)
This is the price of "a friend's file decrypts in every run", and it is the right trade for a stored value; it must be said so, and a developer needs two handles:
- the writer can end it: `encrypt … expires` is the inner signature's own end, and the check already refuses a past one;
- the answer says who delivered: `%msg!encryption%` (module-owned, not the locked core) carries the arrival signature's public key as `Delivery`, empty when it came from a file or the store, so `if %msg!encryption.delivery% is not %msg!signature.identity%` can be asked.
Docs: an encrypted value for a friend is believed to be "written by Alice at some time", never "sent by Alice now"; a goal that acts on one carries its own freshness (a date or a number in what is inside), as with any signed document at rest. I rate this **medium by design, not blocking**: nothing opens by itself by it, and the opener is a step the developer wrote.

## 5. The kept inner signature, sent on (the one to fix in the plan)

The opened value keeps Alice's inner signature, which covers the plaintext in the form a message is written in. A write of a Data that holds a signature goes out **under that signature** (rule 33, "as it came"). So if Bob's goal sends `%msg%` on (an http body, a file, a url's content), the receiver Carol reads **Alice's genuine signature over Alice's plaintext**: it holds, within the 5 minutes of its `created` for a message, and for ever in a file (no end). Its contract says "for Bob", but a receiver that doesn't ask contracts, which is every receiver today, takes it as Alice writing to Carol. That is the surprise forwarding of sign-then-encrypt. Bob already knows the plaintext; what he gains is a transferable proof that Alice said it, made out of what Alice meant for Bob alone, and a way to make Carol's app believe Alice sent it.
Fix, one rule: **a signature that came from inside an encrypted layer can be asked (`!signature.identity`, `.created`, `.contracts`) and is never the signature a Data is written under**; a write signs again as the app (decision 30's mechanism, the write knows the signature is of another form). Then Carol sees Bob. `encrypt` of an opened value for Carol is already signed by Bob (rule 24). Add a test to the rule 29 walk: the opened value of a friend's message, written to a file, a stream and an http body, never carries Alice's signature.
It is of no use to a stranger who only caught the layer: the plaintext is inside it, and the inner signature is inside the closed bytes.

## 6. A message that fits none, what it costs

The checks before any secret is used (cheap, and the same for any message): outer signature valid, fresh and unreplayed; `identity` equal to the outer signer and not the app's own; lengths; the cap. **Any stranger passes all of those with a key of their own**, so what follows is open to anybody:
- with the pairs the app has (in use, archived), each try is the lock's open of that pair's secret, a decapsulation (about a tenth of a millisecond), an HKDF, and an AEAD pass over the value. With lock `none` that is small. With a real lock each try is a lock open: a prompt for a password lock, a hardware or KDF call: a stranger's message becomes a prompt storm. Say so in `ILock`: an open that waits on a person is never made for a message nobody asked to open; stage 4 must decide whether a pair stays open for the run (the secret then lives in memory; wiped at the end of the run, not each time), and I'd leave it to the lock.
- the size: the cap is `%!crypto.setting.max%`, 100 MiB by default (v10 S-d): times the pairs tried. For a value from outside the cap should be the smaller of that and what the channel takes, and 16 MiB as a default.
- mitigations in the order of value: (a) `check` (section 3); (b) a cap on pairs tried; (c) a semaphore on the opens in flight; (d) the setting's list of senders it opens for by itself (`trust`-like, off at first), so a stranger's message stays closed without any pair opened. (d) is the one that ends it; it is the app's choice and, as rule 25 says of a stranger today, a signed message from a stranger is read and left closed.

## Conditions

- **F-C1** the plaintext of a friend's value is read in the **Out** view, never the store's (as it arrived from another app: names dropped, a record of a key or an identity gives its public half alone). In the store's view a friend could write a record of an `encryption.key` with its secrets, or an identity with a name, and have it read as the app's own. The inner is checked with `signature.Check(context)` (hash, signer, its own end), the signer equals the layer's `identity`, and the contract holds the hash of the pair that opened: **exactly one** reserved contract, equal to it; none, or one for another pair, is `DecryptFailed`.
- **F-C2** section 5: the inner signature is never written under.
- **F-C3** section 4: the `Delivery` fact, the writer's `expires`, the docs sentence.
- **F-C4** the order of checks (section 6) and a cap on pairs tried; `check` or not, as you choose.
- **F-C5** `sign`'s `Contracts` from a program refuse the reserved word, or a goal can sign "for" any key it likes with the app's own signature. (Harmless to Bob, who also compares the signer, but a goal should not forge what only `encrypt` writes.)
- **F-C6** the friend's payload is written in the Send view: a secret inside stops the step (rule 15), never `****` signed as if it were the value.

## Afterword (the architect's message, 2026-12-30)

Taken: `check`, exact lengths, raw bytes, the order, F-C1, F-C2 (met by holding no signature on the opened value), F-C5, F-C6, the docs sentence. Changed: `identity` capped, not exact (a signer can be another's code): fine if the cap is small (128), it is base64url, and it is held to the outer signer's key before any secret. Not taken, read, none above low:
- **No `Delivery` fact.** The encrypted value still holds the signature it arrived with, so `%msg!signature.identity%` asks the deliverer of the value before the open (rule 23 keeps `%msg%` as it was after `decrypt`), and the opened answer's writer is the layer's `identity`, held equal to the inner signer at the open. Nothing is lost. Low.
- **No cap on pairs, no semaphore.** With `check` a message that fits none costs one lock open and one decapsulation for each key the app has made. With lock `none` that is small even for hundreds of archived keys. A latent ratchet, not a finding today: it becomes medium at the first lock whose open waits on a person or costs a KDF, so stage 4 (the real lock) must either keep opened pairs for the run or open only for senders the app lists, and `ILock`'s summary should say now that an open for an unasked message never waits on a person.

## Afterword 2 (decision 35)

- **Friend's key with no signature at `encrypt`:** right, an address book in a dict, a file or a database has none; whose key it is is asked when it arrives (decision 17). Low, as long as that question really runs at every door a key arrives by; E3 stays Ingi's.
- **No `expires` for the writer:** the replay on the explicit `decrypt` (v12 section 4) is the same medium-by-design it was, no worse, but the writer no longer has a handle and the reader's one is weaker: `!signature.created` on the encrypted value is its *delivery's* (a third party who sends the layer in has their own), so the age of what Alice wrote isn't askable. One fact closes it: `%msg!encryption.written%`, the inner signature's `created`, which `Decrypt` has checked already and then drops with the signature. Module-owned, nothing locked.
- **A name in the closed bytes, dropped by `Decrypt`:** right, and the Out-view read of F-C1 would drop it as well.
- **Size after the outer check, a lock open before `check`:** the first costs nothing extra (the outer hash reads the body anyway, and the channel's own cap holds first); the second can't be otherwise, since `check` comes from the secret and the secret from the lock. Low today, the ratchet of afterword 1 for a real lock.
