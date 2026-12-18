# codeanalyzer v8 — 71189531f (v7 fix, merged c06c64732), reviewed at c06c64732

Patterns: 12 / the answer is the asker's (96); the pin for 82.
Verdict: **PASS**.

## v7 finding: fixed
`Default.cs:240` `return asker.Error<Identity>(made.Error!);` and `:243` `return asker.Error<Identity>(result.Error!);`: the error whole, answered in the asker's context, as the success arms. No `data.@this<Identity>.From` or bare `return made;` left in `IIdentity.Default`.

## The 82 pin: `IdentityErrorPathTests.AFreshApp_CreateMakesTheFirstIdentity_ItsRowSignedByIt` (:194)
Reads right: `identity.create` on a fresh app; one identity in the setting; it is the app's default (`_app.Identity().PublicKey == first.PublicKey`); the row the recording data source saw (`recording.Written[system.Row(setting.Path)]`) has `Signature.Identity == first.PublicKey`.
Mutation (announced, reverted): `module/identity/setting/this.cs:29` `Signer` → `=> null` (the row signed by the app's identity instead). Result: the test process **aborts with a stack overflow** (`Stack overflow` in `/tmp/devsh_Modules.log`; the whole Modules run dies, no summary): the app's identity asks `Default`, whose save asks `Signer` again. So the test cannot pass under that mutation, but it does not go red cleanly: it takes the run down. A mutation that gives a row signed by *another* identity (not a null) I could not write without editing the test; the assertion itself (`Signature.Identity` equals the new identity's key) is the direct check. Not a finding; noted so nobody reads "red" as an assertion failure.

## Sweep (c06c64732)
Modules 1 red: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (the baseline: root ignores chmod 000), 1514 total (the new test is in); Types, Wire, Data, Generator, Runtime green. `plang --test` 324 / 323 pass / 0 fail / 1 skipped. Bench not run: load 17 (rule: under 3).
