# encryption: coder's summary

**Version:** stage 1, at d39f7147b. The plan is `.bot/encryption/architect/plan/start.md`.

## What this is

The app gets encryption keys of its own: made, renamed, archived, listed, and saved so they can be read for years. `encrypt` and `decrypt` still refuse; they are stage 2. The same stage stops an identity's name from crossing between apps.

## What was done

- **The lock** (`PLang/app/module/crypto/code/ILock.cs`, `None.cs`, `module/crypto/setting/this.cs`): closes a key's secrets when the key is made and is asked for by name alone (`[Named]`, `module/code/NamedAttribute.cs`), so it has no default and `code.setDefault` refuses one.
- **One class for named things** (`module/setting/named/this.cs`, `INamed.cs`, `code/this.cs`): what the identities' setting and its provider held. `identity` and `key` derive from it. It reads its rows itself (`Load`); before, identity's were read only as a side effect of checking who signed the row.
- **The key** (`module/crypto/type/encryption/key/this.cs`, `pair/this.cs`, `serializer/Reader.cs`; `module/key/setting`, `module/key/code`): an id, the pair's kind (`xwing-11`), the public half, two secrets as the lock closed them, the lock's name, when it was made. The secrets are held closed in memory too, so saving the list again never locks one anew.
- **Names from outside** (`module/identity/type/identity.cs`, `module/identity/serializer/Reader.cs`): a record is read as its read's view shows it. The store gives all of it, anything else the public key. The reader is eager, so a signature over a name doesn't hold.
- **The permission question** (`os/system/permission/HandlePermissionDenied.goal`) shows the asker's public key. Its `.pr` is plang-builder's to build.

## What is left

- The `.pr` above; `TheQuestion_ShowsTheAskersPublicKey` is red until then.
- Tests that say the opposite of rules 17 and 18, for the architect to decide: `Identity_Name_HasOut`, `Sensitive_IdentityData_PrivateKeyExcluded` (its last line), `AnIdentity_InText_IsItsPublicKey_InJson_ItsNameAndKey`, `AnIdentityComesBack.test.goal`, and, once the `.pr` is built, `TheQuestion_NamesTheAppByItsWholeFolder_NeverByItsKeyOrTheNameItChose`.
- Stage 2.

## Code example

```csharp
// both the app's identities and its keys
public sealed class @this : global::app.module.setting.named.@this<Key>

// a name is kept, never sent
[LlmBuilder, Store] public string Name { get; init; } = "";
```
