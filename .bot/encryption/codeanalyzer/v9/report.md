# v9: signature layers, `encryption-shape` 13d8322db against 879035cbe — FAIL

Read whole: `type/item/signature/this.cs`, `list/this.cs`, `contract/this.cs`, `data/schema/signature.cs`, `module/identity/type/identity.cs`, `type/item/wire/kind/plang/this.cs`, `data/this.Transport.cs`. The other touched files under `PLang/` by their diff, not whole.

Commits after 13d8322db (builder, tester, test-designer) change nothing under `PLang/`; their new tests were not run here.

## Blocking

### 1. Pattern 12 (one question, one answer, on the element): a `sign` step on the app's own file that another sent in makes it open as the app's own

`module/identity/type/identity.cs:101-104` (the guard), `:140` and `:149` (where signing goes past it), `module/signing/sign.cs:30`.

Run (probe, deleted): the app saves an encrypted `order.plang`. Eve gets the bytes and sends them in under her own signature. It stays closed, rightly. The goal then does `sign %got%` and `save %signed% to 'again.plang'`. At the next run the file **opens by itself**.

Why: the value holds the app's signature with Eve as `!sender`. `sign` replaces the app's own on top (`Without`), so the new signature lies over the data alone. The mark of an arrived closed value stays, since `:149` clears nothing when a signature is there. At the save, `Send` asks for the guard, but `signatures.Under(sender)` finds that Eve's signature no longer lies over the top and answers `this`: Eve is dropped without a word. The file holds the app's signatures only, so `Secret.Opens` says yes.

The same through `encrypt %got%`, `decrypt`, `save` (run: opens). `Data.Encrypt` signs through the same `Signed`, and the sender is not carried inside.

This is what decision 56 rules out ("a file stolen from the app, sent in by Eve and saved by a goal, would open as the app's own"). The test for it has no step between the read and the save. It is new on this branch: the parent cleared the signature before every signing (`identity.cs:108` at 879035cbe), which made the value a plain value.

A saved run has the same shape (`resume` asks every signer and the sender, both the app after a `sign` and a save): by reading, not run.

**Root:** the guard is `Send`'s, and two other doors sign (`sign`, `encrypt`).

**Fix, tried and reverted:** in `Signed`, before `over` is asked, a guarded value from another sender keeps that sender's signature as one of those under:

```csharp
if (over != null && settled.Signature is { Sender: { } from } all && !from.Identity.Equals(this) && guarded)
    settled.Signature = all.Under(from).From(from);
```

With it all three probes stay closed; signing 208 and identity 127 pass, and encrypting passes but for my two `sign` probes, whose helper asserts a read. `guarded` is the line `Send` has; with both in `Signed`, `Send`'s own can go if the coder finds it redundant (not tried).

### 2. Pattern 12: the sender check of `Secret.Opens` is held by no test

`module/crypto/type/encryption/Secret.cs:72`, `.Append(sender)`.

Mutation: without it, the whole encrypting suite stays green. It is load-bearing: Eve's wrapping of the app's file, written where the app reads files, then **opens** (run). Test to add: that file, read, stays closed. The coder's or the test designer's.

### 3. Bench: a root request is 16 to 21 KB more, and no decision says why

Band ±3 KB. Blocking until it is told by its parts in the decisions, or goes. Not attributed by me.

One sitting, this machine, parent and tip alternately, load 14 to 30 (bytes only; times are not comparable):

| | parent 879035cbe | tip 13d8322db |
|---|---|---|
| root app birth, KB | 2091, 2098 | 2110, 2112 (inside ±25) |
| sub app birth, KB | 35, 35 | 35, 35 |
| root request, KB | 3190, 3185 | 3206, 3206 |
| sub request, KB | 172, 174 | 174, 172 |

## Not blocking

4. **Pattern 12: the 256 is asked three ways.** `IsFull` (`>= Max`) in `sign.cs:31`, `All.Length > Max` in `identity.cs:142`, `layers.Count > Max` in `data/schema/signature.cs`. One member on the list, asked with what is to be added.
5. **The names that came after the shape.**
   - `IsKept` (`signature/this.cs:81`): reads as "is it kept", means "it came off a store row and is over the row as the store writes it". The same file uses "kept" for a signature that is a value. A word for the store says it: `IsStored`.
   - `Arrival.Signed` (`:357`): reads as a yes/no and is a `View`, the one what it lies over was signed in. The name should say view.
   - `From(sender)` (`list/this.cs:33`): `From` is the factory word here (`data.@this<T>.From`). This answers these signatures with a sender.
   - `Under(sender)` (`list/this.cs:71`): `signature.Under` is the one beneath; `list.Under(x)` is these beneath x, the other direction on the neighbouring type. It also answers `this`, keeping the old sender, when it can't, which is half of finding 1.
   - `TooDeep` (`list/this.cs:66`): reads as a yes/no and is the error. Its words, "nothing was signed", also answer a send.
   - Root of the three list members: the sender is carried inside the list of signers, "none of them", so every member that makes a list must remember to carry it.
6. **One number in two files.** `list/this.cs:60` puts `1000 + n - 1` in the json writer's options, and `json/writer.cs:85` subtracts 1000 to get `n` back. A named constant at least.

## Mutations (all reverted)

| Mutation | Red |
|---|---|
| 57: the nonces under the top are presented too | 3 (`TheSameSignedOfferWithAnEnd_PostedTwice_ArrivesTwice`, `SavedTwiceByWhoGotIt_BothFilesRead`, `WhatTheAppClosed_SentBackAndSaved_StaysClosed`) |
| 57: the bottom one's nonce is presented in place of the top's | the same 3 |
| the order: the nonce before the hashes | 5 (4 encrypting, `ATamperedSignature_DoesNotBurnTheNonce...`) |
| `Send` without its guard | 3 |
| `Secret.Opens` without the sender | **0** (finding 2) |

Decision 57 and the order of the check are held.

## Verdict: FAIL

Coder next: findings 1 and 2, and 3 told by its parts.
