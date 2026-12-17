# identity — coder summary

**Version:** v4 (decisions 81–83; 84 was dropped by 85)

## What this is
Who is this app? There is one answer: the identity code's `Default`, read from the app's own identity row. `%MyIdentity%` is a pointer (`Self`) that asks the identity code each time it is used, so `set default identity` is seen at once everywhere. The identity row signs itself, and the private key lives on the identity (`Secret`), saved with it in one row. A failed change leaves everything as it was.

## What was done
- `PLang/app/module/identity/type/self.cs` (new): the pointer. `identity.cs` holds `Secret` and answers its public key as its `Key`.
- `module/identity/code/Default.cs`: copy-on-change, the renamed identity, one save per change; the key row and `Keep` are gone.
- `type/item/setting/this.cs`: the `Signer` virtual. `module/identity/setting/this.cs`: its own override. `actor/setting/this.cs`: Save signs each row.
- `module/signing/code/Ed25519.cs` signs with `Secret`. `sign.cs`, `this.Snapshot.cs` and `wire/kind/plang/this.cs` ask the identity code.
- `type/item/computed.cs`: Value answers through the computed answer.
- Roles and actor hold an item for their identity.
- Fixes:
  - `module/identity/serializer/Reader.cs` now reads `secret`.
  - `data/this.cs` `DynamicData.Copy` keeps a handed signature.
- Removed: `module/identity/key/setting/this.cs`.
- The core surface golden is re-pinned for 83.
- Tests are listed in `v4/plan.md`.

## Code example
```csharp
// %MyIdentity%: a pointer that asks at every door
public override async ValueTask<item> Value(data data)
{
    var target = await Target(data.Context);          // code.Default(System.Context) in the asker's app
    if (target.Peek() is Identity identity) return identity;
    data.Fail(target.Error!); return data.Empty;
}
```

## Open
- The identity lookup is repeated in four places: Self.Target, sign, snapshot and the wire.
- The identity's hand reader stays: the tag read can't make `Created` (a CLR DateTimeOffset) from a string. Making `Created` a plang datetime would let it go.
- A signed copy of `%MyIdentity%` holds the pointer, so its value follows a later set default.

## Next
The codeanalyzer reviews the branch.
