# encryption: coder's summary

**Version:** stage 1, with the fixes of codeanalyzer's review (`.bot/encryption/codeanalyzer/v1/report.md`, decisions 23 to 26). The plan is `.bot/encryption/architect/plan/start.md`.

## What this is

The app gets encryption keys of its own: made, renamed, archived, listed, and saved so they can be read for years. `encrypt` and `decrypt` still refuse; they are stage 2. The same stage stops an identity's name from crossing between apps.

## What was done

- **The lock** (`PLang/app/module/crypto/code/ILock.cs`, `None.cs`, `module/crypto/setting/this.cs`): closes a key's secrets when the key is made and is asked for by name alone (`[Named]`, `module/code/NamedAttribute.cs`), so it has no default and `code.setDefault` refuses one.
- **One class for named things** (`module/setting/named/this.cs`, `INamed.cs`, `code/this.cs`): what the identities' setting and its provider held. `identity` and `key` derive from it. It reads its rows itself (`Load`); before, identity's were read only as a side effect of checking who signed the row.
- **The key** (`module/crypto/type/encryption/key/this.cs`, `pair/this.cs`, `serializer/Reader.cs`; `module/key/setting`, `module/key/code`): an id, the pair's kind (`xwing-11`), the public half, two secrets as the lock closed them, the lock's name, when it was made. The secrets are held closed in memory too, so saving the list again never locks one anew.
- **Names from outside** (`module/identity/type/identity.cs`, `module/identity/serializer/Reader.cs`): a record is read as its read's view shows it. The store gives all of it, anything else the public key. The reader is eager, so a signature over a name doesn't hold. One that arrives has an empty name.
- **The permission question** is as it was before the branch: it names the app by its folder (rule 18 is out).

## What the review changed

- **A record is a key only with a public half** (1 and 8): a known kind, base64url, 1,216 bytes. `key.Wrong` says what is wrong, for every record, a program's, an arrived one and the store's. The standard alphabet reads as the same key. A null `publicKey` is none, for an identity too.
- **A text is a key's name only in a view that shows `Name`** (2): the store and a snapshot take it, any other view refuses it (`key.IsNamed`). A key held by its name alone writes itself as that name there, and stops the write anywhere else.
- **A key in a snapshot is written whole**, so a run that goes on later holds the same one. It was written as its public half alone, which read back as a name.
- **The only one in use is never archived** (3), by force either, a key or an identity.
- **The rows are read once for a setting** (4), by the first asker: an identity's ask is 1,480 bytes, 2,280 before (`NamedTests`).
- **`Archived` is one property on the shared base** (6); `NotInUse` is gone.

## What is left

- Stage 2, when Ingi has answered. `trace-3-the-data-says-it.md` has one question to settle first: a layer that arrives and stays closed.

## Code example

```csharp
// both the app's identities and its keys
public sealed class @this : global::app.module.setting.named.@this<Key>

// a name is kept, never sent
[LlmBuilder, Store] public string Name { get; init; } = "";
```
