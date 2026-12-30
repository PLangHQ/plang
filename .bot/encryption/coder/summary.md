# encryption: coder's summary

**Version:** stage 4, with a password, on top of stages 2a and 3. The plan is `.bot/encryption/architect/plan/start.md` (stage 3 is decisions 34 to 36, stage 4 is 37 to 39); how it was traced is `trace-4-the-layer.md`, `trace-5-a-friend.md` and `trace-6-a-password.md`.

## What this is

`encrypt` closes a value for the app itself with one of its keys, for a friend with the friend's public key, or with a password; `decrypt` opens it. A file the app encrypted opens by itself where it is read, and a friend's message when the one who sent it wrote it. What a password closed never opens by itself, and only the password opens it, in any app. `%x!encryption%` says it came encrypted.

## What was done

- **The value** (`PLang/app/module/crypto/type/encryption/`): `this.cs` is the base, and each part of a key that closes has a class with fields of its own: `Secret.cs` (the app's own, names its key by id), `XWing.cs` (a friend's, names its writer) and `Argon2id.cs` (a password's, says what the password costs to try). Each reads, writes and binds its own fields. Every field outside the closed bytes is bound into them.
- **A password** (`key/Password.cs`): a key that lives for one step. Its bytes are its characters composed (NFC) as UTF-8. The work is the key provider's (`IEncryption.Derive`). It counts those at work, and each asker waits until fewer work than its own `%!crypto.setting.password.parallel%` says (`PasswordParallelTests`). A value that asks for more than four times the app's own setting is refused before any work.
- **A nested setting's defaults** (`PLang/app/type/item/setting/this.cs`, `Fill`): a setting born inside another now holds the defaults it declares. Whether a member may be null is read only of one that is null (`PLang/app/type/list/Code.cs`, `Defaults`): read of every member it cost a root app about 8 KB for each of two settings classes.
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
- `./dev.sh full` at 8dadd7cca: C# 12,483 with one red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, which fails because the container runs as root); plang 587, 586 pass, 1 skipped.
- A root request in the bench allocates 3,175 KB (3,186 before stage 4, 3,216 when it was reviewed).

## What is left

- **2b (decisions 42 and 43):** its shape is on the branch `encryption-shape`: `crypto.setting.encryption` is a setting class, `encrypt` and `save` take one option of it, and the crypto provider does the work. `save` refuses the option there until it is built. The trace is `trace-7-save-encrypts.md`, with seven points to be ruled. Until 2b is in, an opened value is saved open, a friend's too, under the app's signature. Neither 2a nor 3 ships without it.
- **A saved crypto setting breaks every `decrypt`** (trace 7, A): `%!crypto.setting.password%` answers `decrypt`'s `Password` by its name. To be ruled.
- When a friend wrote a value can't be asked yet (decision 35, last point): in before the merge.
- Security's S3 (`security/v13`), low: on a machine with no libsodium the open throws instead of leaving the value closed. For the architect to place.
- For the docs: lowering the password setting may stop the app opening its older files; a container's memory limit may kill the process rather than answer `PasswordNoMemory`; a password in quotes stands in the `.goal`, the `.pr` and what `--debug` prints.

## Code example

```csharp
// each key is asked by the value: the app's own answers by the id, a friend's by its check
foreach (var key in setting!.Key.Items().Concat(setting.Archived.Items()))
    if (await value.Open(key, context) is { } opened) return opened;
```
