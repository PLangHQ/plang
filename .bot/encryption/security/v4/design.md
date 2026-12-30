# security v4: encryption as a layer of the schema (read only, plan at c776e31c1 on `birth-cost`)

Only what changed since v3: decision 15 (encryption is a layer beside `signature`, a channel knows nothing), the new table "How it stands on the code", rules 9, 10, 19, 20. I did not re-read the signature layer's code in this part beyond what v1 and v2 read (`signature/this.cs`, `this.Wire.cs`); the table's code claims are the architect's, read by me against those two files only where marked. Nothing run.

**Verdict: PASS, on one condition that is not settled and that I'd fail the plan on if it went the other way: what arrives encrypted does not open by itself at the read.** With it, no critical or high open. The channel rules going away is right: D2 to D5 were about a channel that held keys, and one that moves bytes has none of it.

## The open question: does what arrives for the app's key open by itself at the read?

**No, for either part, and I'd write it as a rule.** It changes rules 8 and 19:

1. **Anybody with the public half can drive it.** The pair's public half is handed out on purpose. Opening at the read means anyone who holds it makes the app run an X-Wing decapsulation, an AEAD open, and **a decode of what they chose** (types, sizes, a nonce counted, a cache entry kept to the signature's end), on every arrival from any channel, with no step of the developer's asking. That is the pre-trust parse surface of every holder of the key, and the friends of friends who were given it. Opaque at the read keeps the surface at "a layer's header parsed and a size checked", and the decode where the developer wrote `decrypt` and expects one.
2. **Depth.** The closed bytes are plang's own format, which may hold another encryption layer, which may hold another. The sender can make every level open (he has the public half). A read that peels "until it hits `data`" (the June design) recurses on the sender's choice: a stack the sender sizes. One `decrypt` step opens one layer and has no such recursion; if a read ever peels, there is a depth cap (4) and a size cap over the whole.
3. **A stored encrypted file would silently become plain.** The plan says it itself: "a file read and saved again is saved open". `read 'a.plang', write to %x%` then `save %x% to 'backup.plang'` is a copy routine; with an opening read it writes the secret in the clear. That is the mirror of rule 16 ("nothing plain comes back as if it were encrypted"): **nothing encrypted becomes plain unless the developer's step says `decrypt`**. A value that arrived closed stays closed; shown, saved and sent as the layer it is.
4. **No secret use on arrival.** A reader that never touches a key can't be made an oracle for one (timing, an error that differs, a nonce burned by a message the app didn't mean to open).
5. The signature layer is peeled at the read because checking it uses **public** data only. Opening uses a secret; that is the line.

So: the reader makes an `encryption` value out of the layer (its header checked, its size capped, its kind looked up among the kinds loaded), and `decrypt` is the only door that opens. If Ingi wants the app's own part to open by itself, it is **only** for what is read from the app's own store or a file (the view that presents the same nonce on every read, `signature/this.cs:126-128`), never for what arrived over a channel, with the depth cap and with the value remembering it was closed so a save writes the layer again. The pair part and a password never open by themselves. I'd still choose none: two behaviours is the fork the plan's own smell list names.

## The rows I was told to look hardest at

**A value decrypted twice (opened once and kept, so the inner nonce is counted once).** Right for the nonce. Three things to add, one of which is a real hole:
- **Each `decrypt` proves its key again; only the decode is kept.** If the opened result is kept with no memory of the key, then `decrypt %secret% with password %p%` run a second time with a **wrong** password answers the kept plaintext: a vault app that asks the password each time is open to whoever calls it second in a long run (an app-level variable shared by requests). Keep the decoded result; on every `decrypt`, derive again (for a password) and check the **tag** against the closed bytes (one AEAD open, which is cheap once the key is derived), and only then hand back the kept value. That costs a derivation, not a second decode, and the nonce is still counted once. For the app's own part and the pair, the same: the key named is checked against the closed bytes.
- **`%secret%` after `decrypt` is still the layer.** The kept plaintext hangs on the value (as `content.Decoded` does on a file). Its writes (`save`, send, show, debug) write the closed layer and never the kept one, and no fact leaks the inner (`!type` narrows after a use today, own-names noted; for an encryption value it must say `encryption` before and after, rule 6). Test: decrypt, then save, show and `!type`.
- **Concurrent `decrypt`s share one open** (as `Decoded` does), one derivation, and a failure isn't kept as success.

