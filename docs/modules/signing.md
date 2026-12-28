# Signing Module

Sign a value with this app's key, and check a signature. Signing needs the private key, so only the app signs as itself; a value signed elsewhere is checked, not signed again.

## Actions

### sign

Sign a value.

```plang
- sign %data%, write to %signedData%
- sign %payload% with contracts ['Transfer', 'v2'], write to %signed%
- sign %doc%, expires in 5 minutes, write to %signed%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Data | object | yes | — | The value to sign |
| Contracts | list | no | — | What the signer asserts |
| Expires | duration | no | — | How long the signature is good |

**Returns:** the value with its signature. `%signed!signature.identity%` is who signed, `%signed!signature.expires%` when it ends.

### verify

Check a signed value.

```plang
- verify %signedData%, write to %isValid%
- verify %signedData% with contracts ['Transfer', 'v2'], write to %isValid%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Data | object | yes | The signed value |
| Contracts | list | no | The contracts the signature must assert |

**Returns:** `true`. Otherwise an error:

| Error Key | Cause |
|-----------|-------|
| `NoSignature` | The value has no signature |
| `Expired` | The signature is past its end (`%x!signature.expired%`) |
| `ContractMismatch` | The signature doesn't assert the contracts asked for |

## When a signature is checked

A signed value that comes from outside (a `.plang` file, a request, an answer on a channel) is checked by the read that brings it, so a bad one fails that read and no variable is set: `DataHashMismatch` (the value changed), `SignatureInvalid` (the signature doesn't hold), `Expired`, or `NonceReplay` (the same signed thing arrived before). A value you hold has a signature that was checked; a change to the value drops it.

`%x!signature%` only ever answers with the signature that was checked. A property named `signature` that came with the value is ignored, and `set %x!signature% = …` is an error: only signing a value says who signed it.

A file read that is meant to see the same signed file again says so:

```plang
- read file 'config.plang', ignore nonce, write to %config%
```

## A signature kept as a value

`%signed!signature%` can be saved and read back like any value. What comes back is only what its characters say, until `verify` checks it.

```plang
- sign %data%, write to %signed%
- save %signed!signature% to 'signature.plang'
- read file 'signature.plang', write to %kept%
```

- `verify %kept%` checks the kept signature itself: that it hasn't ended, that it is over the value it holds, and that `%kept.identity%` made it. The signature of the file it was read from doesn't count. It fails with `Expired`, `DataHashMismatch` or `SignatureInvalid`, and can be asked as often as you like.
- Before a `verify`, `%kept.identity%` is only a claim.
- A yes says who signed it, not when it was sent or who gave it to you: anybody who has the kept signature can send it again. To limit that, sign with an end (`sign %data%, expires in 30 days`), or look at `%kept.created%`, the time it was signed, once `verify` has said yes.
- There can be two signers at once. When a signed file or message holds a signature as its value, `verify %kept%` and `%kept.identity%` are about the signature inside, and `%kept!signature.identity%` is who signed the file or message around it. Use `.identity` for the one you kept.
- `if %kept%` asks only whether there is one.
- Two signatures are equal when they come from the same signing over the same content, so a copy with another value doesn't equal the original.

To keep a signed value that is checked when it comes back, save the value itself (`save %signed% to …`).

## Expiry

A signature ends when its signer said it ends (`sign %data%, expires in 30 days`).

A signature that names no end depends on how the value arrives:

- **A message** (http, a channel) is good for the signing window after it was made: `%!signing.setting.expiry%`, 5 minutes.
- **A file** is good until it is deleted: any `.plang` file a step saves, a snapshot kept in one included. A signature read from a file says who signed the content, never when it was sent or who gave you the file. Don't take a file a user can write as that signer's request, and don't resume one. To make a signature stop counting, sign with an end.

The signer's own end always counts, at `resume` too. To give a file one:

```plang
- sign %config%, expires in 30 days, write to %signed%
- save %signed% to 'config.plang'
```

Reading the same file a second time while the app runs is still `NonceReplay`, unless the step says `ignore nonce`.

What plang keeps in its own stores (settings, permissions) has no window: only the end its signer gave bounds it.

## Examples

```plang
Start
- set %message% = 'Hello, signed world'
- sign %message%, write to %signed%
- verify %signed%, write to %isValid%
- write out 'Valid: %isValid%'
```
