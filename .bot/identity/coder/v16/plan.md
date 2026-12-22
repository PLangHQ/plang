# v16 — 169 by route B (decision 178): `read file 'x.plang', ignore nonce`

Shapes approved by the architect (frame-owned layer, second round).

## What
- `file.read` takes `Signature` (`data<signing.setting>?`). The options the step named are laid over the settings for
  this execution of the read alone.
- `signing.setting.Nonce: count | ignore` (default `count`); `signature.Verify` skips the nonce count on `ignore`.
  Time, hash and signer checks still run.

## Shape
- `call.@this.Layer` + `Under(layer, run)`: the read's own frame holds the step's settings while the read runs
  (set-and-restore, as `frame.Event`).
- `context.Setting`: walks `call.Current` → `Caller`, first `Layer` wins, stops at the nearest goal frame (an event's
  goal never sees it); else `Scope` (the context's own, lazily made). A child chains to `Parent.Scope`; the frames' own
  settings source reads `Scope`.
- `actor.setting.@this(context, parent, step)`: a layer holding only `step.Named`, no `Move()`.
- `setting.@this.Named`: the options its `Apply` was given.

## Pins (each red without its line)
1. read twice → second NonceReplay. 2. ignore twice → both pass. 3. ignore + tampered / expired → fail.
4. ignore read, then a plain read of the same file → NonceReplay. 5. after an ignore read, the signing setting reads
`count`. 6. app Expiry 1 min kept under ignore. 7. an `after file create` goal's reads count during an ignore read.
8. bytes: `context.Setting` with no layer, three frames deep, allocates nothing (bound between 0 and the iterator's).
