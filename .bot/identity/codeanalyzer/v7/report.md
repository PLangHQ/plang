# codeanalyzer v7 — d06ea7a95 (88's review fixes + decision 96), reviewed at d06ea7a95; and the view on the Default.cs proposal

Patterns: 12 (one question, one answer, on the element), 8 (the value answers), stray helper / no statics, late stamp.
Verdict: **FAIL** (one finding, small; the coder's).

## The 88 review fixes (Fluid.cs): done
- `Read` (:76), `Liquid` (:67), `Plang` (:62) are instance members of `Fluid`; `Ordered` (:47) takes `template`; accessor, `Memory` and `Item` hold it (`new Item(this, …)`); the json and text filters ask `Plang` too. `grep static Fluid.cs` finds none. `GetAsync` answers `?? NilValue.Instance`, no `!`. The lambda is `variable =>` (`list/system/this.cs:21,24`).
- Fluid holds no state, so the one instance a run has writes nothing a shared object keeps.

## Decision 96
- `myidentity.cs` / `identity.cs`: one line each, `new(context.Actor.Identity(context))`: no copy, no stamped name: the late stamp (v6 nit 4) is gone. Done.
- `Default.cs:225-246` answers in the asker's context on the two success paths (`asker.Ok`, `asker.Error` for the setting error): done. `Settle` gone, `Create`'s empty-store branch gone (:53-56, the general path stores `[identity]`).

## Finding
1. **Pattern 12 / the answer is the asker's (decision 96), second site:** two failure arms of `IIdentity.Default` still answer a Data made in the System's context: `Default.cs:240` `return made;` (a key provider failure; `Make` was handed the System context) and `:243` `data.@this<Identity>.From(result)` (the save's failure; `result` is the System setting's). The asker gets a Data bound to another actor's context, where the success arms hand it its own. Same shape as the arms the commit fixed. Fix: `asker.Error<Identity>(made.Error!)` and `asker.Error<Identity>(result.Error!)` (the error whole, not cracked), or the identity setting asks `Make` with the asker's.

## 82: the first identity's row is signed by itself
Chain: `Default.cs:225` `IIdentity.Default` → no store row → `Change` → `:239` `Make` (holds its private key) → `:242` `Store(context, setting, [identity], …)` → `:331` `System.Setting.Save(copy)` → `actor/setting/this.cs:218` `Signed(setting, row)` → `:234` `Identity = setting.Signer(_context)` → `module/identity/setting/this.cs:28-29` `Signer`: `Identity.Items(context).FirstOrDefault()?.Peek()`: the copy's own first, i.e. the identity just made, holding its key. So no store lookup, no recursion. `Create` on an empty store takes the same road (`Default.cs:55-57`, `inUse` empty then `Add`, `Store`).
Pinned by: `IdentityAnswersForItselfTests.TheFirstSign_MakesTheIdentity_ItsRowSignedByIt` (:138: the signed value's `Signature.Identity` is the identity's key; it then re-reads from a second app over the same folder, the row verifying by the key it holds) and `FirstIdentityTests.TheFirstIdentity_IsMadeOnce_ItsOwnSaveDoesntMakeAnother` (:7, one identity, no chain). Not pinned: `Create` as the very first identity of an empty store (its row signed by itself): the empty-store branch went and no test names that road. Cheap to add: `identity.create` on a fresh app, then the row's `Signature.Identity` equals the new identity's public key.

## Whole-file read, `Default.cs` (boy scout; smells older than the commit)
- **Second answer (12):** `Find(List,name)` (:307) and `Find(setting,name,context)` (:319); `First` (:278) and `setting.Signer` (`identity/setting/this.cs:28`) both answer "the first identity in use". Collapses under the proposal below.
- **Reader answers another type (value answers, 8):** `InUse`, `Archived`, `Identities`, `Find`, `At`, `First` all ask questions about the setting's two lists. The setting should answer them.
- `Setting()` returns `(setting, error)` tuples at 9 call sites, then `err != null` each time: swallowed-tuple pattern's mirror (no swallow; verbose). Not a finding on its own.
- `Store` makes a copy and casts it `(setting.@this)setting.Copy()` (:327): a setting that knows how to be copied with new lists needs no cast (below).

## The proposal for Default.cs (not built)
**Would I go that way: yes**, and the setting already holds half of it. Patterns: **12** (one question, one answer, on the element it is about) and **8** (the value answers): the identity setting (`module/identity/setting/this.cs`) is the element; `Default` is a provider that today reads the element's lists and re-derives each answer from outside. It is a module-owned type, not the locked core; `Copy()` is used already (`Default.cs:327`).
Members on `identity.setting.@this` (quoted = in code; NEW = to write):
- `Identity` / `Archived` lists (`setting/this.cs:17,20`): kept, quoted.
- `List(context)` (:23): quoted, the two as one.
- `Signer(context)` (:28): quoted; becomes `=> First(context)`.
- `First(context)` NEW → `Identity?`: the first in use (Default's `First` :278 and Signer's body, one answer).
- `Find(name, context)` NEW → `Identity?`: in use or archived, whatever case (Default `Find` :307/:319 both go).
- `Rank(identity, context)` NEW → `int` (-1 when absent): where among the in-use it is, by its own `Compare` (Default's `At` :311); 0 is the default.
- `Added(identity, first)` NEW → a setting: this one with the identity at the front or the back (Create :56).
- `Retired(identity)` NEW → a setting: out of use into archived (Archive :91-93).
- `Restored(identity)` NEW → a setting: back from archived to the end of use (Unarchive :122-123).
- `Named(identity, name)` NEW → a setting: the row replaced by the identity's clone under the new name (Rename :197-200).
- `Chosen(identity)` NEW → a setting: moved to the front (SetDefault :157-158).
Each returns a copy (the settings an actor serves are read-only; today's `Store` copy, :327-330, moves in as the one place the lists are replaced); `Default` is left with what is not the setting's: `Consent`, `Change` (the gate), `Make`, loading the System's setting (`Setting()`), and `Save(next)`: `await System.Setting.Save(next)` replaces `Store`. Every action becomes: read the setting, ask it for the next one, save it. The five `List<Identity>` copy helpers (`InUse`, `Archived`, `Identities`, the two `Find`s, `At`) go, as does `Store`'s cast. Names are single words, not verb+noun; `Rank` is the one question that is not a copy.
Alternative I would not take: a new `identity.list` type owning the lists, with the setting holding it: it moves the problem, since `Identity`/`Archived` are two `[Store]` members the store view and `IsOwn` read, and a third type (the stored form) would be a flat copy. The setting owning its own answers is the smaller move.
Risk to watch: concurrent changes (`Change`, `_make`) keep reading the setting inside the gate and asking it for the next, so a change made meanwhile is still kept (the point of the :42, :184 comments).

## Sweep and bench
At d06ea7a95: C# sweep: only `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (the baseline: root ignores chmod 000); `plang --test` 324 / 323 pass / 0 fail / 1 skipped. Bench not run: load 20 (rule: under 3).
