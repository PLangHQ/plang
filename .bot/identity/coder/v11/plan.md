# v11 — stage 6: a value says who signed it (decisions 34, 36, 44, 66, 83)

## Shape
- `signature.@this.Identity` becomes `module.identity.Identity` (ctor param too). Just signed: the identity handed to the signer, whole. Read off the wire: `Identity.Create(text)`, a text read as a key (36), no private key.
- The signature points at its signer: `Write` writes `identity` by `Identity.Key(w.Context)` (the public key as text), as the snapshot view writes a value something finds (`View.cs:226-230`). No view of a signature writes a private key.
- `ToSigningBytes` signs `Identity.PublicKey`, the same form the wire carries.
- Ed25519 `Verify` reads `signature.Identity.PublicKey` at the NSec boundary.
- Readers of the signer (`snapshot/resume.cs`, `type/item/setting/this.cs` IsOwn, `identity/setting/this.cs` IsOwn) use `signature.Identity` directly, with no `Identity.Create(text)`.
- `%x!signature.identity%` keeps its verify-first door and answers the Identity.

## Pins (each red without the change)
1. The signature's identity is an Identity, the signer's.
2. The wire, store and debug views write its public key and never a private key.
3. A value signed here and read back verifies, and its identity equals the signer by key.
4. `is` against a text public key.

## Golden
The `Identity` member and the ctor's `identity` param change type (decision 66/83).
