# signature-bytes, stage 2, the round after v3: codeanalyzer v4

Reviewed `1a440a0685..3c54e10b97` and `2ea212432c` (`variable.list.Replace` takes the Data, decision 29).

**Verdict: FAIL.** The leak is closed. The reader line that came with it lets a stranger's run pass a forged signature.

## Findings

### 1. A stranger's run can say that anybody signed a value in it, and `signing.verify` answers true (pattern: one door)

`data/reader/this.cs:102`: `(reader.Arrival != null || reader.View.Keeps) && IsSigned(reader)`.

A run's body is read in the `Snapshot` view, which is a `store` and so `Keeps`, whoever sent the run. A record at any
depth in it may now hold a "signed layer", and a layer read there is checked by nobody: the read checks the outermost
signatures only.

Probed: Eve signs, for real, a message of the type `snapshot` with `{"app":{"token": record{value: Bob's layer}}}`, and
Bob's layer has its value changed from 42 to 99.

| Anna reads it | |
|---|---|
| the read | succeeds |
| `%got.app.token.total%` | `99` |
| `%got.app.token!signature.identity%` | **Bob's key** |
| `signing.verify(Data=%got.app.token%)` | **true** |
| `%t%` (the token in a variable), its hashes asked | `DataHashMismatch` |
| `%t%` sent on | holds 99 and Bob's key; the third reader refuses it (`DataHashMismatch`) |

`verify` answers true because for a value it asks only the time and the contract: a signature on a Data was checked
where it was read. Bob need not have signed anything: any layer that names his key does.

This round opened it: with the line back to `reader.Arrival != null`, the same message is refused when the token is
asked for (`UntypedValueException`). The plan's rule: "Only the record right under the outermost signature may hold such
a layer (16). Anywhere deeper it is refused."

A forged `dict` is refused (it is read in `Out`). `ASignedLayerDeeperDown_IsRefused` and
`ALayerInARecordUnderTwoSignatures_IsRefused` read in `Out` too, so neither sees it.

**Fix, what to hold to.** What the line was added for is a signature kept as a value (`%who%` in a row or a run). There
the layer is in a record read right under a signature. So the signature reader should be what says a layer may be taken,
never the view. Not tried.

A shorter one I did try, `ReferenceEquals(reader.View, View.Store)` in place of `reader.View.Keeps`: the forged layer is
refused and the 915 `encrypting` and `signing` tests pass. **But by reading it breaks a saved run that holds
`%x!sender%`**, which is written with the layer in the run's view. No test has that; it needs one.

Tests to add: the probe above; a saved run holding `%back!sender%`, resumed and verified.

## Holding

- **The leak (v3 finding 1) is closed.** A signature over a record with a layer is a file's (`View.File`), and what
  `Keeps` never crosses. `EncryptionTests.Sender.cs` asks it of the value, a dict, a list, a request, a file, a file
  closed for a friend, and the app's own stores.
- **Tests for v3's two untested refusals** are there.
- **`Replace` takes the Data.** It answers `data.Signature`, which is none where the content changed
  (`Variable.Path`'s set drops it first) and what was there for a write about the value. The other caller, `Set`, hands
  a new Data with none. Nothing else on the locked surface moved, and the golden is re-pinned with 29.
- `0badc944f1` (the local `sent`) changes no behaviour, by reading.
- v3's names and the nonce compare: `416b5edcef`, `b65888a3b8` are before this range; not re-read, as asked.

## Run

About 10 minutes, load 14 to 27. No bench, as asked. Mutations and probes reverted; the tree holds only `.bot`.
