# codeanalyzer v65 — 029cb8766 (merged a60c3d120): K3.2, the arrival on the Data (142, 145, 146, 153, 155)

Verdict: **NEEDS WORK** — two reproduced holes (one is a forgery of a locally signed Data). Sweep: Modules 1 red (standing baseline), rest green; `plang --test` 326 / 325 pass / 0 stale / 1 skipped. Bench **not run**: load 7→18 (needs < 3).

## Security (all probes throwaway, reverted, tree clean)

### 1. A locally signed Data changed after signing still names its signer and verifies — **FORGERY**
`sign %x%` returns a Data that **shares `x`'s item** (`Settle` copies the Data of an *unsigned* variable: `Copy` shares `_item` when `_signature is null`, `data/this.cs:716`; `identity.Sign` then stamps the layer on that copy). K3.2 no longer re-hashes a born-here signature (`Check`: `_arrival == null` ⇒ expiry only), so a write into the **original** reaches the signed value:
- `x = {total:5}`, `sx = sign %x%`, `set %x.total% = 9` → `sx.total` is **9**, `layer=True`, `%sx!signature.identity%` **NAMES A SIGNER**, `verify %sx%` **OK**.
- `l = [1,2]`, `sl = sign %l%`, `list.add 3 to %l%` → `sl = [1,2,3]`, layer kept, names a signer, `verify` OK.
Before K3.2 these were `DataHashMismatch` (the pipeline re-hashed). The held cases are fine: `sy = sx; sy.total = 9` leaves `sx` untouched and signed; `add %inner% to %outer%; outer[0].n = 5` leaves signed `inner` untouched (the v64 alias is closed: a signed Data's copy takes its own item).
Root (T1/T3, `Data`): the rule "a signed value is its holder's alone" is applied when a **signed** Data is copied, but not at the moment a Data **becomes** signed. `identity.Sign` signs a Data that still shares its item with the program's variable. Fix at the producer, in `Sign`: the Data it signs takes its own item (`settled` over `item.Copy()`) before the layer is set — same rule, applied at birth of the layer. Pins: the two probes above (x then `set x.total`; `l` then `list.add`).

### 2. Content of an unchecked arrival leaves through the text and json formats
`Decode` hands on a Data holding the layer; the check runs at `Value()`. Probe, a tampered Out arrival (a key renamed), never opened:
- `Peek()` → the tampered content (by design).
- hop reads (`arr.total`, `arr!type`, `arr!name`, `arr!signature.identity`, `arr`) → all refuse (`DataHashMismatch`): the hop path opens.
- `Plang.Encode` (Out/Store/Debug) → passes it on with its layer (a forwarder; the far end checks). Fine.
- **`text/plain` Encode and `application/json` Encode of the unchecked arrival write its content** (`{"totaI":5}`), success. After its first open they write the error (152 bytes). So `write %arrival% to the output channel / a file` or any text/json egress prints content that was never checked. Cause: `text/this.cs:59-62` reads `settled.Peek()` and opens the **item** (`value.Open`), never `Data.Value()`; the json format writes through `Output`. The v59 grep (`Settle()`→`Peek(`) and the v62 note were this; http Save got the open, text/json did not.
Root (T5, the kind): a format that writes a signed Data's content is a user of the value: it opens through the Data (once, at `kind.Encode`'s base, so every non-plang format gets it), the plang format being the only one that passes a layer through. Pin: the probe with `text/plain` and `application/json`.

### Other items asked
- **Concurrency on one `Arrival`:** `Answer` takes the one task with `Interlocked.CompareExchange`; the winner runs `check()` inline, every other asker `await`s the same task, so none sees "good" before it settles and the nonce is presented once (`TryAddAsync` inside the memoized `Verify`). A second decode of the same wire is a **new** `Arrival` and gets `NonceReplay` (pinned). One weakness: a `check()` that throws memoizes the exception for every asker forever (`SetException`), so a transient failure (cache backend) makes that arrival unusable; acceptable if loud, name it.
- **Memo and the bearer:** the check runs on the **first asker's bearer** and its answer is shared by every copy ("the Data as it arrived"); safe only while every change drops the layer (K3.2a) and a copy owns its item. #1 is the hole where the second condition failed.
- **Expiry on a held permission:** `Check` asks `Expired` at every open, born here or arrived; `Counts` now only opens (`path.Value()`), so a past expiry gives no path. The coder's pins in `PermissionCheckTests` cover it; I did not add my own probe.
- v54, v59–v64 probes: copy/alias (`sy`, `outer[0]`), courier send-read-send, `Change<>` list edits — the existing pins (sweep green) hold them; only #1 and #2 are new.

## Pattern 12 — `Check` beside `Value()`
- **`settings` (`setting/this.cs` `Signature!.Check(setting)`)**: the row was already opened by `await setting.Value()` just above; a refused open fails the row and holds the error, so `Check` asks the same memoized answer again to make `SettingSignatureInvalid` out of it. It needs nothing the open doesn't give: only a different error key. Second door (T2/T5): `setting.Error` for an own row is that refusal; map it, don't re-ask.
- **`verify` action**: needs two things the open doesn't give: the answer **without failing the bearer** (`Value()` fails the Data and empties it; `verify` must leave the variable intact), and the **contract assertion** (`Asserts`). Legitimate; it is the explicit question.
- **`permission.Counts`**: no longer calls `Check` (only `path.Value()`): good, one door.
So one second door remains (settings); K3.6 should remove it with the other trusters.

## First check on the touched lines (five tests)
- `Data.Value()` asks `signature.Check(this)`; the Data answers for its own signature (T1): right class. `Fail(refused); _item = Empty` there is the Data's own state.
- `signature.Verify`: reads the signing setting's `Expiry` into `arrival.Window` (T3: it would change if the setting changed: it is the signature's own concern, fine) but writes it as a **side effect on the shared Arrival inside the memo** and `Expires` reads it back: a getter that depends on a prior `Check` having run. Today every reader goes through `Check` first; a C# read of `signature.Expires` on an unchecked arrival answers the signer's own value (null for most), not the window. Name it.
- `Refused(...)`: `bearer.Copy()` then `arrived.Signature = null` — builds the evidence by copying and unsigning (T5: copies the item for a signed Data, now), fine.
- `Decode` keeps only "Out arrives signed" (T1): the wire no longer decides trust; correct. Its remaining line `view == Out && read.Signature == null → UnsignedPlang` asks the Data what it is (T2): acceptable at a boundary, K3.6 target.
- `Wire`/`ReadContext`: removals only.
- Generator: `__dataX.Error ?? new ServiceError(...)`: the value's own refusal is the answer (T2 at the right place).
- `Ed25519`/`ISigning.Verify`: math only (a bool): good, no context in the math.
