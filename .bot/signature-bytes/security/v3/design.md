# signature-bytes v3 — the first piece (ab5c38ab5): a variable from outside never reads ours

Verdict: PASS. Read the diff (variable `serializer/Reader.cs`, `Property.cs`) and probed, test class `EncryptionTests` at ab5c38ab5: 565 run, 0 failed (the designer's five red are green). The probe file is removed; git status is clean.

## Probe (receiver side: the value as the arrival hands it, an unread slice with a source that is not the build's, `%password%` set to a made-up word)
| position | used as a value | ours? |
|---|---|---|
| `list<variable>`, bare texts `["%password%"]` | `got[0]`, `got` | no: `CreateItemDeclined` |
| `list<variable>`, records | `got[0]` / `got` | no: declined at the row; the list itself passes as `[variable]` (unread) |
| list, records | the same | no |
| dict entry with a record holding a variable in its `property` | `got.x.t` / `got.x` | no / `hi` |
| table, a cell a variable | `got[0].a` | no: declined |
| run, `!t` note holding a variable | `got!t` | refused at the read (`CreateItemDeclined`) |
| error whose data is a variable | `got`, `got.data` | no (my guessed form was not read as data: the row is not proven) |
(The sender side can't make these bytes with a fixed app: its own reader refuses them, as the ruling says.)

## Reading
- Every typed value from outside is read through the record reader: its row is the source, never built, so the variable reader stays unread (a text slice) or declines when the slice is opened (a use).
- Open (small): readers that run with **no** source go on to `Resolve`: `type/item/kind/json/this.cs:201` (`Read(obj, reader, kind, view, ctx)`, reached from `clr/this.cs:121` for a Clr carrier such as a `JsonElement`) and `kind/json/this.cs:89` (`Parse` of json text, which reads records as plain dicts: probed, ours: no). Only a step that declares a value from outside to be of the type `variable` (read-by-name) reaches the first, which is the developer's act, but a test that pins "an outside JsonElement read as `variable` does not resolve" would settle it (about 15 min).
- A message that holds one can't be sent on, saved or stored: right. It opens nothing; the step stops with the same error, as a variable would on use.
- Not covered: `action` from outside with a variable inside (its record form is not one I could write by hand), and the `error` data row; ask the test designer for a row each.
