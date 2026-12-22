# codeanalyzer v60 — fdc0ded0f (merged 3ae2056f1): 152, the wire signs the write, not the variable

Verdict: **PASS**, with OBP notes the K3 move already targets. Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 326 / 325 pass / 0 fail / 0 stale / 1 skipped. Bench not run (load 19).

## Security — the v59 courier probe, re-run (throwaway, reverted, tree clean)
1. send a literal unread → encode OK, variable holds **no layer**, decode ACCEPTED.
2. read `order.total` = 5.
3. send again → variable still no layer, decode **ACCEPTED** (v59: `DataHashMismatch`).
4. an owner-signed Data, changed, sent → keeps its layer, decode `DataHashMismatch` (refused where it arrives; the 147 drop, K3).
The stale layer on a read variable is gone; two sends sign afresh (their nonce pin).

## Does any egress rely on the carried Data being stamped?
Every `.Signature` read in production, after a send or around it:
- `this.Snapshot.cs:33` — reads the signature of the Data **`identity.Sign` returned for the snapshot's own wire**, not a wire-Encode of a variable: unaffected. Snapshot never goes through the plang `Encode` sign-if-missing (it signs explicitly).
- `actor/setting/this.cs:221` — `Signed()` signs the setting explicitly **before** `Store.Set`; the store's own Encode (`store/sqlite/this.cs:300`, Store view) finds it signed and writes it as it is. `items[path] = signed` is that Data. Not relying on the wire's stamp.
- `permission Keep :78` — refuses an unsigned `given`; the giver signed it (`give`), never the wire.
- `resume.cs:49`, `Ed25519.cs:24`, `permission Counts :59`: read the layer of a value they were handed: arrival or owner-signed.
- The other `Encode` callers (channel `stream/this.cs:76`, `file/this.cs:41`, `item/this.cs:822`, `http/this.cs:455`, archive compression, `test/report`, `process/this.cs:92`, `parent/this.cs:94`) discard or use the bytes; none reads the carried Data's `Signature` afterward.
Side effect to know: a store write of an **unsigned** Data (setup table, cache rows, variable persists) now signs a copy per write, so the caller's Data is left unsigned where before it was stamped in place; nothing read that stamp (above).

## First check on the diff and the file (the five tests)
1. **`Encode:40` `context.Actor != null && data.Signature == null`** — tests 1+2 (touches the Data's and the actor's facts; asks what each is). The question "does this Data cross signed / is it signed" belongs to the **Data** (and "who signs" to the **identity**); the serializer decides a signing policy. Not new; the diff only moved the copy in. Closes with K3 if the Data answers its own crossing.
2. **`:44` `var write = data.Copy()`** — test 5 and a naming smell: the copy exists so `identity.Sign` (which stamps the Data it is given) does not stamp the variable. The wire is compensating for `Sign`'s in-place contract; it belongs to the **identity**: `Sign` could answer the signed Data and leave its argument (the sign **action** wants the signed Data back too). The variable name `write` is a role name (creative name): it holds a copy → `copy`.
3. **`:49` `if (signed.Signature == null) return signed`** — test 2: the wire asks the answer what it is, to tell a failure from a success ("a failed result signs as itself"). The question is the **Data**'s (`Success`) and `Use`/`Sign` should answer a failure that says so.
4. **`:54-57`** — tests 2 and 3: the wire branches on `data.Signature` to write the layer (`layer.Over(data).Output(writer)`) or the Data (`data.Output(writer, layer: true)`): the **Data** knows its own signature; a Data with a layer writes its layer (one door), no fork in the serializer. Pre-existing; now only the no-actor writes take the second arm.
5. **`Decode:92-104`, `:83-84`** — tests 1+3: the wire verifies (view==Out ⇒ `verify`), refuses an unsigned arrival, and reads the signing setting's window. Who trusts and for how long belongs to the **Data's `Value()` and the verify** (K3: "nothing outside verifies", the window moves to the verify). Expected to go in K3.
6. **`Encode:46`** — test 5 (open what it doesn't use / leave closed what it does): `Sign` hashes the written form, and the wire signs the copy **unopened** (item shared). Consistent today (the digest and the written bytes are the same form; probe 1-3 hold), so not a finding, but it is why 151's open in the action and this copy stay two different answers to one question (signing uses the value). If K3 makes `Value()` the open, `identity.Sign` opening once would make the copy a plain safety, not a correctness need.

No finding blocks. PASS → tester. Next: K3 with the Data answering for its signature (items 1, 3, 4, 5 should vanish from the wire).
