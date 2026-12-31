# Identity and signing

For someone deciding whether to trust PLang. The question this page answers: how does PLang know who signed something, and can anyone take a private key out?

## An identity

An identity is a name and an Ed25519 key pair. Each app has its own, kept in the `.data` of its folder, and makes a `default` one the first time it needs it. A sub app in its own folder has its own key.

```plang
- get identity, write to %me%
- write out 'has identity: %me.name%'
```

`%MyIdentity%` is this app's identity. `%Identity%` is whoever asked: the signer of a request, and empty for a run started at the console. An identity is what its public key is: two with the same key are the same, whatever their names, and written as text it is the public key.

## Signing

`sign` attaches a signature to a value, made with this app's key. `verify` checks it:

```plang
- sign %message%, write to %signed%
- verify %signed%, write to %isValid%
```

The signature covers a hash of the value, a nonce, a time, the signer and what was asserted (`contract`). A signed value that arrives from elsewhere is checked by the read that brings it, so a changed one fails the read. `%signed!signature.identity%` says who signed, also right after a `read file`; for a value read from an address, asking fetches it. It is empty for a value nobody signed. A change to the value drops the signature. How long a signature is good is in [signing](../docs/modules/signing.md#expiry).

`%x!signature%` is who signed the value first and `%x!sender%` who sent it. A value can also be encrypted, for the app itself, for a friend or with a password; that is a third thing beside signed and sent. See [encryption](../Documentation/v0.2/encryption.md).

## The private key does not leave

A signature, a sent value and a snapshot name their signer by public key only, and a sensitive member is masked in what a step writes out. `identity.export` is the one door to the private key, and it refuses:

```
export: ExportWaitsForCriticalActions
```

A private key leaves the app only through a critical action that asks more than a yes, and until those exist no key is handed out and nothing is asked (`os/system/modules/identity/export.description.md`).

This does not make the key unreadable to the machine. It is stored unencrypted in the app's `.data`, and a program or DLL an app ships runs as you and can read it (see [files and permissions](files-and-permissions.md) and [keys](keys.md)).

The root app, which answers for every place no app holds, keeps its key under your user's app data folder (`~/.local/share/plang`, `%LocalAppData%\plang`, `~/Library/Application Support/plang`).

## Tests

`test/module/signing`, `test/module/identity`, `test/module/crypto` and `test/plan/identity` hold these behaviours. No plang test was found for the `identity.export` refusal.
