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

A file read that is meant to see the same signed file again says so:

```plang
- read file 'config.plang', ignore nonce, write to %config%
```

## Expiry

A signature ends when its signer said it ends (`sign %data%, expires in 30 days`).

A signature that names no end, on a value that comes from outside, is good for the signing window after it was made: `%!signing.setting.expiry%`, 5 minutes. After that, a read of a `.plang` file holding it is refused with `Expired`, a saved snapshot included, and `ignore nonce` does not change that. To keep one longer, sign it with an end first:

```plang
- sign %config%, expires in 30 days, write to %signed%
- save %signed% to 'config.plang'
```

What plang keeps in its own stores (settings, permissions) has no window: only the end its signer gave bounds it.

## Examples

```plang
Start
- set %message% = 'Hello, signed world'
- sign %message%, write to %signed%
- verify %signed%, write to %isValid%
- write out 'Valid: %isValid%'
```
