# encryption — test designer

## Version
v2, stage 2a (2026-12-30). Stage 1's tests (v1) are built and green.

## What this is
The tests of stage 2a of `.bot/encryption/architect/plan/start.md`, red before the change: `encrypt` and `decrypt` for
the app itself, and a file that opens where it is read. Decision 29 and security v9 are in.

## What was done
| File | What |
|---|---|
| `PLang.Tests/Modules/App/Modules/crypto/EncryptionTests.cs` | the values that come back, keys, algorithms, save and read, `!encryption` |
| `…/EncryptionTests.Closed.cs` | the layer's bytes, malformed layers, whose signature, the wire, inside another value, the cap |
| `…/EncryptionTests.Lock.cs` | rules 13 and 14 with a recording lock |
| `…/EncryptionTests.Places.cs` | where a signature comes off or a Data is handed on (rules 29, 33) |
| `…/EncryptionVectorTests.cs` | published vectors, on NSec directly (3 green) |
| `…/EncryptRefusesTests.cs` | deleted: it pinned the refusals that stage 2a removes |
| `test/plan/encryption/module/crypto/` | 9 goal tests (and `ReadTheOrder.goal`), `Stage2a` in `start.goal`; not built |

Once 2a was built (0a74f17fb): 103 C# tests in `EncryptionTests` and `EncryptionVectorTests`, all green. Ten had been
red on their own account and are fixed. Two helpers could not go red and were mended, each seen to fail on a value that
opens: `Read` gave the text "null" for an empty value, and `Closed` dumped a file nobody had opened.

`EncryptionTests.Kept.cs` with `kept/`: the store (identity and key rows) and one saved file per algorithm, as an app
left them on 2026-12-30. Never record them again to make the test green.

## How the byte tests get at a layer
Save, strip the signature around it, and read it back with `Plang.Decode` in `View.Store`. Each has the unchanged layer
as its control.

```csharp
var layer = await LayerOfSecret();                // root["value"] of the saved file
await (await Bare(layer.ToJsonString())).IsSuccess();
await Fails("crypto.decrypt(Value=%got%)");       // after one field was changed
```

The layer's field names used: `v`, `type`, `part`, `key`, `salt`, `nonce`, `value` (fixed by decision 29).

## Not pinned
- Rule 16: a value that can't be written at all; AES on a processor without it.
- Rule 10: nothing allocated by a claimed length. Rule 21: a url, an unpacked archive.
- Rule 28: a store row with no signature. Rule 31: a sent property named `!encryption`.
- Rule 29's closing of a snapshot or cache (read as 2b). `%order!signature%` on an opened value (decision 30, Ingi's).

## Security v11's ways (`EncryptionTests.Doors.cs`)
An arrived value stays closed however the app signs or keeps it. With `settled.Signature = null;` taken out of
`Identity.Signed`, the loaded-only, cache and sub app cases go red, with the coder's two signing cases. `encrypt`,
snapshot and setting stay green: there the value is inside something, so they guard "closed" and not that line.