**`encrypt` always signs a copy of its own, whoever signed the value before.** Right, and the safe direction: an order Anna signed would otherwise reach the friend under her signature, which says nothing of who it is for (E2), and a re-closed value could be passed on as hers. Things to write:
- **The original signature doesn't travel.** The copy carries the app's signature and Anna's is gone; a receiver can't check Anna's word. Docs: to keep Anna's signature, close a value that **holds** her signed value (nest it), as one forwards a signed letter in an envelope. That is the developer's choice, never done for them.
- **The copy, not the variable:** `Identity.Sign` sets the signature on the Data it settles (`identity.cs:124-141`), "the step's own Data when Settle answers it unchanged". For `encrypt` the copy must be a real copy, or `%order%` itself gains a signature, and a second `encrypt` for another friend would find one already there (the very bug the row names). Test: two `encrypt`s for two friends of one `%order%` carry two audiences, and `%order!signature%` is what it was.
- **An end on a message.** A signature with no end that arrives as a message (the Out view) is refused ("a message whose signer named no end and that has no window", `signature/this.cs:121`). So `encrypt` for a friend must **set an end** on the inner signature (a setting, a default of hours), or the friend's `decrypt` refuses every message; and the replay cache holds the nonce until that end, which is also what bounds it. A file for oneself needs none.

## The other changes

- **Rule 19 (one way in, `Decode`, meets the layer):** good, and it means every reader path (a file, http, a db row, a channel) can now meet the layer, so the layer's header is parsed strictly. **Add to rule 1:** an unknown field in the layer is refused, a duplicated key is refused (two readers differ on first-wins and last-wins, and a field outside the bound bytes is a field an attacker can add), and a `name`, `properties` or `signature` slot on the layer is refused (rule 6). Test: a field added, a key repeated, a field moved.
- **The reader is a core addition** (`data/schema/`, beside `signature`'s): the plan says it is for Ingi's yes; it adds no member others call. The reader holds no key and does no math (above).
- **`type` is from outside:** the algorithm name in a layer is looked up only among the kinds loaded; one not loaded is said plainly and nothing falls back (rule 16, rule 13).
- **Rule 20 (outer signature):** fine. Note what it shows: the sender's identity, in the clear, to whoever sees the traffic; the audience hash stays inside the closed bytes. Say so in the docs; it's the same as any signed message.
- **Rule 9, a password's value "is signed by whoever wrote it, for nobody in particular, and is believed no more than anything from outside":** good (my v3 item 3).
- **Rule 10, passwords worked out at once is capped:** good (my v3 item 4).
- **A property that holds an encryption value, a dict, a list:** the three rows read as I'd expect; add the same-value-in-two-places case: a dict holding one encrypted value twice opens it once (the nonce rule) and each `decrypt` still proves its key.
- **Stage 3 "through a file and over a channel":** the channel half is now only bytes in and out; the tests are the layer's.

## Correction (2026-12-30, the architect's, checked in code)

I wrote that a message signature with no end is refused. It isn't: it gets the signing setting's window, 5 minutes (`module/signing/setting/this.cs:22`, `Expiry`), and is `LiveSignatureNeedsWindow` only when a setting holds none (`:26-29`). So "always set an end" is not needed; a friend's `decrypt` works for the window and is `Expired` after. Judging the inner signature as of when and where the encrypted value arrived (stage 3) changes nothing in the saved shape; condition: the arrival time is the app's own clock, kept in memory on the value and never written into the layer.

**Found while checking, the signing layer's (not this branch's):** the window's end is `Created + window` (`signature/this.cs:61-62`), and `Late` only tests `end < now` (`:90-93`). `Created` is the signer's own claim and nothing tests it against now, so a signer that names no end and writes `created` in 2099 has a signature good until 2099 and a nonce kept that long (`:129-130`). Judging as of arrival fixes it for an encrypted value; for every other message, refuse a `created` later than now plus a small skew. Rated **low** (the architect's, agreed): a signer may name an end in 2099 openly today, so a future `created` gives them nothing more. My further suggestion, to take the end from the arrival time, is withdrawn: a recorded message sent again after its nonce is forgotten would then always be in time.

## Left

1. Settle "no opening at the read" (above): a rule, with the exception only as stated. If the pair part or a password opens at the read, **this is a fail** (high, an unauthenticated, attacker-sized decode and recursion on every arrival).
2. `decrypt` re-proves the key each time; the kept decode is not tied to the first key.
3. The closed layer is what a value writes, shows and answers facts as, after `decrypt` too.
4. `encrypt` signs a real copy, sets an end for a friend, and the docs say the original signature doesn't travel.
5. The layer's header is strict: no unknown, duplicate or `name`/`properties`/`signature` field.
6. A depth cap and a size cap over the whole if a read ever peels.
7. E3 stays Ingi's and blocks stage 3.
