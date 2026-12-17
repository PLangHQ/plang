# identity — coder summary

**Version:** v1 (stage 1 of `test/plan/identity/start.md`)

## What this is

Stage 1 of the identity plan: the Identity answers for itself. Before it, `%Identity%` fell back to the app's own key
when the User had none (so an unsigned caller passed `if %Identity% is %MyIdentity%`), an identity compared by
reference (`%MyIdentity% == %MyIdentity%` was false), its private key was a `[Store]` member (so every Store-view write
of the signing identity carried it), and archived/default were flags on each identity.

## What was done

- **Identity** (`PLang/app/module/identity/type/identity.cs`): compares by public key, ordinal, with an identity or a text
  read as a key (`Order`, `Create(raw, type)`), ranks 120 (above text). `Made`, `IsDefault`, `IsArchived`, `Public()`
  and the `PrivateKey` member are gone: the key is held in memory, answered by `Key(context)`, loaded on its first ask
  from the key row. The app's selected identity (`Identity(type, actor)`) loads itself from the identity code's
  `Default` on its first use; `Load(stored)` makes it take one now, or load again (null).
- **Key row** (`module/identity/key/setting/this.cs`): the private keys by public key, an own (signed) row.
- **Identity list** (`module/identity/type/list.cs`): the identities in use, first the default, `Archived` inside.
  Stored as the identity setting's two lists, `Identity` and `Archived`; `setting.List(context)` builds the list.
- **IIdentity / Default**: no `Async` names; `List(context)`, `Default(context)`, `Key(identity, context)`;
  `LoadAll`/`Current`/`GetOrCreateDefaultAsync` gone; set default, a new default and renaming the default make the
  System's identity load again; a first make is held by the System's identity before its rows are saved.
- **Actor** (`actor/this.cs`, `actor/role/*`): `Identity` is set by the start, else the role answers (System: the
  selected identity; User: none). `DefaultIdentity` gone. The code origin's `Identity` answers none.
- **System variables** (`type/item/variable/list/system/`): one class per variable; the list holds one member each,
  `this[name]`, `All`. `%Identity%` = `context.Actor.Identity`, `%MyIdentity%` = the System's.
- **IsOwn ×2, resume**: the identity list's `Contains` (the IsOwns also its `Archived`).
- **Signing**: `ISigning.Sign(action, identity)` / `Verify(action)`; the primitives are private to Ed25519. The sign
  action, the wire and the snapshot save hand the System's identity.
- **Executor and the test runner's sub apps**: `User.Identity = System.Identity`.
- Tests: `IdentityAnswersForItselfTests` (7, new), ~30 test files migrated, surface golden re-pinned (47, 69).
- plang: `test/plan/identity/app/variable/system/IdentityIsMyIdentityLocally.test.goal` — not built (no decider key).

## Code example

```csharp
// actor/this.cs
public Identity? Identity
{
    get => _identity ??= Role.Identity(this);
    set => _identity = value;
}

// identity.cs
protected override ValueTask<Comparison> Order(item item, context context)
{
    if (Create(item, Type) is not { } identity) return new(Comparison.Incomparable);
    var c = string.CompareOrdinal(PublicKey, identity.PublicKey);
    ...
}
```

## Next

The codeanalyzer reviews stage 1; then stage 2.
