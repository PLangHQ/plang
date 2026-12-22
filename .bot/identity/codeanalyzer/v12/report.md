# codeanalyzer v12 — f939eb889 (decision 101: the identity actions ask no consent), reviewed at f939eb889

Patterns: 11 (nothing waits on a person), 12 (one door). Files read whole: `identity/code/Default.cs` (diff + the door), the removed and the kept tests.
Verdict: **PASS**.

## Checks
- `Default.cs`: `Consent` and the door's `ask` are gone; the two doors are `Change(context, name, Func<setting, Identity, error?>)` (by name) and `Change(context, Func<setting, Task<data<Identity>>>)` (general); the gate is now → copy → change → failed/untouched exit → save (`Default.cs:187-215`). Nothing inside it waits on a person; the comment says so. The "app's own default asks no one" special case (`string? ask` null) is gone with the mode-in-a-null I noted in v11.
- Nothing else refers to consent: `grep -i "consent|identity:|Permission.Ask"` over `PLang/app/module/identity`, the identity tests and `Shared/Testing.cs` finds none; `os/system/modules/identity`, `os/system/type/identity` and the identity docs under `Documentation/v0.2`/`Runtime2` have no mention of an identity consent or the y/n prompt. `Consenting()` is not referenced anywhere (`grep` over PLang, PLang.Tests, PlangConsole, Tools).
- No other `Permission.Ask` caller changed: the commit touches `PLang/app` in `Default.cs` only; the remaining callers are `path/this.Authorize.cs:46` and `path/file/this.Operations.cs:508`. `CannedAnswerChannel` is still used by 9 other test files, so the removal of `Consenting()` left it in use.
- `AskAnswerTests` keeps what it is for: "the actor's consent is its own answer, from its input; a step can't answer the gate's question for it": `ABindingOnTheInputsAsk_DoesNotAnswerARead`, `AStepSettingTheAskAnswer_IsStillAskedForARead`, `…ForACopy` (3 cases; the class doc no longer names the identity create). The identity-create cases were the same rule asked through a second caller; the rule is still pinned through path reads.
- Tests removed: `IdentityPrivateKeyLeakTests.Create_WithoutTheActorsYes_IsRefused` and two `AskAnswerTests` cases: Runtime 1519 → 1516, exactly the three.
- The as-asked/untouched pin holds by mutation (announced, reverted): the untouched-copy guard cut (`Default.cs`) → `AChangeAsAskedAlready_WritesNoRow` red (the earlier setter-early-return mutation, v11, is unaffected by this commit).

## OBP, `Default.cs` whole (ObpScan: 16 members, 0 name, 0 shape, 4 long: `Change` 30, `Create` 20, `IIdentity.Default` 19, `Make` 19)
- Notes only: the by-name `Change` wraps four sync changes in `Task.FromResult` lambdas (the general door is async for `Make`): a sync door taking `error?` would drop it; `Create` and `IIdentity.Default` share the tail "make a key, add it to the copy, answer it" (`Make` → `Add(identity, first)` → `Ok`): one shared member would hold it. Neither is new.

## Watch for the tester/security (not a finding)
With consent gone, nothing asks before an identity action runs: `SetDefault` changes who the app signs as, `Create`/`Rename`/`Archive` change the app's identities. Decision 101 says what code may run is the access gate's (stage 4); until that lands, the identity actions run for whichever actor reaches the step (a server's remote caller included). Export stays refused (`ExportWaitsForCriticalActions`). Recorded so the gap between this commit and stage 4 is a known one.

## Sweep
Modules 1 red (the baseline `ATeachingFileThatCantBeRead_…`), 1519; Types, Wire, Data, Generator green; Runtime green (1516). `plang --test` 324 / 323 pass / 0 fail / 1 skipped. Bench not run: load 13 (rule: under 3).
