# identity — coder v5: decisions 87, 89, 90, the v4 review's fixes, and 88's test

86 was built, then dropped whole by Ingi's 89 (its signer open loaded path-backed values on every sign-if-missing
write; check 8 showed the stand-in's failure stuck on the shared Data). Nothing of 86 is in the commit.

## 89 — no stand-in for the app's identity
- `variable/list/this.cs` `Get`: `Find`, then `_system.Ask(name, _context)` for the asked names, then NotFound.
- `variable/list/system/this.cs` `Ask`: `%MyIdentity%` asks the System actor's identity, `%Identity%` the asker's actor's. Each read answers a new Data in the asker's context, never held; a failed read is that read's alone.
- `actor/this.cs` `Identity(context)` replaces the stored property. Its role answers: `role/system.cs` asks the identity code's Default (the only place it is asked); `role/user.cs` answers none.
- Gone:
  - `module/identity/type/self.cs`
  - the `myidentity` and `identity` cells
  - 81's line in `computed.Value`
- `GetAll` / `All` no longer list the two asked names, because a sync walk can't ask. `.list` and `Contains` still name them.

## 90 — a local start sets no identity on the User
- `Executor.cs:46` and `test/list/this.cs:187` go.
- `IdentityIsMyIdentityLocally.test.goal` becomes `IdentityIsNoneLocally.test.goal` (built, read, passing).

## 87 — the signer works out who signs, once
- `sign.Identity` (internal `Identity?`).
- `ISigning.Sign(sign)`: Ed25519 and TestSigning use the named identity, else ask `System.Identity(context)` once.
- The lookup is gone from sign.cs, this.Snapshot.cs and wire/kind/plang.
- `setting.Signer` answers `Identity?`, and Save hands it on.
- `Default` asks as the System.
- The fixture provider DLLs are rebuilt.

## Review fixes
- `Created` is a plang datetime; the hand reader is gone; rename copies the identity itself.
- The two old `.pr` tests are in the guard shape.

## 88 — a failure is not a value to keep (test only)
- `AFailedUseTests.AVariableWhoseUseFails_IsReadAgainAtItsNextUse`: red. The chain is in the report.

## Store
- `test/.data/setting` (written before 83, holding a row of the removed key setting type) is deleted, per the plan's "a .data written before this branch is deleted".
- Robustness (one orphan row stops every start with a .NET exception) is with the architect, the codeanalyzer and Ingi.
