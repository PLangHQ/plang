# Trace 8: the two signatures of an encrypted value (decisions 48, 49 and 50)

By reading, on `encryption-shape` at 8bcffead3. **Nothing here was run, and nothing is built.**

- `%message!signature%`: the one inside the encryption, next to the data (who wrote it)
- `%message!encryption!signature%`: the one over the encryption (who sent it)

## To be ruled

| | What | What I suggest |
|---|---|---|
| A | How the write tells that a signature came from inside | By its contract, the reserved `plang encryption …`. No new member on anything locked. The word is refused on whatever arrives (below), so only what this app opened holds it |
| B | The own part's signature has no such contract today | New ones assert `plang encryption for itself`. One made before (the kept files) opens as now, and its `!signature` stays empty |
| C | `permission.keep` would take a stranger's permission as the app's own | It refuses a signature from inside an encryption |
| D | `resume` of a snapshot that was encrypted: refused today, let through after this | It refuses a signature from inside, so nothing changes. Security's to say |
| E | `verify %message%` on an opened value would answer `ContractMismatch`; the test `AFriendsOpenedMessage_Verifies` wants it to pass | `verify` leaves the reserved contract out, only where the value holds `!encryption`'s mark. Security's to say |
| F | `%message!signature.expired%` is true five minutes after it was written, and `verify` then says `Expired` | Leave it so: a message that was never encrypted does the same |
| H | Decision 50 | One check in `Opened`, after everything else held. No new member |
| G | After a saved run | Both are written in the snapshot's row, in its view alone. The form is below |

## How the write tells

`Encode` (`wire/kind/plang/this.cs:41`) signs when `data.Signature == null`, else writes under the one it holds. Kept on an opened value, the one inside would go out: a friend's as theirs, the own part's in the store's form, which nobody else can read (`DataHashMismatch`).

- A friend's and a password's assert `plang encryption for …` / `… with password` already. `sign` refuses that word in a step's contracts (`signing/sign.cs`), so no step's signature has it, and one a step made is kept.
- So `Encode` signs anew when the signature it finds has a contract that begins with `encryption.Contract`. `identity.Sign` takes the old one off its copy first, so the variable keeps its own.
- **Anybody can sign with that word** (security v18, S1): `sign` refuses it in this app's own steps alone. A stranger's plain message with it, sent on or saved, would be signed anew as the app's. So `Decode` (`wire/kind/plang/this.cs`), which reads all that arrives, refuses a top signature that has it, with the error `sign` gives (`ContractReserved`). The three layers read what is inside past `Decode` (`Wire.ReadBuffered` in `XWing.cs:94`, `Argon2id.cs:123`, `Secret.cs:77`), so there it stands. To be tested: a signed Data inside a dict that arrives, which is no top one.
- `Data.Encrypt` is the one place where such a signature must be written. It stops going through `Encode` and writes the layer itself: `signature.Over(signed).Output(writer)`, both there today.
- **Why not the read it arrived by**: `_arrival` is private, so it takes a member on `signature`. And it doesn't tell enough: a friend's inner one and an ordinary message's both arrived in `Out` with no location.
- **Why not `!encryption`'s mark**: `decrypt`'s answer has none, and one a step signs after the opening still has it.

The kept own-part files have no contract inside and are never recorded again. `Secret.Open` therefore takes one with none, and takes its signature off, as `Decrypt` does today.

## Every place that asks for a signature

| Place | With one from inside | Change |
|---|---|---|
| `Encode` (file, http body, store row, stream) | goes out under it | A |
| the stream channel | takes off what a variable's Data holds; a Data given straight goes to `Encode` | none |
| `Data.Settle` | a signed Data answers itself, unrendered | none: what is inside was read before it was closed |
| `sign` | takes it off and signs | none |
| `encrypt` | takes it off, signs as the app | writes its layer itself |
| `save` of what came encrypted | goes through `encrypt` | none |
| `verify %message%` | finds it; its contract isn't among those asked for: `ContractMismatch`. Today `NoSignature` | E |
| `verify %message!encryption!signature%` | a signature kept as a value, over the closed form: checked as one | none |
| `on.cache`'s key (`this.Fingerprint.cs:122`) | adds who wrote it and its contracts | none: right, as for a plain message |
| the cache's row | the Data whole, a copy of it at each read | none |
| the snapshot's row | not written | G |
| an actor's own setting | signed by its own `Save`; a row without a signature is refused | none |
| `permission.keep` and the gate | see C | C |
| `snapshot.resume` | see D | D |
| a key given to `encrypt` | nothing asks who signed it | none |
| a change (`Data.Changed`) | drops it, and leaves `!encryption` | none |

**C.** `Keep` refuses a path with no signature, "never signed here by the keeper". Today an opened one has none, so it is refused. With one inside it would pass, and the store's write would then sign it anew **as this app**. Where the giver is this app's own identity, that makes a stranger's permission one the app gave. It has to be closed in the same commit.

**D.** `resume` asks whether one of the app's identities signed the snapshot. What the app encrypts it signs, wherever the value came from. A test for a stranger's snapshot, encrypted here and opened, belongs with it.

**E.** With no contracts asked for, `verify` passes only a signature that has none (`signature.Asserts`), and the one inside has the reserved one. It can't simply be left out everywhere: Bob's signed value for Anna, taken out by Anna and sent bare to Carol, would then verify at Carol's. With the refusal at `Decode` Carol's read fails already. The mark `!encryption` is set by this app's own opening alone and is on no bare value, so it tells the two apart a second time. `decrypt`'s answer has no mark, so there `verify` still answers `ContractMismatch`. If that should pass too, it needs another way.

