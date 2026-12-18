# identity — coder summary

**Version:** v6 (the v5 review's fixes and decision 93, on top of v5: decisions 87, 89, 90, the v4 review's fixes, 88's test; 86 dropped)

## v6, after the v5 review
- The ui render's Fluid model asks the memory each name a template reads, when it reads it (`module/ui/code/Fluid.cs` `Memory`). `variable.list.GetAll()` is gone (decision 93), and the surface golden is re-pinned.
- Every system variable is its own class under `type/item/variable/list/system/` (`variable` base: `Called`, `Read(context)`). One array, one door (`Ask`). `Find` no longer reaches the system.
- `Ed25519.Sign` uses a named identity as it is.
- The fixture DLLs are confirmed built from `TestFixtures/` source.
- Stage 8 (91 and 88) is traced, not built. The chains are with the architect.

```csharp
// system/myidentity.cs: the System's answer whole, as the asker's own Data under its name
var answer = (await context.App.actor.list.System.Identity(context)).Copy(context);
answer.Name = Called;
return answer;
```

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
- A stored row of a type the app doesn't hold stops every start with a .NET exception (`type/reader/Record.cs:37`). This is with the architect.
- 88's fix (a failed use stamps the variable's Data and narrows it to null).

## Next
The architect decides 88; the codeanalyzer reviews the branch.
