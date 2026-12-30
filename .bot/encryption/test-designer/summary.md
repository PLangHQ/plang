# encryption — test designer

## Version
v2, stage 2a (2026-12-30). Stage 1's tests (v1) are built and green.

## What this is
The tests of stage 2a of `.bot/encryption/architect/plan/start.md`, red before the change: `encrypt` and `decrypt` for
the app itself, and a file that opens where it is read. Decision 29 and security v9 are in.

## What was done
| File | What |
|---|---|
| `PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.cs` | the values that come back, keys, algorithms, save and read, `!encryption` |
| `…/EncryptionTests.Closed.cs` | the layer's bytes, malformed layers, whose signature, the wire, inside another value, the cap |
| `…/EncryptionTests.Lock.cs` | rules 13 and 14 with a recording lock |
| `…/EncryptionTests.Places.cs` | where a signature comes off or a Data is handed on (rules 29, 33) |
| `…/EncryptionVectorTests.cs` | published vectors, on NSec directly (3 green) |
| `…/EncryptRefusesTests.cs` | deleted: it pinned the refusals that stage 2a removes |
| `test/plan/encryption/module/crypto/` | 9 goal tests (and `ReadTheOrder.goal`), `Stage2a` in `start.goal`; not built |

82 C# tests, 79 red. Most stop at `encrypt`, so their later asserts have not run. The helpers that don't need encryption
(dropping an identity, a stream channel, a refusal's evidence) were run once on plain values.

## How the byte tests get at a layer
Save, strip the signature around it, and read it back with `Plang.Decode` in `View.Store`. Each has the unchanged layer
as its control.

```csharp
var layer = await LayerOfSecret();                // root["value"] of the saved file
await (await Bare(layer.ToJsonString())).IsSuccess();
await Fails("crypto.decrypt(Value=%got%)");       // after one field was changed
```

The layer's field names used: `v`, `type`, `part`, `key`, `salt`, `nonce`, `value` (fixed by decision 29).

## Not pinned
- Rule 16: a value that can't be written at all; AES on a processor without it.
- Rule 10: nothing allocated by a claimed length. Rule 21: a url, an unpacked archive.
- Rule 28: a store row with no signature. Rule 31: a sent property named `!encryption`.
- Rule 29's closing of a snapshot or cache (read as 2b). `%order!signature%` on an opened value (decision 30, Ingi's).
- A file written by this branch, kept: record it once the layer is built.

## Next
The coder builds 2a; plang-builder builds the 9 goals once the algorithm is a choice in the catalog.
