# v10: the fixes to v9, `encryption-shape` e26a81587 — FAIL

The whole production diff since 13d8322db read (8 files).

## Blocking

### 1. Pattern 12: the app's own file, closed again by another, opens and is saved as the app's own — with no step at all

`data/this.Transport.cs:86` and `type/item/wire/kind/plang/this.cs:151` (the list made after an open), `module/identity/type/identity.cs:136-139` (the guard), `type/item/signature/list/this.cs:34` (`Outermost`).

Run (probe, deleted):

1. The app saves an encrypted `order.plang`. Eve gets the file.
2. Eve's app reads it (it stays closed there) and does `encrypt` of it for the app's public half. Eve sends that.
3. The app reads the message. It opens by itself, rightly for a friend's, to the old closed value. The value holds the app's old signature, and Eve is `!sender`.
4. `save %got%` to a `.plang` file. At the next run that file **opens by itself**.

A `sign` step in between changes nothing: opens.

Why: after an open, the list is `(the signatures inside, the outer sender)`, and Eve's signature does not lie over them. So `Outermost` is the app's old one, the guard makes `Signatures(Outermost, Eve)` with Eve in nothing, and `Send` signs over the app's own only. The guard keeps a sender only where the sender's signature is over what it keeps.

The same with a `decrypt` step, where no sender is on the value at all, so a guard on senders cannot see it: Eve sends `{"form": <her wrapping>}`, the goal does `decrypt %got.form%` (her key or her password), saves what it got, and that file opens too (run, both `friend` and `password`). One `decrypt` took off Eve's layer, so the goal holds a value it believes closed.

Inside a list or a dict (`[%got%]`, `{"form": %got%}`) it stays closed (run).

The sign, encrypt and send ways of v9 are closed by the move into `Signed`. This one was there at 13d8322db too, by reading (`Under(sender)` answered `this`); I missed it in v9.

**Direction, not tried:** rule 8 says what a friend or a password closed is from outside. An encrypted value that comes out of such a wrapper is then a value, never the arrived layer: its mark goes where it is opened, unless the wrapper was the app's own part. That needs no sender. The signature it came out with is over the layer form, so what happens to that signature is part of the design. Both probes belong in the tests.

## Not blocking

2. **Pattern 12, the reader's `none`** (`data/schema/signature.cs:29`, `:62`): an empty list made for every signature read, to ask a question about a number. A static `Refusal(int count)` on the list type answers all three askers and makes nothing.
3. **Names.** `Refusal`, `Outermost`, `HasCrossed` say what they are. `IsStored` (came off a store row) and `list.Stored(data, view)` (which signature plang keeps it under) use one word for two questions, and `Stored` reads as a yes/no while it answers a signature. `Arrival.Over` answers a `View`, `signature.Over(data)` a signature.

## Held

| Mutation | Red |
|---|---|
| `Secret.Opens` without the sender | 1 (`EvesWrappingOfTheAppsFile_PutWhereTheAppReadsFiles_StaysClosed`), v9's finding 2 |
| `Signed` without the secret check | 1 (`ASecretInAnothersMessage_WrittenToAPlangChannel_StopsTheWrite...`) |

Without edits: encrypting 433 (with my probes), signing 209, identity 127, none red. No bench: the two new types are taken as the reason for v9's finding 3.

## Verdict: FAIL

Coder next: finding 1.
