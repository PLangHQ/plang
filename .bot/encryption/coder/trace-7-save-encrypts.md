# Trace 7: `save` encrypts, and what came encrypted is encrypted again

Read on `encryption-shape` at ecb2e79af. Marked **run** where a test ran it (a kept one is named; a throwaway one is deleted). The rest is reading. No production code beyond the shape.

## To be ruled

| | What | What I suggest |
|---|---|---|
| A | A saved crypto setting breaks every `decrypt` | Rename `%!crypto.setting.password%`, for example to `argon2id` |
| B | Who says that what came encrypted is encrypted again, and only in a file | The crypto provider, through one more member of `ICrypto` that `save` hands itself to |
| C | "The default key": the app's default, or the run's setting? | The app's default key, whatever the setting names; the algorithm is the setting's |
| D | The write gate after the encryption, or before it | After, as it falls |
| E | `Signature={nonce: %nonce%}` on `file.read` is refused | The reader I gave `crypto.setting.encryption`, for `signing.setting` too; its own small fix |
| F | A key object in the setting, and `setting.save` | Refuse to save one that holds secrets |
| G | A setting class's short type name is written in formal and refused when it is read | The reader takes the name the writer writes; it is in the core, so yours to place |

## The seven questions

### 1. How what the step names lies over the run's setting

Built, in the provider (`Lay`, `crypto/code/Default.cs`): a copy of the run's setting, with each option the step names put over it. A step that names a key or a password drops both of the setting's first, since who can open the value is one choice. The algorithm stays the run's when the step names none. **Run**, in `EncryptionTests.Setting.cs`:

- a step's password over a setting's key, and a step's key over a setting's password: the step's, and no `KeyAndPassword`
- a setting that names both, with a step that names neither: `KeyAndPassword`
- what a step says is gone with the step

### 2. `Encryption=%nothing%`, and a password that is empty

**Run**, for `encrypt`. Each is refused and nothing is encrypted:

| The step says | Answer |
|---|---|
| `%none%` | `ValueRequired` |
| `{key: %none%}`, `{algorithm: %none%}` | `ValueRequired` |
| `{password: %none%}` | `PasswordEmpty` |
| `{pasword: "…"}` | `SettingUnknown`; a setting made from a record drops such a name without a word, so the class refuses it itself |

For `save`, the slot of a variable that holds nothing is still `IsInitialized`, so "the step asked for encryption" can be told from "it didn't". `save` must ask that, never whether the value is null. Today it refuses both with `SaveEncryption` and leaves no file (**run**).

### 3. A variable inside the object, and a secret in it

This was wrong in the shape's first form, and badly: `{password: %pw%}` encrypted with the four characters `%pw%` as the password. (**run**) The class was made from the record before its variables were read. Its own reader now answers the record while it holds variables, and the option is made from what they hold (`crypto/setting/encryption/serializer/Reader.cs`). No core file is touched. I first tried it in the shared `Record` reader, and that broke about twenty builder tests.

A secret in it goes to `Password.Create` as it did. The option is `[Sensitive]`, and the password is in no view of the setting. (**run**: Out, Store, Debug)

### 4. A failed encryption is never saved in the value's place

`path.Save` writes the Data it is given, and a failed one is written as any other. So `save` returns the provider's answer when it failed or still waits (`Exits`), before it touches the path. It can't go through `Use`, which hands on the value alone: the Data is what says that it is closed (`_encryption`), and a closed value whose Data doesn't say so is written as a value inside a `data`, which never opens by itself.

### 5. What came encrypted, for a file and not for a url or a `.json`

Three facts decide it:

- **The slot doesn't know.** `Value=%order%` names a variable; what the value came with is on the Data it names, and for a file nobody has read yet only once it is opened. So whoever asks settles the slot and reads it first, as `Data.Decrypt` does.
- **Closed and opened look alike from outside.** `Encryption` is set on both. One that is still closed is saved as it stands; encrypted again it would be closed twice.
- **The plang format can't answer it.** It writes messages and files with the same `Encode`, and it is in the core.

So the provider (**B**): `save` hands itself over, as `encrypt` does, and saves what comes back.

```csharp
// save.cs
var value = await Crypto.Encrypt(this);
if (!value.Success || value.Exits) return data.@this<path>.From(value);
return data.@this<path>.From(await Path.Use(async path => (data.@this)await path.Save(value, Context)));
```

