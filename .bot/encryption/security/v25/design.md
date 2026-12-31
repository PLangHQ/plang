# encryption v25 — decision 56 as built (13d8322db..e26a81587), read only

Verdict: PASS, no critical/high open.

## Q1: a way left, by any step but decrypt, to make Eve's closed value or snapshot the app's own?
Read: `Identity.Signed` (136-139), `Send`, `Secret.Opens`, `Encode` `Stored`, `Snapshot()`, `resume.Refusal`.
- Sign/Send/Encrypt all pass `over`, so a non-own sender is kept under every new signature for a closed value (`Encryption` is the item) and a snapshot (`Type.View`). Chain after a save: Eve's, then the app's over it. Read back, `Opens` asks every signature in `All` plus the sender: Eve's fails. Same for `resume` (every signer and sender must be the app's).
- `Snapshot()` signs with `over` null, but the wire it signs is born from the app's own state: no sender to keep.
- `Stored` writes Eve's own bytes as they came (held), never under the app's: still Eve's.
- Line 144 (a store row's first signature dropped when it is not over the crossing form) needs an `IsStored` signature that is Eve's; an arrival from Eve is checked over the Out form, so that is Out-covering and is not dropped.
- Unclosed by reading (ask for a test, low): a Data whose value is the `Encryption` item but whose `Encryption` field is null (`SetValue(closedItem)` clears it, drops the signature). The guard at 137 needs both. If any step can make that from Eve's closed value (a value taken out of it into a new binding), the app's encode signs it as its own and it opens next run. Pin: take Eve's closed own value's `Value()` into a new Data, save, read next run: must stay closed.
- Replay of the app's own sent closed value by Eve inside the window: opens nothing new (the plaintext is the app's own, as it closed it). Same as before, by design.

## Q2: `Arrival.Sent` is now `HasCrossed` and not from a file
A closed value cannot get in through the snapshot view: it is read only from the app's own saved run, whose signature and sender must be the app's (`resume`), and a closed value inside has no layer of its own (nested is read as a value). A file read is `Out` view with no window, so not sent, and still needs every signer and the sender trusted. Eve's file has Eve's. So nothing opens that did not.
Nonce now `nonce:{signer}:{nonce}` (my B1): good.

Nit: pin the first case in a test as above.
