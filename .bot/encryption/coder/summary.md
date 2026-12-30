# encryption: coder's summary

**Version:** 2b, who signed and who sent it, on top of stage 4 (a password), 2a and 3. The plan is `.bot/encryption/architect/plan/start.md` (stage 3 is decisions 34 to 36, stage 4 is 37 to 39); how it was traced is `trace-4-the-layer.md`, `trace-5-a-friend.md` and `trace-6-a-password.md`.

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

## Who signed, and who sent it (2b, decisions 51 to 57; branch `encryption-shape`)

```
%x!signature%        who wrote the data: the signature next to it
%x!signature.list%   everyone who signed the data, from it outwards, at most 256
%x!sender%           the signature the message or file came in under
```

- **On the wire** signatures lie nested, each in the `value` of the one over it. One over another signs that one's signing bytes and signature, not the data again.
- **A send, and a save to `.plang`** (`identity.Send`), puts one of the app's on top and changes none of those on the data. The last sender's goes, except where it is the only one and somebody else's, or lies over an encrypted value or a snapshot: those open and go on only when the app itself hands them in.
- **`encrypt`** signs over what is there. Its own comes off once `Open` has checked it, and stays as the writer's when nobody else signed.
- **A read** checks the count, the times, the hashes from the data outwards, the outermost's math, its nonce, then the math of the rest. Only the outermost's nonce counts.
- **The form a signature is over** (`Arrival.Signed`): the data as it crosses, inside an encryption for every key. Only the one on top of a row of plang's own store is over the store's form (`IsKept`), and it goes no further than the row. The store's form changes once a value is read, so it can't be hashed again to find out.
- **A contract** makes a signature about something else: it gives no permission, resumes no snapshot and is no setting's row.
- What was signed before no longer verifies.

`./dev.sh full` at 13d8322db: C# 12,665 with two red (the standing root one, and `NoBuiltGoalIsRefused`, for two goals the builder rebuilds); plang 601, 592 pass, 0 fail, 1 skipped, 8 stale, waiting for the builder.

## What proves it

- plang-test-designer made a friend's layer by hand from the plan's table of bytes, not from this code, and it opens (`EncryptionTests.Friend.Forged.cs`).
- Two saved orders under `PLang.Tests/Modules/App/Modules/crypto/kept/` open: they go red when the format moves.
- `./dev.sh full` at 8dadd7cca: C# 12,483 with one red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, which fails because the container runs as root); plang 587, 586 pass, 1 skipped.
- A root request in the bench allocates 3,175 KB (3,186 before stage 4, 3,216 when it was reviewed).

## What is left

- **2b** is built on `encryption-shape` and waits for its review, for the builder's teaching and for its plang tests to be built. Neither 2a nor 3 ships without it.
- When a friend wrote a value can't be asked yet (decision 35, last point): in before the merge.
- Security's S3 (`security/v13`), low: on a machine with no libsodium the open throws instead of leaving the value closed. For the architect to place.
- For the docs: lowering the password setting may stop the app opening its older files; a container's memory limit may kill the process rather than answer `PasswordNoMemory`; a password in quotes stands in the `.goal`, the `.pr` and what `--debug` prints.

## Code example

```csharp
// each key is asked by the value: the app's own answers by the id, a friend's by its check
foreach (var key in setting!.Key.Items().Concat(setting.Archived.Items()))
    if (await value.Open(key, context) is { } opened) return opened;
```
