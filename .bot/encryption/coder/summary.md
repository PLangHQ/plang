# encryption: coder's summary

**Version:** stage 2a, with the fixes of security's review (`security/v10`) and codeanalyzer's (`codeanalyzer/v4`, decision 32). Stage 1 is closed. The plan is `.bot/encryption/architect/plan/start.md`; how 2a is built is `trace-4-the-layer.md` with decision 29.

## What this is

`encrypt` closes a value for the app itself, with one of the app's keys; `decrypt` opens it. A file the app encrypted opens by itself where it is read, and `%x!encryption%` says it came encrypted. A friend's key and a password still refuse (501).

## What was done

- **The kinds** (`PLang/app/module/crypto/type/encryption/kind/`): `xchacha20-poly1305` and `aes-256-gcm`, each its own math. `encrypt`'s `Algorithm` is a choice of them.
- **The value and its layer** (`type/encryption/this.cs`, `bound/`): every field outside the closed bytes is bound into them. An algorithm the app doesn't have is only its characters, never a kind in the type list.
- **The key** (`type/encryption/key/this.cs`): closes with a key derived for one value; an archived key, or one whose lock isn't the setting's, only opens.
- **The layer's reader** (`PLang/app/data/schema/encryption.cs`): strict. Every malformed layer is one error that names nothing.
- **`Data.Encrypt`, `Decrypt`, `Encryption`** (`PLang/app/data/this.Transport.cs`): the one addition to the locked core (decision 20).
- **The opening** (`PLang/app/type/item/wire/kind/plang/this.cs`, `Opened`): only from a file or plang's store, under the app's signature or one in `%!crypto.setting.trust%`.
- **A closed value that arrived** is a layer only under the signature it came with. A change, a new signature by the app (`identity.cs`, before the hash) or a literal makes it a value inside a `data`, which never opens by itself.
- **A dump** shows how an opened value was encrypted, not what is in it.

## What the reviews changed

- Signing an arrived closed value and saving it wrote the app's own layer, which opened at the next read. Now it is a value.
- `{"form": %back%}` and `[%back%]` keep what the value came encrypted with.
- An arrived identity whose `publicKey` is no text is refused.
- A made-up algorithm name leaves nothing in the app.

## What is left

- **2b, which waits for Ingi:** closing a value again when it is saved. Until it is in, a value opened from an encrypted file is saved open. Security: 2a doesn't ship without it.
- In the backlog: a stranger's file saved before it was opened is signed by the app; a property of a file nobody has opened isn't found.
- A signature doesn't survive in a literal (`{"form": %signed%}`), though it does when set afterwards. Left as it is.

## Code example

```csharp
// the old signature goes before the hash is made, and an arrived layer's mark with it
settled = await data.Settle(view ?? global::app.View.Use);
settled.Signature = null;
digest = await settled.Digest(...);
```
