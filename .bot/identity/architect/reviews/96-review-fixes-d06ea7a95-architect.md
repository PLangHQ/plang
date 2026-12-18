# d06ea7a95 (88's review fixes, decision 96) and the coder's setting-owner proposal: my read, before the codeanalyzer's

## The fixes

- Fluid: `Read`, `Liquid`, `Plang` are the template's instance members; `Ordered`, the strategy and its accessor, `Memory` and `Item` hold the template (`Fluid.cs:47,266,286,311,327`). No static left. The accessor answers `?? NilValue.Instance`. Matches the review.
- 96: `myidentity`/`identity` `Read` are one line each, no copy, no name. `Default(asker)` (`Default.cs:225-246`) reads and writes as the System and answers `asker.Ok`; `Settle` and Create's empty-store branch are gone.
- **82 still holds:** the row is signed by the copy's own first identity through the setting's `Signer` (`setting/this.cs:28-29`), which the settings' save asks; `Settle` never signed. The doc at `Default.cs:223` now says so.
- Nit: on a failed make, `Default` answers `made` (`:240`), born in the System's context; every other answer of that door is the asker's.

## The coder's proposal: the identity setting answers for its identities

Pattern 8 (the value answers) and 12 (one member on the element). `Default.cs` holds eight private helpers that each take a bare `setting.@this` and a context and work on its two lists from outside (`InUse`, `Archived`, `Identities`, two `Find`s, `At`, `First`, `Store`, `:278-332`): stray helpers, and a split lifecycle (read the setting, copy its lists into `List<Identity>`, change them, `Store` a copy) repeated in each of the five actions. The setting already answers three questions about its identities (`List`, `Signer`, `IsOwn`). I agree with the owner.

The shape I'd expect, a sketch:
- On the setting (`module/identity/setting/this.cs`), NEW: its first identity; one by name, in use or archived; and each change answered as its next copy (the served instance is read-only, `Default.cs:322-323`): a copy with one added (first or last), one archived, one restored, one renamed, one made the first.
- The code keeps what is its own: the one-at-a-time `Change`, `Consent`, `Make`, and the save through the System's settings.
- Each action: consent, then inside `Change`: the setting as it is now → its next copy, or why not → save → the identity.

Module-owned, not locked. `Default.cs` is a file this branch touches, so the boy-scout rule puts it here; its size makes it Ingi's call whether it is this branch's.

## Compared with the codeanalyzer's (v7, 6c62a81fb)

- **Both:** the failed make at `Default.cs:240` answers in the System's context. **Only its:** the failed save at `:243` (`From(result)`) does too; I missed it. Its verdict FAIL on the pair; sent to the coder with the fix (`asker.Error<Identity>(…Error!)`, whole).
- **82:** the same chain (`Default.cs:239` → `:242` → `:331` → `actor/setting/this.cs:218,234` → `setting/this.cs:28-29`), pinned by `IdentityAnswersForItselfTests…:138` and `FirstIdentityTests…:7`. **Only its:** no test makes the first identity through `identity.create` on a fresh app; sent to the coder.
- **The proposal:** both agree on the owner (patterns 8, 12). **Only its:** "the first in use" is answered twice (`Default.First` `:278` and `setting.Signer` `:28`), and `Signer` becomes `=> First(context)`; names for the members (`First`, `Find`, `Rank`, and one copy per change: `Added`, `Retired`, `Restored`, `Named`, `Chosen`); a new `identity.list` type is ruled out (a flat copy of the two `[Store]` members). **Only mine:** none beyond its.

## The v7 fix (71189531f): PASS (codeanalyzer v8, c1833fe24)

Both failure arms of `IIdentity.Default` answer the asker, the error whole; the 82 pin `IdentityErrorPathTests.AFreshApp_CreateMakesTheFirstIdentity_ItsRowSignedByIt` reads right. Its mutation (`Signer => null`) overflows the stack instead of failing the assertion: with no signer the save asks the app's identity, whose make saves again. In production the copy being saved always holds its first identity when the store is empty, so the loop can't start; noted so such a red isn't read as an assertion failure.
