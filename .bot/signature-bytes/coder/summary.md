# signature-bytes: coder's summary

**Version:** stage 3 of `../architect/plan/start.md` (the signer's words), built. Stages 1 (the bytes) and 2 (what plang keeps) passed their reviews.

## What this is

A signature was checked by writing the value again and hashing that, so it held only when the reader wrote the value byte for byte as the signer did. Stage 1: the signed record is written once, and those bytes are hashed, sent, and hashed again where they arrive. Stage 2: what plang keeps (a store row, a closed value, a `.plang` file) holds those same bytes, and the app's own record around them says what is about the value (`!`). Stage 3: what the key signs is the signer's words, each after its length, so another language agrees without copying C#'s json writer.

## What was done in stage 3 (`ec3c1ef76a`)

- `signature.ToSigningBytes` (`type/item/signature/this.Wire.cs`): the form `plang signature 1`, then type, nonce, created, expires, identity, the hash's kind and digest, and each contract, as their characters were sent.
- `signature.Word` holds the four of them a signature otherwise holds as what they mean (two dates, a kind, a digest). They are read off the layer, signed, and written again as they came, so `…10:00:00.000Z` goes on as that.
- One over another signs that one's words and its signature's raw 64 bytes (`signature.Digest`).
- `crypto/type/bound` moved up from `encryption` and serves both.
- Tests: `SigningBytesTests` with `signing/vectors/` (the test designer's, written by node), `PassedOnWordsTests` (mine: passed on, kept and read back).

```csharp
new bound("plang signature 1", type, nonce, created, expires, identity, hash kind, digest, ..contract).Bytes
```

## What was done in stage 2

- **A note on something inside a value lands** (`e05f201360`, `210de92051`; `type/item/variable/code/Hop.cs`). Where nothing can keep it, the step stops with `VariableNotWritable`.
- **Credentials in what is said about an http answer are `****`** (`d101e8b050`).
- **The app's own record around the layer somebody signed** (`abc6948b3f`). `data/inside/this.cs` finds, writes, reads and puts back what is about values inside a signed one. `signature.Check` hashes the bytes; nothing is written again to check it. `identity.Signed` signs the app's record.
- **A normal `.plang` file keeps `!`** (`877e0bc363`; `View.cs`, `channel/type/file/this.cs`, `identity.Signed`, `wire/kind/plang/this.cs`). `View.Saved` is what a file's channel asks for, `View.File` what it is written in. With a `!`, the value is signed as it is sent, and the app's record goes around it, both as one act (one nonce, one time). Only the app that signed the file reads its `!`. With no `!`, the file is a message, as before.
- **A write that is only about a value keeps who signed it** (`2ea212432c`, golden `e0e08cc25a`, decision 29): `variable.list.Replace` takes the Data the write made, and the binding takes its signatures with its value.
- An llm answer read from a normal `.plang` file is continued: the module's `message` and `tool.call` have `[Out]`.
- `%x!note%` on a `.plang` file nobody has opened yet opens it (`type/item/content/this.cs`).
- **Codeanalyzer's round** (v3): `%back!sender%` of a file with a `!` was sent with its signed bytes, the `!` in them. Now a signature over a record the app keeps, a file's as a store row's, never crosses with them: sent, saved or encrypted for a friend it is its claims alone (`signature.View` is `View.File`, `signature.Crosses`, `data/schema/signature.cs`). Kept in the app's store or a saved run it is whole, and reads back as a value. A signed layer in a record is taken in two places only, both said by a reader of signatures through `Arrival`: right under the signature that arrived (`data/schema/signature.cs`), which the read checks, and right under a signature that is itself a value (`signature/serializer/Reader.cs`), where the Data it is over holds no signature. The view never says it: a stranger's run is read in one that keeps (codeanalyzer v4, security v7; `EncryptionTests.Sender.Forged.cs`). Names: `signature.list.Put` and `.Heads`, `Hop.Unkept` and `Hop.Signed`. Tests: `EncryptionTests.Sender.cs`.

```json
{"@schema":"signature", "…":"the app's",
 "value":{"@schema":"data",
          "value":{"@schema":"signature", "…":"Bob's, byte for byte"},
          "properties":{"note":"sold out"},
          "inside":[{"path":[{"property":"lines"},{"index":{"number":0}}],"properties":{"note":"last one"}}]}}
```

## What left the core

`Data.Digest`, `View.Arrived`, `View.Signed` (with the views `whole` and `opened`), `signature.Over`, `signature.Layer`, `Arrival.Over`, and the refusal `SignedFormNotKept`.

## What to know

- **Old stores and `.plang` files are refused**, and people start fresh (decision 7). A checkout's own `.data/setting` made before `ec3c1ef76a` has to be moved aside, or every step that needs an identity fails.
- A nameless record with nothing to say, closed with the app's own key, is always written. The plan (17) leaves it out.
- `Documentation/v0.2/encryption.md` still names `SignedFormNotKept` (lines 79 to 81, 190): the docs bot's.

## What is left

- Two small ones of codeanalyzer's fifth finding: how deep a json writer goes is worked out both in `signature.list.Depth` and in `identity.Signed`, and a file's save walks the value's rows twice.
- The reviews of stage 3. P-384 is a branch of its own after this one.

Not done, on purpose: security (v6) asked that `!` is believed only under the app's own signature in the store's view too (`wire/kind/plang/this.cs`). No row of ours would lose anything, but the settings are read in that view, and whose signature is the app's is itself a setting: one planted row in the settings' store then fails the whole load of the settings. Today it loads.
