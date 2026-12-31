# encryption: coder's summary

**Version:** 2b, who signed, who sent it and what is about a value (decisions 51 to 57, 60 and 64), on top of stage 4 (a password), 2a and 3. The plan is `.bot/encryption/architect/plan/start.md` (stage 3 is decisions 34 to 36, stage 4 is 37 to 39); how it was traced is `trace-4-the-layer.md`, `trace-5-a-friend.md` and `trace-6-a-password.md`.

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

## Who signed, and who sent it (2b, decisions 51 to 57, 60 and 64; branch `encryption-shape`)

```
%x!signature%        who wrote the data: the signature next to it
%x!signature.list%   everyone who signed the data, from it outwards, at most 256
%x!sender%           the signature the message or file came in under
```

- **On the wire** signatures lie nested, each in the `value` of the one over it. One over another signs that one's signing bytes and signature, not the data again.
- **A send, and a save to `.plang`** (`identity.Send`), puts one of the app's on top and changes none of those on the data. The last sender's goes, except where it is the only one and somebody else's, or lies over an encrypted value or a snapshot: those open and go on only when the app itself hands them in.
- **`encrypt`** signs over what is there. Its own comes off once `Open` has checked it, and stays as the writer's when nobody else signed.
- **A read** checks the count, the times, the hashes from the data outwards, the outermost's math, its nonce, then the math of the rest. Only the outermost's nonce counts.
- **The form a signature is over**: the data as it crosses. One made for a row of plang's own store is over the store's form, and goes no further than the row; one over a run is over the run's own form.
- **What is about a value** (`%x!note%`, a Data's `Properties`; decision 60) is neither signed nor sent. It is kept in plang's own store, in a saved run and in what the app encrypts for itself. The view says so (`View.Keeps`, asked by `View.Properties`, the readers and the writer), and anywhere else a `properties` field is skipped. To send one it is put on the value (`set %answer.cost% = %answer!cost%`).
- **A write through `!`** keeps the signatures it isn't under, by the path it took (`Hop.IsAbout`), with no hash. A `.` write drops them.
- **What is encrypted is signed in the form it reads back in** (`View.Signed`; decision 64): for the app's own key every part is read first, so no message in a value can keep the rest from opening. Where somebody else's signature isn't over the data in that form, the encrypting stops (`SignedFormNotKept`), whoever the key is for.
- **What a step wrote is opened before the app signs it** (`Identity.Signed`; decision 65): a step's `5` went out as `number`, became `number`/`long` once the receiver read it, and no longer was what was signed. Content nobody has read still goes out as it came. `sign` uses the value, so it opens whatever it is given. All C# suites with it: no new red, no golden moved (6 min 8 s, load 30 to 41).
- **A contract** makes a signature about something else: it gives no permission, resumes no snapshot and is no setting's row.
- What was signed before no longer verifies.

`./dev.sh full` at 3f7af5bb1: C# 12,843 with one red (the standing root one); plang 600 pass, 1 skipped, 0 fail. The live llm run was not done.

## What proves it

- plang-test-designer made a friend's layer by hand from the plan's table of bytes, not from this code, and it opens (`EncryptionTests.Friend.Forged.cs`).
- Two saved orders under `PLang.Tests/Modules/App/Modules/crypto/kept/` open: they go red when the format moves.
- `./dev.sh full` at 8dadd7cca: C# 12,483 with one red (`ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil`, which fails because the container runs as root); plang 587, 586 pass, 1 skipped.
- A root request in the bench allocates 3,175 KB (3,186 before stage 4, 3,216 when it was reviewed).

## What is left

- **2b** is merged into `encryption` (1fe2d6560); decisions 60 and 64 passed their reviews (v13, v14). Decision 65 is built after them and not reviewed. Then one full run on the last commit, and the merge into runtime2.
- A message whose signer wrote it another way than plang does (a field plang doesn't know) can't be kept as it came: its row or open file is refused where it is read. That is decision 62, a signature over the bytes.
- In the backlog: a `!` note on a part of a value (`set %box.form!note%`) is dropped silently, and a list or dict literal drops the note of what is put in it. When the first is fixed, `Hop.IsAbout` has to ask about a run between the signed value and the noted one.
- When a friend wrote a value can't be asked yet (decision 35, last point): in before the merge.
- Security's S3 (`security/v13`), low: on a machine with no libsodium the open throws instead of leaving the value closed. For the architect to place.
- For the docs: lowering the password setting may stop the app opening its older files; a container's memory limit may kill the process rather than answer `PasswordNoMemory`; a password in quotes stands in the `.goal`, the `.pr` and what `--debug` prints.

## Code example

```csharp
// each key is asked by the value: the app's own answers by the id, a friend's by its check
foreach (var key in setting!.Key.Items().Concat(setting.Archived.Items()))
    if (await value.Open(key, context) is { } opened) return opened;
```
