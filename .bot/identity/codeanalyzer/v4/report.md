# codeanalyzer — identity 81–83 (+85), commit 9e9bfb3f2 against 42f67bf86

Verdict: **PASS with findings → tester**. No finding makes the code wrong today; one is a real defect with a loud failure (signing the pointer). The bench shows no difference (A B A B below; the first version of this section, a single row against a single row, is withdrawn).

Ran: `./dev.sh build`; `./dev.sh test --force`: Modules 1509 (1 failed, the baseline `ATeachingFileThatCantBeRead…`), Types 1049, Wire 656, Data 882, Generator 191, Runtime 1517, all 0 failed; `plang --test`: **324 total, 323 pass, 0 fail, 0 stale, 1 skipped**. Four throwaway probes (deleted, tree clean).

## Patterns, in order of weight

**Pattern: one door (the identity lookup, OPEN 1).** `Code.Get<IIdentity>()` + `Default(context.App.actor.list.System.Context)` + `Peek() is Identity` + the error returned whole is written five times: `Self.Target`, `sign.cs`, `this.Snapshot.cs`, `wire/kind/plang/this.cs`, and `Setting.Signer`'s base. Each asks the identity code because that is the one answer (81) and the signer is handed an identity (40); none asks the pointer. The door exists already: `Self.Target`. Make it the one (`Self.Of(context)`, internal), call it from the other four, and move the "as its System" detail into `Default` (it takes the asker's context and uses the System's inside) so no site spells `actor.list.System.Context`. Should the pointer be the door? Yes: it is what a step holds and it already answers through `Default`; the signer's explicit identity parameter stays. Non-blocking.

**Pattern: the value answers (OPEN 3, signed pointer), a real defect.** Probe: `signing.sign(Data=%MyIdentity%)` verifies; after `identity.setDefault` the same signed value fails with `Data hash does not match signed hash`. A signed `%Now%` verifies later (captured). So the signature covers the identity at signing, but the signed Data holds the pointer (`DynamicData.Copy` captures "the current answer", which for a pointer is the pointer). The coder's `DynamicData.Copy` change is **not the cause and not a symptom of an unneeded copy**: a copy keeps its signature now, as the base's does; before it a signed dynamic lost its layer (a latent bug for `%Now%`, `%GUID%`). It is right and wants its own test (sign `%Now%`, verify). The cause of the defect is that signing hashes and holds an un-opened pointer. The root fix is at the settle: `Self` already says `IsFinal => false` (a value that is not final); signing should hold the opened value of a non-final item, as an Out settle does for a reference. Then the signed value is the identity at signing, a later set default changes nothing it holds, and the verify stays true. Add the sign / setDefault / verify case to the tests. Non-blocking (the failure is a loud verify error, nothing silently verifies), but fix with stage 6.

