# security summary: encryption

**Version:** v3 (plan rules 1 to 21 at 8a8d40630 on `birth-cost`; read only, nothing built). v1 and v2 failed on E1 and E2; v3 **passes**.

**What this is:** plang's first encryption: a value closed for the app itself (own key, no public half), for a friend (X-Wing `xwing-11` and XChaCha20-Poly1305, signed first for the hash of the friend's whole public half) or with a password (Argon2id); keys named, one the default, archived never deleted, locked by a provider that is `none` for now; Data encrypts itself and a channel starts it; no name is taken from outside.

**What was done:** `v1/design.md` the eight, `v2/design.md` the ninth (names from outside) and the channel, `v3/design.md` the re-read. libsodium 1.0.22's X-Wing was run against the draft-11 test vector (matches). The architect's change to E2 (a hash of the public half, not a key id) is better than mine and accepted.

**Next:** E3 (how the app knows a key is really the friend's) is Ingi's and blocks stage 3. Security reads each stage's diff; stage 1 (the key's shape and names from outside) first. Conditions in `v3/design.md`: wording of line 80, unsigned password values, Argon2 runs in flight, a sub app's own keys, a swapped `.enc` as a documented limit.

```text
friend:  sign(value, for = hash(public half))  →  X-Wing → XChaCha20-Poly1305, bound bytes canonical, v:1
decrypt: friend or password value = from outside; only the own part's value is the app's own
```
