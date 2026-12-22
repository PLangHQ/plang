# codeanalyzer v53 — stage 10 K0, 71592a3aa (merged def60cdba): settings read nothing nested; names (143)

Verdict: **PASS**. Sweep: Modules 1 red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, the standing baseline), the rest green; `plang --test` 325/324/0/0/1 skipped. Bench not run (load 7–10).

## Security
- **Own-setting verify still holds.** Announced mutation: `Verified(setting)`'s `signer.Verify(...)` replaced by `_context.Ok()` → `AnOwnRowChangedAfterSigning_IsRefusedOnRead` red (1 of 3). Reverted. The direct-signer swap keeps the same arguments (`Data`, `View = Store`) the composed action had.
- The swap drops the started action, so nothing else of the action's start runs on this path (expiry, contracts, hash, signature, nonce are all inside `signer.Verify`; verified by the red above).

## Can anything else inside `Read()` ask a setting? (deadlock probe)
Announced probe: a static `AsyncLocal` set at `Read()`'s start; `Items()` throws if entered while it is set. Full C# sweep (6 projects) and `plang --test`: **no hit** (zero `PROBE` lines). Reverted. Read by eye: inside `Read()` the calls are `Store.GetAll`, `setting.Value()`, `Own(address)`, `Verified` (signer only), `debug?.Write` (a debug channel write: asks the `debug` settings class on its `IsEnabled`? it ran with `--debug` off in the sweep, so `--debug` on is **not covered**: Debug.Write on a failed read, `:303`, is the one place left that could ask a setting. Cheap check for the coder: a test with an unwritable root and debug on). `setting.Value()` of a row holding a settings class builds it from stored bytes through the reader: no setting asked in the sweep either.

## Patterns
- Save/Remove now answer `SettingsUnheld` (500) instead of `!`; `Unheld` is one member. Good. Note the same `Items() is not { } items` guard is on both: one question, one answer: ok.
- 143: `row`→`setting`/`path`, `Rows`→`Items`; `setting` for a saved setting collides with local `setting` of type `item.setting` in `Signed(setting, saved)` and `Option(..., instance)` — each scope has one meaning; fine, but `Option(data setting, ...)` beside `Setting()` in the same file reads two things as `setting` (one `data`, one `item.setting`): a naming nit, not blocking.
- Comments: the new ones state what is. No history/task references found.

## K3 look-ahead: is `Hop.Read` (`Hop.cs:57-62`) one place enough?
Not as written ("once for all hops"). Findings by pattern (first the hole, then the cases):
1. **Two walkers.** `Variable.Read` (`Variable.cs:58-63`) overrides it and calls `Next.Read(binding)`: fine (the first hop goes through `Hop.Read`) — but it is a second copy of the same walk; the open belongs in one place both call.
2. **Every hop's `previous`, not the first.** A later hop can receive an arrival the first never saw: a method hop returning a signed value (`.parse`, `.first`), an index/property step into an item that is itself a signed Data (a Store-read dict of signed rows, a nested layer). "Once" at the head misses those; the check is "previous holds an unchecked arrival" at each `Hop.Read`, cheap when it holds none.
3. **`!` hops read without `Value()`.** `Property.Start` for a `!name` reads `previous.Properties`, `GetProperty` members, `Fact`, `history.Fact` (`Property.cs:42-57`), and a plain name reads `previous.Peek().Get` (`:33`): none opens the Data. So the open must precede `Start`, in `Read`, or these answer from an unchecked arrival (`!hash`, `!type`, `!identity` of a forged one).
4. **Write path bypasses `Read`.** `Hop.Write` → `Slot` → `Start`/`Child` (`Hop.cs:82`, `Property.cs:65`, `Index.cs:47`) walk a binding's value with no open; `Variable.Ensure`, `Names`, `Runs` call `Start(null, …)`. A write *into* an unchecked arrival lands without the check (then the Data no longer matches its hash; it would be refused at the next open, but the program wrote on what it can't read). Decide: the write opens too, or a signed arrival's write answers the check's error.
5. **Method arguments / index expressions** (`[%y%]`, `.replace(%s%)`) are separate variables with their own `Read`: covered if the rule is in `Hop.Read`, not if it is in the caller of the whole chain.
Root-level shape: one `Open(previous)` called by `Hop.Read` at each hop **and** by `Slot`, answering the arrival's error (per 145: gives nothing, error carries what arrived).
