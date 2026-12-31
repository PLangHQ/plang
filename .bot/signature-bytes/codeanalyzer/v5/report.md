# signature-bytes, the fix of v4: codeanalyzer v5

Reviewed `566cbf08e0` (`data/reader/this.cs`, `signature/serializer/Reader.cs`, `data/schema/signature.cs`), at
`1db022e2cd`.

**Verdict: PASS.**

## The finding of v4 is closed

The view no longer says where a signed layer is taken: only a record read right under a signature that arrived, or one
that is a value, which its own reader says.

- With the old line back (`|| reader.View.Keeps`), 29 of the new tests are red; with the fix, 793 `encrypting`, 211
  `signing` and 48 `SignedSnapshotTests` are green.
- A signature kept as a value answers `Sender`, and the Data it was read into holds none, so a layer under it says
  nothing for anybody. Tested (`ASignatureThatIsAValue_OverAForgedLayer_SaysNothingOfIt`).
- A saved run holding who sent a file's value goes on and verifies (the case my shorter fix would have broken).
- `Written` reads right. Two signatures kept as a value now read in `Out` for the outer one; what crosses is decided by
  the innermost's view, so nothing changes there.

## One thing left, not blocking (pattern: one door)

The record right under the arrived signature reads its `property` and `properties` with the same reader, so the arrival
carries into the records in them, and a layer there is taken instead of refused (decision 16 says refused). The new
matrix places these one record deeper, not on the top record. Probed, on the top record, in `Out` and `Store`: the value
reads (`99`), no case answers Bob's key, and `signing.verify` answers `NoSignature` or the read is refused. So nobody is
claimed. A later change that kept a property's signature would turn it into v4's hole: clearing the arrival while those
two are read would settle it.

## Run

About 9 minutes, load 18 to 24. No bench. Probe and mutation reverted.
