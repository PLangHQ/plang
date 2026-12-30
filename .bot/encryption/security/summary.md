# security summary: encryption

**Version:** v1 (design read at 596ac8270 on `birth-cost`; nothing built).

**What this is:** plang's first encryption: a value closed for the app itself, for a friend (X-Wing and XChaCha20-Poly1305) or with a password, as an ordinary `encryption` value; keys named, one the default, archived never deleted, locked by a provider that is `none` for now.

**What was done:** `v1/design.md` answers the architect's eight and says what is missing and what I'd break first. Verdict **fail until two things are written into the plan**: E1 (high: what `decrypt` opens from a friend or a password is a value from outside, and the app's own key must have no public half, so a self key and a pair key are two kinds) and E2 (the recipient's key id inside what is signed, so a friend can't re-close my message for somebody else). E3 key substitution (state the signer), E4 password cost (Argon2id, a cap on read), E5 one canonical binary bound string, E6 AES-GCM per-value subkey. libsodium 1.0.22's X-Wing matches draft-11's first test vector (run); kind named `xwing-11`.

**Next:** the architect writes E1 and E2 in; I re-read and pass. Then security reads each stage; stage 1 (the key's shape) first.

```text
friend:  sign(value + audience = recipient key id)  →  X-Wing KEM → XChaCha20-Poly1305, bound bytes canonical
decrypt: friend or password value = from outside; only a self key's value is the app's own
```
