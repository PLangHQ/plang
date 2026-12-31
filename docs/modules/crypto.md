# Crypto Module

Cryptographic hashing and verification. Supports pluggable algorithm providers — default algorithms are Keccak256 and SHA256.

## Actions

### hash

Hash data using a cryptographic algorithm.

```plang
- hash %content%, write to %hash%
- hash %data% with sha256, write to %hash%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Data | object | yes | — | Data to hash. Byte arrays hash directly; everything else is JSON-serialized first |
| Algorithm | string | no | keccak256 | Hash algorithm to use |

**Returns:** A hashed data object with:

| Property | Description |
|----------|-------------|
| `algorithm` | Algorithm used (lowercase) |
| `format` | "raw" for byte arrays, "json" for serialized objects |
| `hash` | Hex-encoded hash string |

In string context (`%hash%`), returns the hex hash directly.

### verify

Verify data against a known hash.

```plang
- verify %content% against %expectedHash%, write to %isValid%
- verify %data% against %expectedHash% with sha256, write to %isValid%
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Data | object | yes | — | Data to verify |
| Hash | string | yes | — | Expected hash: hex, base64, or `<algorithm>:<digest>` (`sha256:ab12…`) |
| Algorithm | string | no | keccak256 | Hash algorithm to use. A hash that names its own algorithm is checked with that one |

**Returns:** `true` if the data matches the hash, `false` otherwise. A `Hash` that is no digest in any of these forms stops the step (`InvalidHash`). The data may be a [secret](../../doc/secrets.md), so a password can be checked against its stored hash; a secret given as the `Hash` stops the step (`SecretInside`).

## Supported Algorithms

| Algorithm | Implementation |
|-----------|---------------|
| `keccak256` | BouncyCastle `KeccakDigest(256)` (default). The original Keccak padding, not FIPS SHA-3, so it matches Ethereum's `keccak256`, not `SHA3-256`. |
| `sha256` | System.Security.Cryptography |

Custom algorithms can be added by loading a code DLL that implements `ICrypto` (see [code.load](code.md#load)).

## Examples

### Hash and Verify

```plang
Start
- set %secret% = 'my sensitive data'
- hash %secret%, write to %hash%
- write out 'Hash: %hash%'
- verify %secret% against %hash%, write to %isValid%
- write out 'Valid: %isValid%'
```

### Using SHA256

```plang
Start
- hash %content% with sha256, write to %hash%
- write out %hash%
```

## Encryption

A value is encrypted for the app itself, for a friend or with a password:

```plang
- encrypt %order%, write to %secret%
- decrypt %secret%, write to %back%
- save %report% to 'report.plang', use encryption
```

What opens by itself, what needs `decrypt`, the app's keys, passwords and what it doesn't protect against: [Encryption](../../Documentation/v0.2/encryption.md).