| The step says | The path | The provider answers |
|---|---|---|
| encryption | a `.plang` file | the value, encrypted as `encrypt` does it |
| encryption | anything else | an error, nothing saved (decision 43, until Ingi decides) |
| nothing | a `.plang` file, the value came encrypted and is open | the value, encrypted with the default key |
| nothing | anything else | the value as it is |

The cost: the crypto module then knows `file.save`, by the overload. The other way is `save` asking `is it a .plang file, did it come encrypted`, which is what decision 43 takes away from it.

Said plainly, since a developer may not expect it: an order that came encrypted, saved to `order.json` or sent to a url, is written open. `file.append` isn't in the plan, and writes it open too. And a friend's value that opened by itself is closed again by the app's own key, so who wrote it is no longer said by the file (decision 30).

**C.** Decision 42 says "the default key". If the run's setting names a password and that were used, a file that opened by itself would stop doing so, with no step saying it.

### 6. The write gate is asked before the value is opened, today

`channel/type/file` asks `Authorize(write)`, then opens the value. Encrypted first, the order turns. What a refused write has done by then:

- the value was read, so a file it stands for asked its own read permission first, and a url was fetched
- with a password, one derivation of the key (64 MiB, three passes, as the setting stands)
- nothing was written and nothing left the app: the gate still stands before the write

To keep the order, `save` would ask the gate itself before the provider, and the channel would ask again. In the app's own folder that costs nothing (`Standing` answers at once). Outside it the check is an action, so the app's events on it would run twice for one save. I'd take the turn (**D**).

One thing changes with it, for the docs: a value with a secret inside something bigger can't be saved open to a `.plang` file for others (`SecretInside`), but encrypted with the app's own key it can, since that is written as the app's store writes it.

### 7. Does `%!crypto.setting.encryption%` answer `encrypt`'s option by itself?

Yes. An option the step leaves out is looked up by its name at `crypto.encrypt.setting.encryption`, then `crypto.setting.encryption`: the run's value, then the saved row. It does no harm there: laid over itself it is itself. (**run**: `ASavedSetting_IsUsed_AndTheRunLiesOverIt`)

`save`'s option is looked up at `file.save.setting.encryption` and `file.setting.encryption`, so the crypto setting never answers it. That is right: with decision 42 a new value is saved open unless the step says otherwise. But `set %!file.setting.encryption% = {…}` would then encrypt every save. I think that is a feature, and nobody has asked for it.

**A. The same lookup breaks `decrypt`. (run)**

```
crypto.decrypt(Value=%secret%)                      → opens
setting.save(Setting=%!crypto.setting%)
crypto.decrypt(Value=%secret%)                      → SecretNotText: a key or a password is a text,
                                                      and this is a app.module.crypto.setting.password
```

`decrypt`'s `Password` and the setting `%!crypto.setting.password%` (what a password costs to try) have one name. Once the crypto setting is saved, the setting answers the option, and every `decrypt` without a password fails, in every later run. I ran it on `encryption-shape`. By reading, it is the same on `encryption` since stage 4: neither side of it was changed by the shape. `encrypt` had it too, and its `Password` option is gone now.

I suggest the rename: nothing is saved with it yet but in tests, and the lookup is in the core. No kept test shows it, since a red one would stand on the branch until it is ruled.

## Found besides

- **E. `file.read(…, Signature={nonce: %nonce%})` is refused (run):** `SettingsUnreadable: … was saved in an older shape`. It is the same cause as question 3, older than this branch. It fails closed: the read is refused, never let through.
- **F. The setting's `key` is saved whole.** It is `[Store]`, and a key object of the app's own holds its secrets in that view. So `set %!crypto.setting.encryption.key% = %mykey%` and then `setting.save` would put them in the crypto row, outside the lock that closes the key's own row. By reading, not run. A name, or a friend's public half, is what anyone needs there.
- **G. The short type name.** Formal writes `Encryption: crypto.setting.encryption = %x%`, and its reader answers "`Encryption` is app.module.crypto.setting.encryption, not crypto.setting.encryption" (**run**). By reading, `file.read`'s `Signature` has it already. A row of `ATypeNamedWithADot_ReadsBackAsItWasWritten` named `encrypt`'s old `Key`; no option has that type any more, so I took the row out, and the same row for `Encryption` is what fails.
