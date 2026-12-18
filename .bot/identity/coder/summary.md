# identity — coder summary

**Version:** v5 (decisions 87, 89, 90, the v4 review's fixes, 88's test; 86 dropped)

## What this is
Who is this app? `%MyIdentity%` is now asked at each read: the variable store answers it fresh, as a new Data holding the identity itself, from the System actor's identity (the identity code's default). There is no stand-in object that "points" at the identity. `%Identity%` is the asking actor's identity: none for a user, including a local start. A signer works out who signs in one place.

## What was done
- **89:**
  - `type/item/variable/list/this.cs` `Get` → `Find`, then `system.Ask`.
  - `variable/list/system/this.cs` `Ask` (MyIdentity / Identity).
  - `actor/this.cs` `Identity(context)`, answered by `actor/role/system.cs` (asks `IIdentity.Default`) and `role/user.cs` (none).
  - Removed `module/identity/type/self.cs`, `variable/list/system/{myidentity,identity}.cs`, and 81's line in `type/item/computed.cs`.
- **90:** `PLang/Executor.cs` and `app/test/list/this.cs` no longer set the User's identity. `test/plan/identity/app/variable/system/IdentityIsNoneLocally.test.goal` replaces IdentityIsMyIdentityLocally.
- **87:**
  - `module/signing/sign.cs` `Identity` (internal).
  - `ISigning.Sign(sign)`; `Ed25519` asks `System.Identity(context)` when none is named.
  - `this.Snapshot.cs` and `wire/kind/plang/this.cs` only say what to sign.
  - `type/item/setting/this.cs` `Signer` → `Identity?`; `actor/setting/this.cs` hands it.
  - `IIdentity.Default` asks as the System.
  - TestFixtures providers are rebuilt into `PLang.Tests/Shared/Fixtures/dlls`.
- **Review fixes:**
  - `Identity.Created` is a plang datetime; `module/identity/serializer/Reader.cs` is removed (the identity reads by its tags).
  - Rename copies the identity itself.
  - The old `.pr` tests are guards.
- **88:** the test `PLang.Tests/Runtime/App/Data/AFailedUseTests.cs` is committed red. Its chain is in the report.

## Code example
```csharp
// variable/list/this.cs: an asked system variable answers last, fresh at each read
public async ValueTask<data.@this> Get(string name)
{
    if (string.IsNullOrEmpty(name)) return _context.NotFound(name ?? "");
    return Find(name) ?? await _system.Ask(name, _context) ?? _context.NotFound(name);
}
```

## Open
- `GetAll` (sync) no longer lists `%MyIdentity%` / `%Identity%`, so `ui`'s Fluid templates (`module/ui/code/Fluid.cs:183`) don't see them.
- A stored row of a type the app doesn't hold stops every start with a .NET exception (`type/reader/Record.cs:37`). This is with the architect.
- 88's fix (a failed use stamps the variable's Data and narrows it to null).

## Next
The architect decides 88; the codeanalyzer reviews the branch.
