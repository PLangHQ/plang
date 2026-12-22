# codeanalyzer v9 — 4b3b1b764, decision 97: the identity setting answers for its own identities

Patterns: 12 (one question, one answer, on the element), 8 (the value answers; equality), repeated choreography; Pass 5 (deletion).
Verdict: **FAIL** (small: one unpinned guard; the rest are notes). Both files read whole.

## What is right
- `Default.cs` lost `InUse`, `Archived`, `Identities`, both `Find`s, `At`, `First`, `Store`, `Load`; what is left is consent, the gate (`Change`), `Make`, loading the System's setting (`Setting`) and the save. Each action: consent → inside `Change`: `now` → `Copy` → `next.Get(name)` → the change → `Save(next)`. 82 still holds: `Signer => Default` (`setting/this.cs:108`), the first identity's row is signed by the copy's own first (`IdentityErrorPathTests.AFreshApp_CreateMakesTheFirstIdentity_…`, `IdentityAnswersForItselfTests.TheFirstSign_…`).
- Names `Default`, `Get`, `Add`, `Archive`, `Unarchive`, `Rename` are Ingi's; Rename's clone-then-set-name is accepted (architect's note), and it IS pinned (below).
- A failed change leaves the served setting as it was: the lists are new on each change (`Holding`), never changed in place.

## Pins (mutations announced, reverted, tree clean)
- Rename's clone: `Rename` renames the served instance instead (`var renamed = identity;`) → `IdentityErrorPathTests.AFailedChange_LeavesMyIdentityAndTheIdentitiesAsTheyWere` goes red (1 of 20). Pinned.
- The `Default` setter's NotFound throw (`setting/this.cs:33-34`): guard cut to `value is null` → **no test red** (IdentityHandlerTests 34, IdentityErrorPathTests 20, IdentityAnswersForItselfTests 11, DefaultSwitchTests 4 all green). Not pinned, and not reachable from production: `Default.SetDefault` takes its identity from `next.Get(name)` and refuses an archived one first (`Default.cs:132-133, :143-144`). → finding 1.

## Findings
1. **Pass 5, unpinned guard:** the setter's `!Identity.Items().Contains(value)` throw (`setting/this.cs:33`) has no test. Add one on the setting itself (an identity it doesn't hold in use, and an archived one → `AppException` with key `NotFound`; a null too), or drop the branch. A setter is a place where no result can be returned, so the throw is allowed by the error rule; it only needs its pin.
2. **Repeated choreography (11/12), notes for the coder:** `Create`, `Archive`, `Unarchive`, `SetDefault`, `Rename` (and `IIdentity.Default`) each repeat: `Setting(context)` → error arm → `(setting.@this)now.Copy()` → `Get(name)`/`Missing` arm → change → `Save` → `From(saved)` arm (`Default.cs:52-63, 85-95, 112-121, 140-150, 172-180, 211-223`). The cast `(global::app.module.identity.setting.@this)….Copy()` is spelled 7 times. One `Change(context, name, edit)` (load, copy, find, `edit(next, identity)` answers `error.@this?`, save, answer the identity) would leave each action its consent and its edit. Not required by 97; the five bodies are the reason the file is still 290 lines.
3. **Names (nits):** `Holding(...)` (setting/this.cs:94) is a participle for a thing that makes a list: name it for what it is, `Of(identities)` reads `Identity = Of([...])`; `Duplicate(name)` (:103) is a verb that answers an error: `Taken(name)`; `Missing` is fine.
4. **Swallowed tuple slot, accepted:** `var (setting, _) = await Setting(context);` (`Default.cs:204`): the sibling arm in the change (:211-212) answers the error; the comment says so. Not a finding.
5. **Membership asymmetry:** "archived" is a member (`IsArchived`, :46) but "in use" is spelled `Identity.Items().Contains(x)` in `Default` setter (:33), `Archive` (:61), `Rename` (:85). See choice 2.

## The three choices
1. **Equality by the instance the setting answered (reference).** Right for what is built: every action takes its identity from `next.Get(name)` / `next.Default` on the copy it changes, so the instance is always this copy's. Not a hole today. It is a second answer to "are these the same identity": `Identity` already answers it by its public key (`type/identity.cs:59-69`, `Order`, which does not use its context), and the setting's own instances (`Get`'s doc, :40) are the only contract. A caller that passes an identity that is not from this setting (one read again from the store, one made from a key) is "not in use" though its key is held: silently Missing/NotFound. The contract is held by a doc comment alone. Suggest (not blocking): either the members take the name (`Archive(name, force)`; the setter cannot) or `Identity` answers `Equals` by its key (sync) and the setting asks `Equals`; or keep reference and pin the contract with finding 1's test.
2. **`IsArchived`:** keep. `Get` answers in use or archived, so which list it came from is a question the setting must answer; five call sites in `Default.cs` need it. Add the twin (`InUse(identity)`? not a verb: but `IsInUse`) so the three inline `Items().Contains` (finding 5) are one answer too, or write them as `!IsArchived(identity)` where `Get` has just answered (which is true in every one of them).
3. **Pre-consent check on a throwaway copy (`setting.Copy().Archive(identity, force)`, `Default.cs:78`):** the rule lives once, but it asks a change to learn if it would be refused: a whole-setting copy per call, and it depends on `Copy()` sharing the identity instances with the served setting (so `Contains(identity)` holds; `CannotArchiveDefault` in IdentityHandlerTests:408 would turn into NotFound otherwise, so it is pinned by accident). Cleaner: the rule is a question the setting answers: `Refusal(identity, force)` → `error.@this?` (NEW), `Archive` calls it first and makes the change; `Default.Archive` asks `setting.Refusal(...)` before consent. One answer, no throwaway.

## Sweep (4b3b1b764)
Modules 1 red (the baseline `ATeachingFileThatCantBeRead_…`), 1514 total; Types, Wire, Data, Generator, Runtime green. `plang --test` 324 / 323 pass / 0 fail / 1 skipped. Bench not run: load 15.

## ObpScan
Not run on the above. `Tools/ObpScan` does not load `PLang.csproj` in this environment (see the reply).