**Pattern: type per kind (the reader, OPEN 2).** Confirmed by reading: `ClrConvert` (`type/item/this.cs:684-706`) lowers a backing only when the target is an instance, or the backing and the target are both `IConvertible`; `DateTimeOffset` is not `IConvertible`, so a reflection read of `Created` from its string token throws "cannot lower…". `Name` and `PublicKey` (strings) and `Secret` (a plang text, read by its own reader) would read by reflection. Yes: with `Created` a plang `datetime`, the hand reader goes (the `PublicKey` setter's normalisation still runs, reflection sets through the setter). I did not probe the reflection read; `Make` and the readers set `Created` from a `DateTimeOffset` and want a datetime item. Non-blocking; do it with this stage or note it.

**Pattern: first asker loads it / eager placement.** `Self` holds nothing (`Clone() => this`, no fields, pinned by a reflection test), each door asks the identity code: no cached state, no load task, no `Take`, no fixed-once rule. The old ping-pong (a first run's signing waiting on the load) is gone: `Settle` saves one row signed by its first identity (`identity/setting/this.cs` `Signer`), `Setting.Save` signs before `Store.Set`, and `Default` is not asked again. `Default` is not re-entered on a first run for the identity row; any other row saved first on a fresh app makes the identity (under `Change`), then signs by it: no loop (traced, and the first-sign test pins it).

**Pattern: the setting contract.** `Store` saves `setting.Copy()` with two new lists, so a failed save leaves the served instance as it was (81); `Rename` makes a renamed identity instead of setting `Name` on the shared one. Both are the right shape. Check `Copy()` duplicates what a rename keeps (it does: `Secret` is carried).

**Locked core.** No unlisted addition. New internal virtual `Setting.Signer` (82, decided). `Self` overrides `Cacheable` and `IsFinal`, existing item virtuals. `computed.Value` now answers `await Compute(ctx).Value(data)` (a pointer answers what it points at): a behaviour fix in a locked item type; fine, and covered. `actor.Identity` is typed `item.@this?` (an identity or the pointer): the cast to `Identity` is gone from the actor, the callers ask the pointer. Reading `%MyIdentity.secret%`, `.Secret`, `%Identity.secret%` and the quoted form: a step gets "a variable that holds nothing" in every case (probe), so the key is not navigable.

## Non-blocking notes
1. **`Self.Value` fails the Data it is handed** (`data.Fail(target.Error!)`): that Data is the memory's `%MyIdentity%` dynamic. Check that a failed ask doesn't stamp an error that outlives the failure (a later ask after the store recovers). Not probed.
2. **OPEN 4, the old save tests** (`ExportedIdentity_/GotIdentity_SavedToAPrFile`): by my 84 probe a `.pr` of `%MyIdentity%` holds only `"%MyIdentity%"`, so "the file has no key" is true for the wrong reason (a reference was written). Keep them as 85 says, and add `Contains("%MyIdentity%")` so they go red if an opened value ever reaches the encoder.
3. Surface golden: two lines removed, `Secret` is `[Store, Sensitive]` only (no `[Out]`/`[LlmBuilder]`), so it is not plang-visible. Good.
4. `Identity.Secret` is public on a sealed type; used by `Ed25519.Sign` (`identity.Secret is not { } key`). An identity read from a wire has none: its error says so ("not one of the app's identities"). Good.

## Bench: no difference (`BENCH_SKIP="build sweep ptest"`, A B A B in one sitting, corrected)
Load was 2.68–2.99 at every run. A = 42f67bf86, B = 9e9bfb3f2.

| | load | sub birth | root birth | sub request | root request |
|---|---|---|---|---|---|
| A1 42f67bf86 | 2.68 | 0.14 ms / 54 KB | 13.26 ms / 2182 KB | 1.07 ms / 237 KB | 26.66 ms / 3601 KB |
| B1 9e9bfb3f2 | 2.99 | 0.12 ms / 54 KB | 14.71 ms / 2179 KB | 1.92 ms / 237 KB | 27.08 ms / 3600 KB |
| A2 42f67bf86 | 2.90 | 0.14 ms / 54 KB | 15.77 ms / 2185 KB | 1.40 ms / 237 KB | 26.32 ms / 3596 KB |
| B2 9e9bfb3f2 | 2.71 | 0.16 ms / 54 KB | 15.64 ms / 2179 KB | 1.20 ms / 237 KB | 24.26 ms / 3597 KB |

Bytes unchanged; held memory flat. The spread inside A (root birth 13.26 to 15.77 ms) is larger than the A-to-B
difference, and the pairs point opposite ways. The coder's counters agree: a root birth and a root request ask no
identity, sign nothing and save nothing at 9e9bfb3f2. **No bench finding.**

Withdrawn: the first version of this section compared two runs at 9e9bfb3f2 with one earlier row at 42f67bf86 (13.44 ms,
a low outlier) and read +4 to +6 ms as a rise explained by decision 81. A single row against a single row at load ~3 is
not a finding; A B A B in one sitting is.
