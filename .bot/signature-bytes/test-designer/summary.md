# signature-bytes, test-designer v1 (2026-12-31)

**What this is:** a signature covers the bytes as sent (`architect/plan/start.md`). Tests only.

## The variable from outside (done, green since ab5c38ab5)
`PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.Variable.cs`.

## Stage 1, commit 1 (bd8527450)
No test calls `Data.As<T>(answer)`; they ask `data.Value<T>()`. What tested only that member is gone
(three in `AsTIdentityTests`, one conversion-and-alias test, `NamePropagationTests.cs`, four of whose six were skipped).
A typed face (`As<T>()`) resolves anew at each ask, so `Use_OnAResolvedCarrier` now builds a born-typed `Data<path>`.

## Stage 1, commit 2: the rows
In `crypto/`: `EncryptionTests.Bytes.cs`, `.Record.cs`, `.Dropped.cs`, `.Json.cs`; two tests in `NameFromOutsideTests`.

`Signed(record)` makes a real signature over whatever bytes it is given. It uses the signer's words through
`signature.ToSigningBytes()`, so stage 3 doesn't change it.

```csharp
var message = await Signed("{\"@schema\":\"data\",\"type\":{\"name\":\"list\"},\"value\":[{\"name\":\"password\",...}]}");
await Arrives(message);
```

**Red (21), Modules:**
- Record from outside (8): a name on a row; a value said twice and a type's name said twice (signed, and in a kept record);
  bytes that aren't utf-8 (both).
- Bytes (10): a space in the record; a record written another way; sent on byte for byte (read and unread); the
  variables signed then changed; four api rows saved open or encrypted and the never-read one; password encryption.
  The two api rows with `use encryption` are **stage 2's** and stay red until then.
- Dropped (1): a signed number settled into a text slot keeps its signature.
- `NameFromOutsideTests` (2).

The other new ones are pins, green today: each kind of write already drops the signature; a number with no kind keeps
its signer; a file written over; a signed value read then sent (file, url, arrived); a `!` on the value; a cut-off
message; what no writer writes inside a dict; `schema` and a `.json` type name; a variable written into a dict's bytes.

**Not turned into a test:** a stranger's name inside a run's body (nothing a step reads shows it); `inside`, a normal
file's `!`, the store's record (stage 2); the signer's words (stage 3).

**Note:** the reader refuses a record whose `value` comes before its `type` ("has no type"), so the "other order" test
keeps `type` first.

## Older rows turned for stage 1 (after the coder's eb8b980b4e)
A field added after signing is now a changed byte, so its sender signs the record with the field in it:
`Ctx.Signing(record)` / `signed.Over(record)` in `Shared/SignatureExtensions.cs`. A friend's key or a password now
encrypts a message with a field nobody reads; the app's own key still refuses it (stage 2). A sender's `properties`
field goes on inside their signed bytes and is read by nobody, as a name does (10).
Full sweep: 3 red, the two `use encryption` api rows (stage 2) and the root-only one.

## Stage 2: what plang keeps (v1, continued)
One commit per part: `05cbfdf84d` (note inside: it does not land today, so the architect's reading holds),
`e99b0dc636` (the app's record), `b396ac82f5` (credentials `****`), `4e5214e6d8` (normal `.plang`), `8aae416c5f` (the
three plang tests, goals only; plang-builder asked for the `.pr`).

New files in `crypto/`: `EncryptionTests.Inside.cs`, `.Keeps.cs`, `.File.cs`. Turned: `About` (app key opens a kept
message), `Note` (file keeps `!`, llm continued; `.json` is what is refused now), `Places`, `RequestActionTests`.

```csharp
// a record holding somebody's layer has no type of its own
var file = await Signed($"{RecordStart},\"value\":{bobs},\"inside\":[...]}}", Anna);
```

**44 red** (38 `EncryptionTests`, 6 `RequestActionTests`). Full sweep not run for stage 2; only these two classes.

**Left out or open:**
- The errors the plan gives no key for are checked as refused, not by key: a changed row, a changed `!` on disk, a path
  that leads nowhere, a layer deeper down.
- "One more signature at the limit is refused" and "a setting, permission, identity read back" are existing tests.
- A saved run and the permission inside it: existing tests only.
- A file of ours put in place of another is believed (accepted, docs).
- `WritingWhatIsAboutARun_DropsItsSignatures` and `ANoteOnARunInASignedList_DropsTheListsSignature` are unchanged; they
  may conflict with decision 20. Asked of the architect.
- The docs the plan lists are the docs bot's.

## Rows turned while the coder built stage 2
The removed members (`99466911ef`), the rows the app's record turns (`d13a338c09`), `kept/` recorded in the new form and
two file rows asking `file.read` (`d14d0f680e`), a snapshot row (`c280590a57`). A rebuilt signature takes the signed
bytes from `data.Recorded()`.

State at `c280590a57`: the three plang tests pass; red in C# are three note-inside rows (a `!` set inside a signed value
drops the signature; decision 29 is Ingi's yes to the fix) and the root-only one. A container with a `.data` made before
this branch refuses its old identity rows: move `.data/setting` aside.

## The red-once forgery row (found)
The forgery helper replaced every `42` in Bob's signed message, so a `42` in his time, nonce or signature was changed too
(seen: `16:50:99`). The coder's `28d161cd94` mends it; three more rows with the same replace are mended in `3e3c4b2a9c`.

## Stage 3: what the key signs (`0c88d25a0c`)
`signing/SigningBytesTests.cs`, and fixed messages in `signing/vectors/`, written by `make.js` (node, nothing of plang's
code) as another language would. `NameFromOutsideTests` reads its two messages from there too.

9 red: 7 in `SigningBytesTests`, 2 in `NameFromOutsideTests`. The contract-split rows and the changed-byte row are pins,
green today. A signature over a signature is taken to be bound to the under one's signature as **raw bytes**; the plan
doesn't say. `crypto/kept/` must be recorded again once stage 3 is built.

Stage 3 is built (`ec3c1ef76a`), and `crypto/kept/` is recorded again, the password file with it. `EncryptionTests`
(794) and `SigningBytesTests` (11) are green. A local `.data/setting` from before the build is refused.

`ATeachingFileThatCantBeRead_...` is red in this container only: tests run as root, which reads a file with no
permissions.
