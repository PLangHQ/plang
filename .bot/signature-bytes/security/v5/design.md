# signature-bytes v5 — stage 1, the bytes (c7f88c1869), by reading

Verdict: PASS. No critical/high. Read: `data/schema/signature.cs` (Born, the slice), `type/item/signature/this.cs` (record, Covers, Layer, Verify's type check), `identity.cs` (Signed, the secret look), json `writer.Raw(byte[])`, `reader.Slice`, `plang.Encode`. No probe.

What the check by writing again did, and what stands in its place
- It dropped any field the reader takes that the writer doesn't write. Now the bytes are what is hashed, so that is the reader's rule alone (stage 1's "a field only in a view that writes it, once, utf-8"). Under Out nothing of `name`, `properties`, `inside`, `encryption` is read; what the stranger signs there goes on in their bytes, read by nobody (accepted, 10).
- Read and hash are of one slice: `Slice()` is taken once, hashed (`Covers` fast path), and the value read from the same bytes. No second reading that could differ. Fail-closed: buffer-less nested read falls back to a JsonDocument round trip, whose bytes are not the signer's, so the hash is refused (availability, not a way in).
- Born drops a kept record (Store/Keeps, name, properties, encryption, or hash not matching) to the old write-again path, so a stored row can't borrow bytes it isn't.

Sent on: `signature.Layer` pastes only the innermost record, valid json (found by Skip, depth-checked on landing by `Raw(byte[])`), utf-8 checked once at the buffer. A secret look (`View.Use.Look`) runs on the data before the bytes go; a secret named by a step stops the send; sent over somebody's signature, `identity.Signed` looks over `under.Top.Over(settled)` before the bytes under it go on. A changed value drops the signature (setter), and pins exist for member, property, copy and repoint writes, so the pasted bytes can't outlive a change.

Accepted by the architect, agreed: a signature `type` equal to the app's own signer's name is verified by it (fails closed; a replaced default signer reads what it signed); a sender's top `properties` rides in their bytes.

Asks (pins, none blocks):
1. A stranger's signed message whose text has `template` on its type and `%password%` in it: reads no variable of ours when used, now against bytes (LoadVarsTests only proves it against the old re-write).
2. The buffer-less nested case: a signed message whose signature layer is nested in a dict slot refuses (or reads) and never reads unsigned content as signed. One row.
3. A forwarded unread record carrying a `properties` or `name` row inside: arrives, the receiver's value has neither, the bytes sent on are the signer's.
4. Gap till stage 2 (store can't read back another-json message): fails closed, no leak. Confirm the row refuses with a key, not a crash.
