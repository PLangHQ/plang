# encryption: coder's summary

**Version:** stage 3, for a friend, on top of stage 2a. The plan is `.bot/encryption/architect/plan/start.md` (stage 3 is decisions 34 to 36); how it was traced is `trace-4-the-layer.md` and `trace-5-a-friend.md`.

## What this is

`encrypt` closes a value for the app itself with one of its keys, or for a friend with the friend's public key; `decrypt` opens it. A file the app encrypted opens by itself where it is read, and a friend's message when the one who sent it wrote it. `%x!encryption%` says it came encrypted. A password still refuses (501).

## What was done

- **The value** (`PLang/app/module/crypto/type/encryption/`): `this.cs` is the base, and each part of a key that closes has a class with fields of its own: `Secret.cs` (the app's own, names its key by id) and `XWing.cs` (a friend's, names its writer). Every field outside the closed bytes is bound into them.
- **The key** (`key/this.cs`, `key/Public.cs`): a key says how a Data is written for it (`View`) and what the signature inside asserts (`Contracts`). A public half alone is the class `Public`: it only closes.
- **The pair** (`key/pair/this.cs`): X-Wing's `Encrypt` and `Decrypt`, checked by the draft's vectors.
- **The keys open a value** (`PLang/app/module/key/code/Default.cs`, `Decrypt`): those in use, then the archived, each asked by the value.
- **The layer's reader** (`PLang/app/data/schema/encryption.cs`): strict, an exact set of fields per part. Every malformed layer is one error that names nothing.
- **`Data.Encrypt`** (`PLang/app/data/this.Transport.cs`): asks the key, and has no `if` for whose it is.
- **The opening** (`PLang/app/type/item/wire/kind/plang/this.cs`, `Opened`): the value says whether it opens by itself, by the signature over it and by whether it was sent.
- **A closed value that arrived** is a layer only under the signature it came with. A change, a new signature by the app or a literal makes it a value inside a `data`, which never opens by itself.
- **`sign`** refuses a contract that begins with `plang encryption` (`ContractReserved`).

## What proves it

- plang-test-designer made a friend's layer by hand from the plan's table of bytes, not from this code, and it opens (`EncryptionTests.Friend.Forged.cs`).
- Two saved orders under `PLang.Tests/Modules/App/Modules/crypto/kept/` open: they go red when the format moves.
- `./dev.sh full` at b290288e1: C# 12,417 with one red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, which fails because the container runs as root); plang 584, 583 pass, 1 skipped.

## What is left

- **2b, which waits for Ingi:** closing a value again when it is saved. Until it is in, an opened value is saved open, a friend's too, under the app's signature. Neither 2a nor 3 ships without it.
- When a friend wrote a value can't be asked yet (decision 35, last point): in before the merge.
- Security's S3 (`security/v13`), low: on a machine with no libsodium the open throws instead of leaving the value closed. For the architect to place.
- The password stage.

## Code example

```csharp
// each key is asked by the value: the app's own answers by the id, a friend's by its check
foreach (var key in setting!.Key.Items().Concat(setting.Archived.Items()))
    if (await value.Decrypt(key, context) is { } opened) return opened;
```
