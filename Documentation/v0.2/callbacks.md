# Callbacks

A callback is a run handed to someone else to go on with later: an answer to an ask over a connection that isn't kept, a
retry after an error. **Callbacks are later.** They're not built on this branch, and nothing below describes their
shape.

What exists today:

- **`start %callback%`** (`PLang/app/module/callback/start.cs`): a Data that carries a snapshot (its `Snapshot` slot)
  is resumed through that snapshot (`snapshot.Resume`). A Data with none answers `NoSnapshot`.
- **An error's throw-time snapshot** (`%!error.callback%`, `PLang/app/error/this.cs`): its first read takes
  `app.Snapshot(error, context)`, the asker's variables and call stack as they stood at the throw (the live stack has
  unwound past the failing action by the time a handler runs). An error that holds no run (it wasn't raised inside one,
  or it came back from a stored state) has no callback: `NoCallback` (400).
- **A message channel's ask** carries a snapshot of the run (`channel/type/message/this.cs`), so the channel can go on
  once the user replies.

A snapshot, how it's stored and how a run resumes from it: `snapshots.md`.

## Signing on the wire

This part isn't about callbacks: it's how any Data is signed on the wire.

### Sign-if-missing — the plang format does it

The `application/plang` format signs, in its encode (`type/item/wire/kind/plang/this.cs`, `Encode`):

- A Data with no signature is signed as it is sent, with the identity of the app that sends it. What is signed is a copy, so the Data itself stays unsigned and each send gets its own nonce.
- A Data that already holds a signature goes out with it. One changed after signing has lost it, and is signed like any other unsigned Data.
- One that can't be signed is not sent: the encode answers the signing's error.
- A stream channel writing a variable's value (`write out %order%`) sends it under the writer's signature: the signature the variable's Data holds is left off the copy that leaves (`channel/type/stream/this.cs`, `Write`).

One signature covers the whole payload. A Data nested inside another gets no signature of its own, and one it holds in memory is not written: a forwarded value does not carry its old signer across. What is hashed is the Data as the view writes it (type, value, properties), without its name and without a signature (`data/this.Output.cs`), so a change to the value, its type or its properties fails the read.

### A signed value that arrives

A replay is the same wire arriving twice. The read that brings a signed value in off a transport births its signature
layer, and that read is one **arrival**. The layer belongs to the arrival, so the nonce is presented once for it, by
whatever verifies it first (`signature.Present`):

1. The hash and the signature are checked first. A tampered wire fails there and presents nothing, so it does not burn
   the nonce: the genuine wire still arrives after it.
2. The nonce is presented last, with one atomic add-if-absent (`nonce:<nonce>` in the cache, kept until the signature
   expires). A concurrent verify of the same arrival awaits that one answer; it is not a second presentation.

What follows from that:

- **The value the read produced verifies, and names its signer (`%x!signature.identity%`), as many times as it is read,
  its copies too.** Every copy of the layer shares the arrival's one answer.
- **The same bytes arriving again is a new arrival.** Its nonce is already there, so it answers `NonceReplay` (400).
- **`identity` is named only once verify has passed** on the bearer. A bearer changed after signing answers
  `DataHashMismatch`.
- **A signature read from plang's own store is not an arrival.** It has no window, and re-presents its nonce on every read, which is not a replay (see `filesystem-permission.md`, "Where permissions live").
- A layer is built by the wire reader (an arrival) or by `sign`; nothing else builds one directly.

### The `application/plang` mimetype

`application/plang` is the single wire serializer for the full Data shape: `{name, type, value, properties}` (`properties` omitted when empty), inside a `@schema:"signature"` layer when signed. The value slot is built via `data.Normalize(View) → IWriter`, so domain types ride as `[Out]`-tagged property bags (`Documentation/Runtime2/data-spec.md`). A read checks the signature before it answers, and content arriving from another actor without one is refused (`UnsignedPlang`) (`wire-serialization.md`, "A read checks the signature it brings").

## See also

- `Documentation/v0.2/snapshots.md` — snapshots, what takes part, resume.
- `PLang/app/module/callback/start.cs` — `start %callback%`.
- `PLang/app/type/item/wire/kind/plang/this.cs` — the format that signs on the way out and checks on the way in.
