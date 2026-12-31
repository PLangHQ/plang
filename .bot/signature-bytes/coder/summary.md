# signature-bytes: coder's summary

**Version:** stage 1 of `../architect/plan/start.md` (the bytes). Before it, alone and merged: a `variable` from outside never reads ours (`../architect/plan/brief-variable.md`).

## What this is

A signature was checked by writing the value again and hashing that, so it held only when the reader wrote the value byte for byte as the signer did. Now the signed record is written once. Those bytes are hashed, sent, and hashed again where they arrive.

## What was done

- **What a record from outside may say** (`PLang/app/data/reader/this.cs`, `PLang/app/type/serializer/Reader.cs`, `PLang/app/data/Wire.cs`): a field is taken only in a view that writes it, a field said twice is refused, and so are bytes that aren't utf-8. A field nobody knows, said twice, is not refused: nobody reads it.
- **One member replaces a Data's value and drops its signature** (`Item`'s setter, `PLang/app/data/this.cs`). Only `Keep` sets the value beside it: what a read answered is the same content. `Data.As<T>(answer)` is gone.
- **The bytes** (`PLang/app/type/item/signature/this.cs`): the signature next to the data holds a copy of its record, given in its constructor. `identity.Signed` writes it, `data/schema/signature.cs` takes it where it stands in a message, `Layer` sends it.
- **Encrypting for a friend or with a password** is never refused for the form (`PLang/app/data/this.Transport.cs`).
- **A signature of a type this app can't check** is refused by its name (`signature.Proven`). A signer that replaces the app's is asked for `ed25519`'s too, whatever it is called.

```csharp
// what crosses is the bytes that were signed; what plang keeps, or dumps, is the data as it is now
internal ValueTask Layer(plang.Writer writer, Data data)
    => Crosses(writer.View) ? Signed(writer) : Over(data).Write((IWriter)writer);
```

## What stays until stage 2

What plang keeps (a row, a value closed with the app's own key) has the store's form over somebody's signature, so it is still checked by writing it again. For that these stay: `Data.Digest`, `View.Arrived`, `View.Signed`, `Arrival.Over`, `signature.Covers` in a view, `signature.Over`, and `SignedFormNotKept` for the app's own key. A message in json plang wouldn't write itself arrives now, but by reading, a store row of it can't be read back before stage 2.

## What is left

- Stage 1 passed both reviews. Their round is in: a test for a secret under a signature that is written as a value, security's four pins (`EncryptionTests.Crossing.cs`), and one member that says whether the signed bytes cross (`signature.Crosses`). `AMessageInOtherJson_KeptInTheStore_IsRefusedByItsRead` turns in stage 2.
- Stages 2 and 3. Red until stage 2: the two `use encryption` rows of `AnApisAnswer_SentOnUnread_Saved_OpensInTheNextRun`.
