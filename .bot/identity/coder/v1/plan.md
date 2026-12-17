# identity — coder v1: stage 1, the Identity answers for itself

Source: `test/plan/identity/start.md` (stage 1 + its demolition list), decisions 35–48, 66–69, 72–73 in
`.bot/identity/architect/summary.md`. expected.md is Ingi's and is not read.

## What changes

1. **Identity** (`module/identity/type/identity.cs`)
   - `Order` compares by public key, ordinal, with an Identity or a text read as a key (`Create`); `Rank` 120.
   - `Made`, `IsDefault`, `IsArchived`, `Public()` go. The private key is no written member (69): held in memory,
     answered by `Key(context)`, loaded on its first ask from the identity code's key row.
   - The app's selected identity: born with the context it loads in, it loads itself on its first use from the identity
     code's `Default(context)`; `Load(stored)` makes it take a stored one now, or load again on its next use (null).
2. **The identity list** (`module/identity/type/list.cs`): a list of identities, the first the one the app signs as,
   its `Archived` inside; `Contains` per identity compare.
3. **Key row** (`module/identity/key/setting/this.cs`): the private keys by public key, an own row beside the identities.
4. **IIdentity / Default**: `Get/Create/Archive/Unarchive/SetDefault/Rename/Export` lose `Async`; `List(context)`,
   `Default(context)`, `Key(identity, context)`; `LoadAll`, `Current`, `GetOrCreateDefaultAsync` go. `IContext action`
   that reads only `.Context` → `context`. `:31` goes; `:74/:175/:216` make the System's identity load again.
   The archived ones move from a flag to the setting's archived list.
5. **Reader**: the identity reader reads `name`, `publicKey`, `created` only.
6. **Actor**: `Identity { get => _identity ??= Role.Identity(this); set; }`; `DefaultIdentity` goes. System's role
   answers the selected identity (loads nothing); a User's none.
7. **System variables**: `variable/list/system/` — one class per variable, a system list with one member each,
   `this[name]`, `All`; `%Identity%` = `context.Actor.Identity`, `%MyIdentity%` = the System's.
8. **IsOwn ×2, resume**: the identity list's `Contains` (+ `Archived` for the IsOwns).
9. **ISigning / Ed25519**: `Sign(action, identity)`, `Verify(action)`; the two primitives leave the interface.
   The sign action, Wire and the snapshot save hand the System's identity.
10. **Executor + test runner sub apps**: `user.Identity = system.Identity`.

## Tests (each red without the stage)

- plang: `test/plan/identity/app/variable/system/IdentityIsMyIdentityLocally.test.goal`.
- C#: identity compare (key, case, text either side); a User with none is empty and not MyIdentity; a step holding
  %MyIdentity% can't write its key in any view; the System's identity is not read at start, first sign loads it and the
  first row is signed by the made key; an archived identity's settings row still reads, its snapshot doesn't resume.
- Existing tests pinning removed members are rewritten or removed, each listed in the report.

## Baseline

`baseline-tests.md`.
