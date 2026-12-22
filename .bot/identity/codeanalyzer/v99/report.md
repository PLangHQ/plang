# v99 — 8f3bd366a (decision 200: a signature's time and nonce are the machine's)

Verdict: **FAIL (coder), small.** The expiry, the replay window and the nonce are pinned and red when broken or put back on `%NowUtc%` / `%GUID%`; the signing time itself is not.

## 1. Is anything else a permission or a signature is judged by settable by the program?
By reading, no. `NowUtc` and `GUID` are named in C# only by their own definitions and a comment (`variable/list/system/nowutc.cs`, `guid.cs`, `identity.cs:93`); no other `context.Variable.Get(...)` runs in `permission`, `signing`, `identity`, `crypto`, `signature`, `actor` or the path gate. The permission check and `Authorize` read no setting (`Setting.Get<` finds none in `module/permission` or `item/path`; `AskedByOs` takes nothing of the actor's settings). What remains, and is the reader's own policy, not a permission's: `signing.setting.expiry` (the window of a signature arrived live), `.nonce` (a read step's `ignore nonce`), `.hash`; a stored or held permission carries the giver's signed `Expires`, no window. A program can also clear its own `nonce:` cache row; that is a program replaying to itself, not a boundary. Not traced: an app that ships its own `ISigning` code (decision for Ingi).

## 2. Mutations (my own worktree at 8f3bd366a, each reverted, tree clean)
- `Expired` read `%NowUtc%` again → `AHeldPermission_WhoseSignatureEndsMidRun_StopsCounting_WhateverNowUtcIsSetTo`, `AStoredPermission_PastItsEnd_IsRefused_WhateverNowUtcIsSetTo` red.
- the nonce's remembered time read `%NowUtc%` again → `AWireSeenOnce_IsAReplay_WhateverNowUtcIsSetTo`; the nonce read `%GUID%` again → `TwoSignatures_AfterGuidIsSet_HoldTwoNonces` (both red, together in one build).
- `Expired` never true → `AnExpiredPermission_DoesntCount` and the two above red; the nonce remembered 1 ms → `TheNonce_IsRememberedForTheWindow`, `TheSameWire_DecodedTwice_IsReplayTheSecondTime`, `TheSameWire_DecodedAtOnce_ArrivesOnce` and others red; a nonce of `Guid.Empty` → `TwoSendsOfOneUnsignedData_CarryTwoNonces`, `TwoSignatures_…`, `ALiteralSignedTwice_IsTwoSignatures…` red; `LiveRead_EndsTheSettingsWindowAfterCreated` red.
- **Not red: `Sign`'s `now` (the signature's `Created`, and `Expires = now + duration`) read from `%NowUtc%` again.** 7 classes green (PermissionCheck, ArrivedSignature, SignatureExpiry, VerifyAction, PlangFileRead, ReadIgnoreNonce, ArrivedNonceNotBurned). Decision 200 says created and expires are .NET's; no test sets `%NowUtc%`, signs, and reads `Created` / `Expires` back.
- The identity's `Created` (`identity/code/Default.cs:181`) set to `DateTimeOffset.MinValue`: `IdentityHandlerTests` green (the other identity classes were not run with it).

## 3. Finding
`Sign`'s time is unpinned against the program: add one test that sets `%NowUtc%` far from the machine's (the new `SetNowUtc`), signs with an `Expires`, and asserts `Created` is the machine's and `Expires` is `Created + duration`. Exploitability is low by reading (a permission is signed by the giver's System in the giver's context, which the asking program doesn't touch), but the commit's own claim is untested.

## Cost
Not benched. The signing path loses two variable lookups and their conversions per signature, so a hair less is what I'd expect too.

## Tests read
`Earlier` re-signs a copy with the signer's key, `Created − ago`: its signature is good and it sits nearer its end, which is what the rewritten expiry tests need. Three tests wait for a signature's real end, up to 3 s each, polling every 100 ms.
