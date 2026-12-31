# Identity Module

Manage Ed25519 identities. Each app has its own, kept in the `.data` of its folder: a sub app in its own folder has its own key. An identity has a name and a key pair; the one the app signs as is the default, and is `%MyIdentity%`.

An identity is what its public key is. Two with the same key are the same, whatever their names, and written as text it is the public key. A name is for this app's own people: it is in nothing a step sends or saves to a file, and an identity that arrives has none.

## Actions

### create

Create a new identity with an Ed25519 key pair.

```plang
- create identity 'alice'
- create identity 'alice', set as default
```

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Name | string | no | "default" | Identity name |
| Default | bool | no | false | Make this the default identity |
| Provider | string | no | — | The key provider to use |

Names are case-insensitive and must be unique (including archived identities).

### get

Get an identity by name, or the default identity.

```plang
- get identity 'alice', write to %identity%
- get identity, write to %identity%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | no | Identity name. Omit to get the default (auto-creates if none exist) |

**Returns:** An identity object with:

| Property | Description |
|----------|-------------|
| `name` | Identity name |
| `publicKey` | Ed25519 public key (URL-safe base64) |
| `created` | Creation timestamp |

In string context (`%identity%`), returns the public key. The private key is not reachable from a step.

### list

List all non-archived identities.

```plang
- get identities, write to %identities%
```

No parameters.

### archive

Soft-delete an identity. The only identity in use can't be archived: make another first. The default is archived only with `force`, and the next one becomes the default (`CannotArchiveDefault`).

```plang
- archive identity 'alice'
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Identity name to archive |

Idempotent — archiving an already-archived identity is a no-op.

### unarchive

Restore an archived identity.

```plang
- unarchive identity 'alice'
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Identity name to restore |

### rename

Rename an identity. Keys are preserved.

```plang
- rename identity 'alice' to 'alice-prod'
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Current identity name |
| NewName | string | yes | New identity name |

If the renamed identity is the default, `%MyIdentity%` updates automatically.

### setDefault

Set an identity as the default. Only one identity can be the default at a time.

```plang
- set default identity to 'alice'
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Identity name to make default |

Cannot set an archived identity as default.

### export

The door to an identity's private key. It refuses for now (`ExportWaitsForCriticalActions`, 403): a private key leaves the app only through a critical action, which asks more than a yes, and until those exist no key is handed out and nothing is asked.

```plang
- export identity 'alice', write to %exported%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | no | Identity name. Omit to export the default |

Answers the refusal; `%exported%` is not set.

## %MyIdentity%

`%MyIdentity%` is the app's default identity. It is answered at each read, so a `set default identity` or a rename shows at the next one. A variable set from it (`set %me% = %MyIdentity%`) keeps the identity it was.

`%Identity%` is whoever asked: the signer of a request. A run started at the console has none, so `if %Identity% is %MyIdentity%` is false there.

```plang
Start
- write out 'My public key: %MyIdentity%'
- write out 'My name: %MyIdentity.Name%'
```

If no identities exist, accessing `%MyIdentity%` auto-creates a "default" identity.

## Examples

### Create and Use Identity

```plang
Start
- create identity 'main', set as default
- write out 'Public key: %MyIdentity%'
```

### Multiple Identities

```plang
Start
- create identity 'personal'
- create identity 'work', set as default
- get identities, write to %all%
- write out 'All identities: %all%'
- set default identity to 'personal'
- write out 'Now using: %MyIdentity.Name%'
```