**F.** `XWing.Open` and `Argon2id.Open` read with no location, so the signature inside counts as a message's, also when a file held it: `decrypt` on a year-old file opens it, and `!signature.expired` is true. To say otherwise the opening has to be told where the value was read. The own part is read in the store's view and has no window.

## Decision 50: opens whoever sent it, once

- `XWing.Opens` drops `Identity.Equals(signature.Identity)`. It asks that neither is the app itself: the sender as today (`IsOwn`), the writer by the app's list of identities (`list.Contains(Identity)`, as `resume` asks). Both before anything is decrypted.
- `XWing.Open` stays as it is, with `Check(context)`: who wrote it, the contract, the hash. `decrypt` goes through it, so it asks for neither time nor nonce, as today.
- The time and the nonce are asked in one place, `Opened` in `wire/kind/plang/this.cs`, after `Decrypt` has answered: `opened.Signature.Check(opened)`. Not null: `return read`, still encrypted, no error. `decrypt` never comes there.
- **The nonce last:** all else has held by then, and `Check(bearer)` itself presents the nonce after the time and the hash. So what doesn't open for another reason uses none up.
- `Check(bearer)` does present the nonce of the one inside: the signature's reader gives every signature its arrival, in the view it reads in (`data/schema/signature.cs`), and `XWing.Open` reads in `Out`.
- A goal that reads the same message twice finds it open both times: content is decoded once and kept (`content.Decoded`), and a variable holds the opened value.
- The own part needs no exception: its signature was read in the store's view, where `Check` asks for no nonce.
- **How long it is good** is said in one place already, `Arrival.Window`: the end its signer signed, else `%!signing.setting.expiry%`.
- Price: the hash of what was opened is worked out twice.
- It needs 48: without the signature kept, `Opened` has nothing to ask.
- After a saved run nothing is asked again: the row holds the opened value.

## Who vouches (security v18, S2)

What the app encrypts it signs, whatever it is: the one inside says that the app wrapped it, not that it wrote it. The places that ask who vouched:

| Place | With one from inside |
|---|---|
| `permission/code/Default.cs:74` (`Counts`), `:90` (`Keep`) | must refuse it (C) |
| `snapshot/resume.cs:53` | must refuse it (D) |
| `actor/setting/this.cs:366, 461` (a stored row, `IsOwn`) | can't meet one: a row is written signed anew, and one with the word is refused as it is read |
| `actor/setting/this.cs:255`, `this.Snapshot.cs:33` | a signature made on the line before |

Security suggests one rule for the gates: `signature.Asserts(null, context)`, so one with any contract vouches for nobody. That is there today, no new member. It also refuses a permission or a snapshot signed by a step with a contract of its own, which counts today. **To be ruled:** that, or the reserved word alone.

After a saved run `!signature` is a record and no proof: its hash was over another form. `resume` asks the snapshot's own.

## Where each is held

- **Inside:** on the opened Data, as any signature is. `encryption.Decrypt` stops taking it off. It has been checked by then. Copies, goals, dicts and the cache carry it already (`Take`).
- **Over it:** on the encrypted value itself, one member on the crypto module's own class. The signature's reader (`data/schema/signature.cs`) sets it where it sets the Data's, on a value that very read has just made. `Fact` on `encryption` answers `signature` with it. Closed and opened are one case, since the opened Data's mark is that same value.
- Before: a value made here and not yet saved has none, and says so.

On a closed value `%secret!signature%` stays the one over it, since the closed value is what it signs. So there both paths give the same one.

**Two layers.** When what is inside is closed itself, the opened Data holds a closed value and a signature. Written, it is signed anew, and `identity.Sign` drops the inner one's mark, so it goes as a value and doesn't open by itself. That is the hole of e31a9e182 in a new place, and gets a test.

## A saved run

The row holds `encryption` today (c3e4a786e). Two changes, in the snapshot's view alone:

- `encryption` is written as the layer it came in: `{"@schema":"signature", …, "value":{"@schema":"encryption", …}}`. Its reader gives back both. One with no signature over it is written as now.
- `signature` is new, for one from inside only: its layer with an empty Data in the place of the value, so the content isn't written twice. The reader sets it over the row's Data (`Over`). An ordinary signature stays out of the row, as today.

After a resume `!signature` answers as before. In a goal that is `identity` and `expired`: `created`, `expires` and `contracts` are not marked for plang today. `verify %message!signature%` does not hold: a secret is left out of a saved run, and the hash was over the other form.

## New names

| Name | Where | What |
|---|---|---|
| `encryption.Signature` | the crypto module's class, internal | the one it came under |
| `plang encryption for itself` | the own part's contract | written in new files |

No new member on anything locked. Behaviour changes inside locked files: `Encode`, `data/schema/signature.cs` (one line), the data reader and plang's writer (the snapshot's fields), `Data.Encrypt`.

## Tests

- both paths, for a message, the app's own file, a password, `decrypt`'s answer; after a change; after a saved run
- sent on to a stream, an http body, a file, a store row and a `.json`: the app's own, never the one inside
- signed by a step after the opening: the step's stays
- C and D, each with a stranger's
- a stranger's plain message with the reserved word: refused as it arrives, in a message, a file and a url
- the one inside has its arrival; two of the same at once: one opens
- the kept files still open; two layers
- Bob's value for Anna, taken out and sent bare to Carol: `verify` refuses it there
- decision 50: sent by a third; written by the app itself; past its end; the same one twice; one that doesn't open for another reason, then the same in order: it opens; `decrypt` on each

The test-designer has written most of the first four (`EncryptionTests.Signature.cs`). C, D, E's second half and 50 have none yet.
