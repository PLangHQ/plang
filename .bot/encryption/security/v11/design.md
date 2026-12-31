# Encryption 2a, the siblings of "sign it and it opens" (security v11)

Code at e31a9e182 (fix a28b8a16e: `Identity.Sign` drops the signature a value held, and with it the mark of one that arrived, after `Settle` and before the `Digest`; a dict and a list written with a variable in them keep what it came encrypted with; 3d146acb1 reads an arrived identity). Run: a test file of mine (untracked, removed), `EncryptionTests` as a whole: 125 tests, **0 failed** (the ten reds of v10 are green). A positive control (the app's own layer, saved and read) opens, so each "closed" below means the detector can say open.

Verdict: **pass**.

| Way | Result |
|---|---|
| `sign %got%`, save, next run, signature asked first | closed (was OPEN before the fix) |
| the same, the file only loaded and never asked | closed (was OPEN). The coder's test reads content first; this case has none: **keep one**, it is the way a goal that signs what it is handed reaches it |
| `sign %got%` leaves `%got%` as it was | still the stranger's signature on it; and a caller that hands the object itself to `Identity.Sign` leaves it unchanged (its signature is still there after) |
| `{"form": %got%}` then `%a.form%` taken out, signed, saved, next run | the file's root is a `data`, closed |
| `[%got%]` then `%l[0]%` taken out, signed, saved, next run | closed |
| a dict or a list holding it, signed, saved, next run | `form` and `[0]` closed (nested never opens) |
| `encrypt %got%`, save, next run | the outer opens, the inner stays closed; saved again and read again, closed |
| a snapshot of a run holding it, resumed in a new run | closed, signature asked or never asked |
| a setting (`%!terminal.setting.environment%` = `{"form": %got%}`, `setting.save`, next run) | closed; `%!crypto.setting.trust%` takes none (refused) |
| the cache | the same Data object, the stranger's signature on it, closed; it never serializes, so no app signature goes over it |
| a call to a sub app and its answer | read, not run: `goal.call` binds a parameter as `settled.Copy(name)`, which carries signature and mark (the copy test covers it); a sub app's `sign` is the same `Identity.Sign`; its answer is the same Data; a file the sub app signed is under the sub app's identities, which are not the maker's, so the maker doesn't open it (`SignedByAnother` is that case) |
| 3d146acb1, an arrived identity record | `{"publicKey": ""}`, `{"publicKey": 5}` and `{}` are refused; `{"publicKey": "AAAA"}` is read as an identity. A short key was never checked here (pre-existing); the signature layer reads the signer by itself and a signature with such a key does not verify, so nothing opens by it |

## Left to say

- All the app's own signing doors went through the one place (`Sign` at `plang/this.cs:47` for the write, `sign` the action, the setting's row, the snapshot, the permission's `give`), so one line covers them. A new way to sign must call `Identity.Sign`; a test that goes through each caller with an arrived value would keep it so.
- Not covered by this fix and ruled before: the raw doors (`http.download`, unpack, `save` of bytes, `copy`) and a trusted signer's replay.
