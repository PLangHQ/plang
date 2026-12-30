# encryption: coder's summary

**Version:** stage 1, at 7fb9a0711. The plan is `.bot/encryption/architect/plan/start.md`.

## What this is

The app gets encryption keys of its own: made, renamed, archived, listed, and saved so they can be read for years. `encrypt` and `decrypt` still refuse; they are stage 2. The same stage stops an identity's name from crossing between apps.

## What was done

- **The lock** (`PLang/app/module/crypto/code/ILock.cs`, `None.cs`, `module/crypto/setting/this.cs`): closes a key's secrets when the key is made and is asked for by name alone (`[Named]`, `module/code/NamedAttribute.cs`), so it has no default and `code.setDefault` refuses one.
- **One class for named things** (`module/setting/named/this.cs`, `INamed.cs`, `code/this.cs`): what the identities' setting and its provider held. `identity` and `key` derive from it. It reads its rows itself (`Load`); before, identity's were read only as a side effect of checking who signed the row.
- **The key** (`module/crypto/type/encryption/key/this.cs`, `pair/this.cs`, `serializer/Reader.cs`; `module/key/setting`, `module/key/code`): an id, the pair's kind (`xwing-11`), the public half, two secrets as the lock closed them, the lock's name, when it was made. The secrets are held closed in memory too, so saving the list again never locks one anew.
- **Names from outside** (`module/identity/type/identity.cs`, `module/identity/serializer/Reader.cs`): a record is read as its read's view shows it. The store gives all of it, anything else the public key. The reader is eager, so a signature over a name doesn't hold. One that arrives has an empty name.
- **The permission question** is as it was before the branch: it names the app by its folder (rule 18 is out).

## What is left

- `AnIdentityComesBack.test.goal` changed, so its `.pr` is plang-builder's to build; it is stale until then.
- The review of stage 1, then `./dev.sh full` on the last commit.
- Stage 2. `trace-3-the-data-says-it.md` has one question to settle first: a layer that arrives and stays closed.

## Code example

```csharp
// both the app's identities and its keys
public sealed class @this : global::app.module.setting.named.@this<Key>

// a name is kept, never sent
[LlmBuilder, Store] public string Name { get; init; } = "";
```