## Stage 3, for a friend (built and green)
`EncryptionTests.Friend.cs` (what opens, what a step names), `.Friend.Closed.cs` (what stays closed, the friend's
layer), `.Friend.Forged.cs` (layers made by hand from decision 34's table of bytes, with a control that opens), and
`test/plan/encryption/module/crypto/encrypt/ForAKey.test.goal` under `Stage3`, built by plang-builder. 169 C# cases in
`EncryptionTests` and `EncryptionVectorTests`, all green (97b8dbd9f). The two kept files were made anew for
`"part":"secret"` (decision 36), with `store.kept` as it was.

`At(name)` switches which app the steps run in; Anna is the first app. A message is `Encode` in `View.Out`, read by
`Decode`.

All 34 stage 3 cases have been red against a broken runtime (six batches, all reverted). Where the red came at an
earlier assert than the one named after the test:
- `WhatBobClosesAgain…` (Carol sees Bob) and `OneMadeByHand…` (the writer's key): red only where nothing opened.
- the forged refusals: red at `decrypt`, so the "arrives and stays closed" half of `Refused` has not itself gone red.
- `ForAKeyTheAppDoesntHave…`: red at the error key; its `Closed` is the helper shown red elsewhere.
- `AFriendsFile_IsDecryptedTwice…`: a window on the inner signature fails the first `decrypt`.

## Stage 4, with a password (built and green)
`EncryptionTests.Password.cs` (opens, refused, never by itself, the password nowhere, how many at once),
`.Password.Forged.cs` (layers made by hand from decision 37's bytes; the password's NFC vectors), one kept-file case in
`.Kept.cs`, and three goals under `Stage4` (`encrypt/WithAPassword`, `decrypt/AWrongPassword`,
`decrypt/AfterTheSettingChanged`, built by plang-builder). `.Password.Counting.cs` is a proxy over the app's
`IEncryption` that counts `Derive`: "nothing worked out" is told by the count, never by the clock. 230 C# cases in the
two classes, all green (cd80f87cf). `kept/password.plang` was recorded with the kept store's identity.

61 stage 4 cases, 60 seen red against a broken runtime (six batches, all reverted).
- Not one: `APasswordInAVariableNeverSet_IsVariableNotFound`. The answer is the runtime's own for any option, given
  before crypto's code; no change there turns it red.
- `FromAFile…` and `FromAMessage_ItNeverOpensByItself` went red only with the test's password written into the
  runtime: nothing else can open one by itself.
- With no ICU the coder ran the vectors; no case here runs that way (the mode is per process).

## Stage 2b, save encrypts (red, on `encryption-shape`)
`EncryptionTests.Save.cs` (48 cases), `option/SettingNameTests.cs` (the catalog rule of decision 44), six goals in
`test/plan/encryption/module/file/save/` under `Stage2b` (not built), and `argon2id` in the three password goals (their
`.pr` is stale until rebuilt). `Setting.cs` lost the case for the stub's `SaveEncryption`.

At 5fcf9f9f8, over `EncryptionTests`, vectors, `PasswordParallelTests`, `SettingNameTests`, `AllowListTests`: 297 green,
41 red, every red in `Save.cs`. Green there before the change, so guards: decrypted is saved open, `.json` and url open,
a closed value saved as it stands, `%nothing%`, decrypt after `setting.save`.

```csharp
await CameEncrypted();                                     // saved by the app, read in a later run, untouched
await Done("variable.set(Name=%got.total%, Value=9)");
await SavesEncrypted("got", total: 9);                     // part "secret", and reads back in a later run
```

Found while probing: a run saved and resumed drops `!encryption` from a value already opened
(`InARunSavedAndGoneOnWith(True)`). `save` can't mend that; the snapshot has to carry the mark. Every other path in the
file keeps it.

Not pinned: the error key for a file that isn't `.plang` (only that it isn't `SaveEncryption`), for a locked or missing
key (only failed, no file); a closed value saved with the step's `Encryption`; `file.append`. Bare `use encryption` is
taken to be `Encryption={}`.

### Decision 46
Pinned: `PlangFileNeeded`; a locked or missing key answers what `encrypt` does in that state; a closed value saved with
`Encryption` gets a second layer; after a resume `!encryption` answers as before; the field a saved run writes says
nothing on a record from a file or a message (that test looks for a JSON field named `encryption` in the saved run, so
rename it there if the mend calls it otherwise). 299 green, 45 red, all in `Save.cs`. "Not pinned" above is now only
`file.append`.

### Mutations on `save` and the saved run (2b built)
Every break turned tests red, each reverted: the run's key or password kept when encrypting again; a closed value
encrypted a second time; `Encryption` taken on a non-`.plang` file; never encrypting again; the encryption mark read
from any record; the step's options ignored; a failed encryption not stopping the save; a bare `Encryption={}` taken as
none; every saved value encrypted; the saved run writing no mark.

## Decisions 48 to 54, as messages arrive
The plan's later decisions are on `origin/encryption`; the tests are on `encryption-shape`.
`EncryptionTests.Signature.cs` (48, 49, 51), `EncryptionTests.Arrival.cs` (50, 52, 54), and two goals with a mailbox
(`decrypt/mail.py`, `seenbob/`, `latebob/`): Bob is a sub app, so has keys of his own.

```csharp
await Step($"http.request(Url=\"{url}\"); on.error(Key=\"NonceReplay\", Recovery=[crypto.decrypt(Value=%!error.data[0]%)]); variable.set(Name=%order%, Value=%!data%)");
```

Decision 55: `%x!signature.list%` holds all who signed, `.last` the sender; `!encryption!signature` is gone. The inner
nonce counts once only when its signer named an end, never from a file (the top one does count from a file, today).

`EncryptionTests.List.cs` (decisions 53 to 55): the list itself, a send over somebody else's signature, nonces from the
outside in, the limit, `verify`, `resume`. The send tests in `Signature.cs` and `Friend.cs` are rewritten to 53.
`Limit = 256` (Ingi's) is written in the test until the code has the number. Five goals in
`test/plan/encryption/module/signing/sign/`. `EncryptionTests.Out.cs`: a plang channel, a program, the cache, a secret in
another's message, one kept as a value. `EncryptionTests.Vouch.cs`: the reserved word at the trust list, a permission,
`resume`, a setting's row, each with a control without the word.

73 red of 378 over `EncryptionTests` and `SettingNameTests`: 49, 50 and 53 to 55 not built. A failed step inside an
`on output` goal shows only as a timeout, so goals assert after the mailbox ends.

A trap met here: `Read(…)` uses the variable `%read%`, so never hold a value under that name.

## Decision 56: signing the data and sending it are two things (written, red)
`%x!signature.list%` is who signed the data, `%x!signature%` the first; who sent it is `%x!sender%` (Ingi's name). A
send puts one of the app's on top and leaves those on the data. Turned: `List.cs`, `Signature.cs`, the send helpers
(`LayerIn` and `Unsigned` walk down every signature layer; `Under(who)` is now a real send), `Places.cs`, `Signed.cs`,
`Out.cs`, `Arrival.cs`, and the signing goals. In C# "who sent" is one helper, `Sender(name)` in `List.cs`.

```csharp
await Arrives(await SentOnBy(Carol, await Wire("order")), Eve);   // Bob's, sent on by Carol
await Assert.That(await Sender("got")).IsEqualTo(carol);          // !signature stays Bob's, list count 1
```

A secret inside another's message written to a plang channel stays as it was and went back to the coder.

### Then: the architect's answers, and decision 57
- Passed on unread, the content is byte for byte and the signature over it new, told by its nonce (the test signer's
  signature bytes are empty): `Cut1_VerbatimPassthrough`, `SensitiveUnreadTests`. `SignedFileTests`: an old file's
  value sent on arrives, sent by the app.
- The app's own saved file, read and posted, has one signature of the app's; a step-signed one two; another's stays.
- A member of a refused setting answers why (`Vouch.cs`; `OwnRowSignatureTests`, green today).
- 57: only the nonce of the signature on top is checked. What was signed arrives under each new message until its end.
  The tests of the order of nonces and of one under repeated are gone.

87 red of 392 over `EncryptionTests` and `SettingNameTests`, and 5 in the three outside classes: the shape is not on
this branch.

### Then: the coder's nine, red by the rule
Turned from the coder's description, their tree not yet pushed. Tests that change what was signed go down through the
signature layers (`Shared/WireLayers.Record`). A contract and a step's nonce are on the layer under the send's. The
257th signature is refused at the `sign` step. Inside what the app's own key closed, only the app's own signature
stands: the trust list no longer lets one through (security v23). The keys' row another app signed answers
`SettingForeign` (`OwnRowSignatureTests`, green).

The coder remade `kept/`'s `xchacha20-poly1305` and `aes-256-gcm`: read that commit when it is pushed, with their four
new tests.

## Next
The coder builds, and changes `.Signature` to `.First` in these files (read that commit). Then the five signing goals go
to plang-builder, with the late goal's rebuild and `AReadOrderSaysWhoSignedIt`; run all and report.

## Signature layers (decisions 55 to 57): review of 83495f0d7 and what it left open
`.Signature.First` is the one next to the data, `.Sender` the send's. Only the send's nonce counts, and a message's
window runs from the send's `created`: a test that takes either from `First` can pass for nothing. A sign step in another
app goes over the app's signature; `Identity.Sign` in C# replaces it, so build "another signed over it" with the step.

One red: `EncryptionTests.TwoSignersWithOneNonce_BothArrive` (the nonce is remembered without its signer; coder's).
Bob is kept through a store row and sent on (`AFriendsData_KeptInAStoreRowAndSentOn_...`, three green).

### After codeanalyzer v9 (decision 56, wider): a step between an arrival and a save
Added in `EncryptionTests.List.cs`. Red: the app's own closed file sent in by Eve and then signed, or encrypted and
decrypted, or a saved run signed, becomes the app's once saved. Green and guarding: Eve's wrapping put where the app
reads files stays closed; a note set with `.` or `!` drops the signatures and the sender.

Turned for the coder's v9 build: a nonce is cached as `nonce:<signer's public key>:<nonce>`, and a run another signed over
holds 4 signatures (the one it came in under stays below a sign step's too, decision 56).

### Decision 61 (the app's word that it made a thing): tests written, red until built
`EncryptionTests.ClosedAgain.cs` (the stolen file and run closed again by Eve; what must go on opening) and the saved-run
block in `SignedSnapshotTests` (what goes on, what is refused). Today a run Eve wrote, unsigned inside her signed dict,
goes on after a save or a sign step. A test of an Eve whose run restores needs a provider of the same name and another
key (`new Keys("test-identity")`): under another name resume fails with ProviderNotFound and proves nothing.
Not ruled: a plain save of a value out of a store row, read from an encrypted file, writes it open.

## Decision 60: what is about a value stays in the app (red)

- New: `crypto/EncryptionTests.Note.cs`; three in `RequestActionTests` (nothing of an http answer goes along), one in `SignedSnapshotTests` (a saved run keeps `!`).
- Turned: the ones the architect named, plus `InsideTests.ASecretInAProperty_IsNamedAsOne` (now `.pin`). Type round-trips of `!` moved to the store view (`PropertiesWireShapeTests`, `Cut4_PropertiesWireTests`).
- No permission test: "`!` drops them as now" is unchanged behaviour.
- `PropertyAddedAfterSigningFailsVerify.test.goal` says `.note`; its `.pr` is the builder's to rebuild.
- Seen on the way: an llm answer saved to `.plang` doesn't read back (`DataHashMismatch`), and saved with `Encryption={}` doesn't open (`DecryptFailed`). Both are red tests here.

Older cases turned to decision 60 (after 3c569ad2c). Gone as said elsewhere: `SettingANoteOnWhatCame_DropsItsSignaturesAndItsSender`, the `holder!card` row of `OneInsideAnotherValue_…`, the `%x!token%` row of `AMessageThatShowsASecret_IsTaken`. One red for the coder: `AnAboutFieldPutIntoAPartOfASignedMessage_IsRefused`. `ANoteOnAFile_NamesNobody.test.goal` needs the builder.

`EncryptionTests.Lost.cs`: one message from Eve with an unknown field (`foo`, or `properties`) in an inner record. Added to a list: nothing lost (`list.add` reads her part). Set as dict members, saved with `Encryption={}`: the whole file reads back closed, `decrypt` answers `DecryptFailed` (2 red); a store row and an open file are fine; the no-field control passes.

Nothing unknown needed: an escaped letter or a space between, signed as written, loses the file the same way (`DecryptFailed`). `5.0` for a number fails the save itself (`MaterializeFailed`). Her message alone with `foo` is saved without complaint today (red); as plang writes it, it reads back (control).

## 2026-12-31, on `encryption` (723a30948)
- `Types/EveryTypeSentTests`: every type's value from Bob, saved open and with the app's key, read and not, next run. 134 rows, 12 s, 27 red: numbers and image (DataHashMismatch / SignedFormNotKept), table (MaterializeFailed), prose and app.parent (CreateItemDeclined). `EveryTypeTests.Signs` lets it sign for real.
- `EncryptionTests.TakenOut.cs`: what is taken out of an encrypted value is saved open. Green.
- Open: whether prose and app.parent are left out (architect).

## Decision 65 (2026-12-31)
- Sent image and table rows are made by reading a png and a csv: green. Prose and app.parent left out. EveryTypeSentTests 126 rows, 12 red (the numbers), 14 s; coder's to fix at the sender.
- List tests: `SignInTurns` signs without switching the default identity each time (that switch was 4.0 of 4.7 s for 256). 104 tests one at a time: 66 s → 40 s wall.
