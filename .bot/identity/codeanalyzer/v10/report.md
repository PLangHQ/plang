# codeanalyzer v10 — f2f694a63 (97's review fixes + decision 98, merged 2d09b6fc1), 22d2e422a (WebUtilities 10.0.16), a0cb16e4a (decision 99, merged 5bdb0d18b); reviewed at 5bdb0d18b

Patterns: 8 (the value answers its equality), 12 (one door), repeated choreography; Pass 5 (deletion, by announced mutation).
Verdict: **FAIL** (two guards with no test; both small and the coder's). Files read whole: `identity/setting/this.cs`, `identity/code/Default.cs`, `identity/type/identity.cs`.

## What is right
- Decision 98: `Identity` is `IEquatable<Identity>` by its key (ordinal, keyless equals none), `==`/`!=`, `GetHashCode`; `Order` answers Equal through `Equals` (`type/identity.cs`), so the key's equality lives once, like guid/tag/text. The setting matches by `==` (`Match`) and places the held identity (`ReferenceEquals(…, match)`), never the argument: setter :35-36, `Archive` :76-78, `Unarchive` :85-87, `Rename` :96-101. `IsInUse` stands beside `IsArchived`; `Objection` is asked by `Archive` and by the action before consent (`Default.cs:72`); `Holding` → `Of`.
- One door: `Change(context, Func<setting, Task<data<Identity>>>)` (`Default.cs:249`) holds the gate, the load, the one cast, the save and the failed-save answer; no action repeats them now.
- Decision 99: `Name`, `PublicKey`, `Created`, `Secret` are all `init`; nothing writes them outside a birth: the only assignment outside the type is the object initializer in `Make` (`Default.cs:229`, a birth), and the build proves the rest. `WritableTests` no longer lists an identity member.
- The rename birth `Identity(identity, name)` (`type/identity.cs`): copies `Secret`, `Type` (via `this(name, secret, type)`), `PublicKey`, `Created`, and takes the new `Name`: those are all the members the type holds (Name, PublicKey, Created, Secret; the rest is `item`'s own). Nothing missed.
- 22d2e422a: `PLang.csproj` only, WebUtilities 10.0.13 → 10.0.16; `dotnet list PLang/PLang.csproj package --vulnerable --include-transitive` answers "no vulnerable packages"; `Tools/ObpScan` loads again.

## Pins (announced mutations, each reverted; `IdentitySettingTests` 4+, `IdentityHandlerTests` 34, `IdentityErrorPathTests` 20, `IdentityAnswersForItselfTests` 11 run each time)
| mutation | result |
|---|---|
| A: `Change` saves always (the unchanged-lists guard, `Default.cs:265`, cut) | **all green**: unpinned |
| B: keyless equals itself (`PublicKey.Length > 0` cut from `Equals`) | red: `AnIdentityWithNoKey_EqualsNone` |
| C: the rename birth drops `Created` | **all green**: unpinned |
| D: the rename birth drops `Secret` | red: `Archive_Unarchive_Rename_FindTheHeldIdentity_ByAnotherInstanceOfTheSameKey` |
Earlier (v9): the setter's NotFound guard is now pinned by `IdentitySettingTests` (foreign, archived, none).

## Findings
1. **Pass 5, unpinned:** "a change that leaves both lists the served ones saves nothing" (`Default.cs:265`, the comment at :242-248 says it too). Cut → every suite green. Pin it: an `Archive` of an already-archived identity, or an `Unarchive` of one in use, through a recording data source (as `IdentityErrorPathTests` has) writes no row. Or drop the guard (a no-op change would then save a signed row each time).
2. **Pass 5, unpinned:** the rename birth's `Created` (`identity.cs`, `Created = identity.Created`). `IdentityHandlerTests.Identity_IsReadByTheNextApp_AsTheSystemsRow` (:79-87) asserts `Created IsNotNull` for a made identity (read-back through the store), but nothing renames and compares `Created`. `Secret` is pinned (D), `PublicKey` through the matching, `Name` obviously, `Created` is not. Add: rename, then `renamed.Created` equals the original's.
3. **Repeated choreography (12), notes:** the door took the tail; the head is still four identical lines in `Archive`, `Unarchive`, `SetDefault`, `Rename`: `Setting(context)` + error arm + `setting.Get(name)` + `Missing` arm (`Default.cs:66-69, 89-92, 110-113, 137-139`). And four of the six lambdas given to `Change` are sync, ending in `Task.FromResult(context.Ok(…))` (`:78-81, 99-101, 121-125, 148-149`). Two moves would shrink both: a private `Named(context, name)` answering the identity or the error; and the door taking `Func<setting, error.@this?>` for the sync changes, answering `Ok(identity)`/`Error` itself (only `Create` and `IIdentity.Default` await a `Make`). Not required by 98/99.
4. **Watch (not a finding), the context-less members:** `IsOwn` keeps `Contains(signer, context)` because it runs on the row while it is still read (`actor/setting/this.cs:387`, the lists not yet read). The other context-less members (`Default`, `Get`, `Match`, `IsInUse`, `IsArchived`, `Objection`) are right on a served setting only: their `Items()` casts typed slots (`list/this.Generic.cs:28-31`). Callers today: `Signer` (`actor/setting/this.cs:234`, on the copy being saved) and the code in `Default.cs`, always after `Setting(context)` (Load, then Get). So `IsOwn` is the only member the read path asks. Not a hole today; the contract is held by the `IsOwn` doc alone. Add a line to the class summary ("its members answer a setting that is read; `IsOwn` is asked while the row is read") so a next caller doesn't start there.
5. **Watch:** a keyless identity is not equal to itself (`x.Equals(x)` false): Ingi's rule (98), consistent with `Order` (`NotEqual`); `IEquatable` expects reflexive, so a keyless identity in a `HashSet`/`Distinct` is never found. No keyless identity reaches a list today (`Add` of one with a held key is refused, and `Make` always has a key).

## ObpScan (works now; ran on the identity tree, the files this branch touched)
- `--tree` (raw collection, get-twin, mutable-collection) over `module/identity`, `module/ui/code`, `type/item/variable/list/system`, `data`: **0 flags** in 13 + 2 + 9 + 24 types.
- `identity.setting.this` (19 members): 0 name, 0 shape, 0 long; the 5 "MISPLACED" hints (`List`, `Add`, `Archive`, `Unarchive`, `Rename`: callers in `identity.code`) are the module's own provider asking the setting: a false positive, not a trapped concept.
- `identity.code.Default` (16): 0 name, 0 shape, **8 long**: `Change` 30, `Create` 26, `Archive` 23, `SetDefault` 23, `Rename` 23, `IIdentity.Default` 19, `Make` 19, `Unarchive` 19. See finding 3.
- `Identity` (14): `PublicKey` "compound (Public·Key)" and `op_Equality`/`op_Inequality` flagged as compound: the operators are a false positive; `PublicKey` is the plang-visible name (kept).
- `ui.code.Fluid` (11): **`Render` 167 lines**, `CallGoal` compound (Call·Goal). A file this branch touched (`Memory`, `Read`, the template instance): by the boy scout rule both are the branch's to fix or to name as parked in `obp-cleanup.md`; `Render` is a long method that holds the whole render choreography (not changed by this review's commits).
- `variable.list.system.this` (3): `Names` flagged PLURAL → `Name`.

## Sweep (5bdb0d18b)
Modules 1 red, 1518 total: the baseline `ATeachingFileThatCantBeRead_…` (root ignores chmod 000); Types, Wire, Data, Generator, Runtime green. `plang --test` 324 / 323 pass / 0 fail / 1 skipped. Bench not run: load 14 (rule: under 3).
