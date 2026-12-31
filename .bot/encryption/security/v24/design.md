# Security v24 — 2b as built, encryption-shape 13d8322db vs 879035cbe (decisions 51-57). Read, and EncryptionTests run (403 pass, 0 fail; build 359 s).

Verdict: PASS. Nothing critical or high. Points by weight:

B1 (low-medium, older, now more worth doing) The nonce key is `nonce:{Nonce}` (`signature/this.cs` Once), the same for every signer and the nonce is a text the signer chooses. Anyone who sees a message in flight can sign their own with that nonce and send it first, and the real one is `NonceReplay`. Needs the message in flight, where dropping it is as easy, so it is no new power, but scope the row by the signer: `nonce:{identity key}:{nonce}`. Test: two signers, one nonce, both arrive.
B2 (docs) A signature read off a row of plang's own store goes no further than the row (`IsKept`, `identity.cs` Signed: if the first doesn't cover the data in the form it crosses in, the whole list is dropped and the app signs). So a friend's data saved in the store and sent out in another form goes out under the app's word, not the friend's. Right (the friend's can't cover the new form), and the docs must say it: data that passes through the store comes out as the app's own.
B3 (test) `Wire.Over` probes the leading layers before the read and a malformed one throws inside `ReadBuffered`; Decode catches `JsonException` (lines 76 and 118), so it is a clean refusal. Pin it: a truncated 256-layer message, and 257 (`SignatureTooDeep`, no hash done).
B4 (note) `sign` no longer defaults its contract to ["C0"] (`sign.cs`, `Contract`): a step that relied on it asserts nothing now, and `verify` with none asked passes it. Fine, a change to say.
B5 (note) `verify` with none asked passes a reserved contract only when it names one of the app's own keys, in use or archived, exactly (`IsFor`, ordinal sequence-equal): as asked. A password layer's word fails closed.
Holds, each read in the code:
- Reader: layers read in a loop, count before any hash (`SignatureTooDeep`), a second `value` in one layer refused; JSON depth raised only by the leading layers it counted.
- Check order: all ends, all hashes from the data outwards, the top's math, then its nonce, then the others' math; only the top's nonce counts, only for an Out arrival; an under layer has no window (`Asked`: `!_top` gives none).
- Opening: `XWing.Opens` neither the sender nor the layer's writer one of the app's, in use or archived; `Secret.Opens` not sent, and the sender and every signer own or trusted and asserting none; `Open` takes the top signature, its contract exactly the key's, the writer the layer names, and for own keys `IsOwn`. `Opened` checks `Due` of the inner chain only for what was sent.
- `resume`: the first asserts nothing, and every signer and the sender are the app's. `Counts` and `Keep` ask the first, assert none. A setting's row asks the first, assert none, own.
- Send: the app's goes over the data's signers, the sender's is dropped, kept under only for a closed value or a snapshot (the rule), and the app's own sent-back is replaced; `SecretInside` stops a write whose signature was made over stars.
- `!sender` is never answered by a property and can't be set (`VariableNotWritable`).
- `sign` on the data takes off the identity's own top run, `Without`, and the chain of 256 is refused with `SignatureTooDeep` on a sign too.
Not done: no probe file; the paths above were read, and the suite that pins them passes.
