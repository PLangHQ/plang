# plang.js: planning (nothing decided yet)

A talk with Ingi, started 2026-12-30. Nothing is built and no bot is started.

Ingi's words, through the orchestrator: "Yes I want to start to plan it, start a new branch on ph bot".

## Start from

| What | Where |
|---|---|
| what the server's plan knows about plang.js, with what Ingi has settled (20, 24, 26 to 28, 47 to 57, 62, 66, 67) | branch `webserver`, `.bot/webserver/architect/plan/js.md`, `start.md`, `../summary.md` |
| v0.1's client (about 6,200 lines) | `main`, `js/plang/` |
| how v0.1's browser side behaves | `main`, `Documentation/IdentityInTheBrowser.md`, `Documentation/patterns/{FirstPageLoad,PageLayout,PartialUpdate}.md` |

## The frame (the architect's, not confirmed)

plang.js is the far end of plang's `output` channel and of `%!user%`: it receives a Data and shows it, and it sends a Data, signed. It runs no goals.

## Found by reading (not run)

1. **A signature is checked by writing the Data again, never over the bytes that arrived.** `type/item/signature/this.cs` (`Covers`) → `data/this.Output.cs` (`Digest`) → `module/crypto/type/hash/digest/this.cs` (plang's writer over a `Utf8JsonWriter` with no options). So non-ASCII and `+ < > & '` are hashed escaped, and the signed metadata is rebuilt the same way (`this.Wire.cs`, `ToSigningBytes`; `created` formatted "O" again). A signer that isn't C# must write every byte as C# does. The browser would be the first one. It bears on `webserver` stage 3, which settles what a signed request is.
   - `ph-architect-webserver` read it too and agrees. It hits every request, not only odd text: `created` has `+00:00` (hashed `\u002B`), a base64 hash often has a `+`, an address has `&`.
   - Whatever the answer, it must hold: one rule for C# and browser signers; the signer's fields go the same way as the value; a Data's name stays unsigned; a signature that is kept and checked again (`Check(context)`) has no arrival bytes today, so the bytes are kept with it or that check needs its own answer (the hard part).
2. The signature names its hash kind, and `sha256` is there, so the browser needs no keccak.
3. The signature's algorithm name isn't looked at: `Covers` takes the one `ISigning`.

## To settle, one at a time

1. What the signature covers: the bytes as sent, or a re-write as today (locked core).
2. The key: P-256, Ed25519 or both.
3. What a write to an element is, on the wire.
4. What plang.js is made of, as OBP: the Data's type shows itself, in place of v0.1's kinds and action lists.
5. What the server may run in the browser (v0.1 calls any `window` function by name, `handlers/ExecuteHandler.ts`).
6. How an app gets the script.
7. What the browser shows by itself: errors, a lost connection, its languages.
8. The debug bar and the notes on the screen.
9. A v0.1 visitor's identity when a site moves.

## Decisions

| # | Decision | Ingi's words |
|---|---|---|
