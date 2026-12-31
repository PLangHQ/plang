# signature-bytes, test-designer v1 (2026-12-31)

**What this is:** a signature covers the bytes as sent (`architect/plan/start.md`). Tests only.

## The variable from outside (done, green since ab5c38ab5)
`PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.Variable.cs`.

## Stage 1, commit 1 (bd8527450)
No test calls `Data.As<T>(answer)`; they ask `data.Value<T>()`. What tested only that member is gone
(three in `AsTIdentityTests`, one conversion-and-alias test, `NamePropagationTests.cs`, four of whose six were skipped).
A typed face (`As<T>()`) resolves anew at each ask, so `Use_OnAResolvedCarrier` now builds a born-typed `Data<path>`.

## Stage 1, commit 2: the rows
In `crypto/`: `EncryptionTests.Bytes.cs`, `.Record.cs`, `.Dropped.cs`, `.Json.cs`; two tests in `NameFromOutsideTests`.

`Signed(record)` makes a real signature over whatever bytes it is given. It uses the signer's words through
`signature.ToSigningBytes()`, so stage 3 doesn't change it.

```csharp
var message = await Signed("{\"@schema\":\"data\",\"type\":{\"name\":\"list\"},\"value\":[{\"name\":\"password\",...}]}");
await Arrives(message);
```

**Red (21), Modules:**
- Record from outside (8): a name on a row; a value said twice and a type's name said twice (signed, and in a kept record);
  bytes that aren't utf-8 (both).
- Bytes (10): a space in the record; a record written another way; sent on byte for byte (read and unread); the
  variables signed then changed; four api rows saved open or encrypted and the never-read one; password encryption.
  The two api rows with `use encryption` are **stage 2's** and stay red until then.
- Dropped (1): a signed number settled into a text slot keeps its signature.
- `NameFromOutsideTests` (2).

The other new ones are pins, green today: each kind of write already drops the signature; a number with no kind keeps
its signer; a file written over; a signed value read then sent (file, url, arrived); a `!` on the value; a cut-off
message; what no writer writes inside a dict; `schema` and a `.json` type name; a variable written into a dict's bytes.

**Not turned into a test:** a stranger's name inside a run's body (nothing a step reads shows it); `inside`, a normal
file's `!`, the store's record (stage 2); the signer's words (stage 3).

**Note:** the reader refuses a record whose `value` comes before its `type` ("has no type"), so the "other order" test
keeps `type` first.

`ATeachingFileThatCantBeRead_...` is red in this container only: tests run as root, which reads a file with no
permissions.
