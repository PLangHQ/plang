# Encryption

Plang encrypts in two ways.

## With a key the app is given: `with key`

```plang
Add
- encrypt %password% with key %key%, write to %enc%
- insert into passwords, name=%name%, value=%enc%

Read
- select value from passwords where name=%name%, return 1 row, write to %row%
- decrypt %row.value% with key %key%, write to %password%
```

- `%key%` is a password the app is given, for example over iroh after a restart. The key is never saved by plang,
  so what is encrypted with it can only be read while the app has the key.
- AES-256-GCM. The AES key is derived from `%key%` with PBKDF2-SHA256 (600 000 iterations) and a random salt.
- The result is one text that fits a TEXT column: `plang-key:1:<salt>:<nonce>:<ciphertext>`.
- A text is encrypted as it is; anything else (a list, an object) as json, and decrypt gives back that json text.
- The key is hidden as `****` in every error, log and llm request, from the moment the step uses it. Errors sent back
  to a peer over iroh are hidden the same way.
- A wrong key, or a text that was changed, is the error `DecryptFailed` (400). An empty key is `EncryptionKeyMissing`
  (400); it never falls back to the app's own key.
- Deriving the key is slow on purpose (about half a second). The derived key is kept in memory for the life of the
  process, so the first value costs that and the rest are fast.

Keep the key out of the goal file and out of settings. A value written in a step (`set %key% = "..."`) is in the
`.build` folder.

To keep the key between calls while the app runs, without writing it to disk, put it in the memory cache:

```plang
Unlock
- set %key% = %password% as sensitive
- cache %key% to key "vaultKey", absolute expiration 2000000000 seconds

Get
- get cache "vaultKey", write to %key%
- if %key% is empty then
    - throw error "Locked", 423
```

## With the app's own key

`encrypt %x%` and `decrypt %x%` without `with key` use a key plang creates on first use and keeps in
`.db/system.sqlite`, unencrypted. Anyone with that file can decrypt.

- AES-256-GCM: `v2:` and base64 of nonce, ciphertext and tag. A value that was changed does not decrypt.
- Values encrypted by a runtime before 0.1.19.162 (AES-CBC, no `v2:`) still decrypt. A runtime before .162 cannot
  read a `v2:` value, so do not go back to an older runtime once new values are written, and give every app that
  shares encrypted values (event sync, tcp) the same runtime.
- Every failure is the same error, "Could not decrypt data", whatever the cause.

## Passwords

```plang
- hash password %password%, write to %hash%
- verify password %password% against hash %user.hash%, write to %ok%
```

`hash password` is bcrypt: slow on purpose, with its own salt in each hash, so the same password gives a different
hash each time. Compare with `verify`, never with `=` or in a `where`. Verify reads the kind of hash from the hash:
a bcrypt hash, or a keccak256/sha256 hash with the app's salt made by an older runtime, both verify.

`hash %x%` with keccak256 or sha256 is a fast hash, for ids and checksums, not for passwords.
