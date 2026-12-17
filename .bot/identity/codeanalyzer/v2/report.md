# codeanalyzer — identity stage 1, re-review (1aef05afa and f7492eb87 against 787ca56b3)

Verdict: **PASS → tester.** Both blocking items from v1 are closed; what is left is non-blocking.

Ran: `./dev.sh build`; `./dev.sh test --force` (only the baseline failure `ATeachingFileThatCantBeRead…`; Types, Wire, Data, Generator, Runtime all green); `plang --test` at f7492eb87: **324 total, 323 pass, 0 fail, 0 stale, 1 skipped**. Bench at 1aef05afa (`BENCH_SKIP="build sweep"`, load peak 2.89): sub birth 0.15 ms / 54 KB, root birth 13.32 ms / 2185 KB, sub request 1.06 ms / 239 KB, root request 23.98 ms / 3598 KB, held 2.0 MB flat. Bytes equal the last recorded rows; nothing grows. No finding.

## v1 findings
- **Blocking 1, two plang reds** — closed. The masking tests now assert the key is masked and never written; both are built (`.pr` step texts match their goals) and pass.
- **Blocking 2, unbuilt plang proof** — closed: `IdentityIsMyIdentityLocally` and the four report goals are built, 0 stale.
- **#1 selected-identity fork** — partly: no actor, no `_stored`, no `Stored` unwrap; the fork is now one `bool _selected` (`Identity(type, selected: true)`, `Load`/`Fact` branch on it). Ingi's 77 shaped this. Non-blocking: a bool that picks behaviour is still two kinds in one class, to revisit if the selected identity grows another member.
- **#2 sync-over-async** — closed. No `GetAwaiter().GetResult()` left; `Load` is async and runs once (`_load`), a sync read before it throws `InvalidOperationException` (plang broken, per 77). Probe (throwaway, deleted): `"id: %MyIdentity%"` interpolated into a text loads the identity and writes `{name, publicKey}`; no throw.
- **#4 names** — closed in effect: a const `Called` per class; `Contains` asks `Names`, never makes a variable. Three seven-item lists remain (`this[name]`, `Names`, `All`); a nit.
- **#7 reference compares** — closed: `At(list, identity, context)` by the identity's own compare.
- **#8 key after rows** — closed: `Take` keeps the key row, then stores the rows; a failed store gives `System.Identity = null`.
- **#5 / 78** — closed: the first create is the default, no `default` beside it (pinned by `TheFirstCreate_OnAFreshApp…`).

## Deadlock and blocking (your question)
Nothing found that deadlocks. `Change` is reentrant by AsyncLocal; `Take` puts the real identity in `System.Identity` before the rows are signed, so a first make never waits on the wrapper's load; `Default` answers an existing default through `First`, outside `Change`. One theoretical path, non-blocking: the wrapper's load task is shared and born in whoever's flow asked first. If that flow is outside `Change` and `First` finds nothing (unreadable store), its `Default` waits for the semaphore that a second flow, inside `Change`, holds while awaiting the same load. I could not construct it with real calls: every inside-`Change` operation on a store with no identity either returns NotFound first or `Take`s. Pin it with a parallel first-ask test if a later stage adds an inside-`Change` path.

## New, non-blocking
1. **Swallowed error** (`actor/this.cs`, `origin.Identity`): `await identity.Key(Context);` drops the Data. If the maker's key row is missing the sub app answers `Ok(identity)` and fails later with a `NoPrivateKey` naming the sub's row, not the maker's. Return the error whole (`var key = await …; if (!key.Success) return Context.Error<Identity>(key.Error!)`).
2. **The sub-app signing path** (OPEN 2/3): a sub app signs with its maker's key, held in memory, never written (`From` copies `_key`; `Keep` is not called). Checked: the SubAppFullPass tests assert it is not written to the sub's store. Stage 2 removes it.
3. `identityfail.fixture` proves no `privateKey` *name* in the report; it does not check the key value is absent. The four-view C# test covers the value. Nit.
4. The masking tests are discriminating: with the mask at `type/item/this.cs:862` mutated to write `****` + the value, both fail (so `does not contain %secret%` bites; a mutation at `View.cs:41` alone changed nothing, because the setting's key goes through the member path). Both mutations reverted, tree clean.

## Verdicts, locked core
- 77 and 78 implemented as ruled. `System.Identity = null` after a new default, set default and renaming the default; the User keeps what it holds (pinned by `SetDefault_MyIdentityIsTheNewOne_AndOneHeldBeforeStaysWhatItWas`).
- No locked-core addition beyond the plan: `origin.Identity` is async (an internal interface), `Identity.Load` is internal.

CHECK: PASS. Next: tester.
