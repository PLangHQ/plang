# security summary: encryption

**Version:** v8 (stage 1 in the code at d39f7147b: keys, lock, names; read, one probe). v1 and v2 failed on E1 and E2; v3 to v8 **pass**.

**What this is:** plang's first encryption: a value closed for the app itself (own key, no public half), for a friend (X-Wing `xwing-11` and XChaCha20-Poly1305, signed first for the hash of the friend's whole public half) or with a password (Argon2id); keys named, one the default, archived never deleted, locked by a provider that is `none` for now; Data encrypts itself; no name is taken from outside; it is a layer of schema beside `signature`, opened at the read from the wire or a file (rules 21 to 33).

**What was done:** `v1`..`v7/design.md` the design reads (each version's verdict in `verdict.json`); `v8/design.md` stage 1's code. libsodium 1.0.22's X-Wing was run against the draft-11 vector (matches).

**v8 findings:** S1 (medium) the asker's setting, not the System's, chooses the lock that closes the default key (probed); S2/S3 (medium, before the first row) the row has no version and the public half and algorithm are not bound to the secret or checked against it; S4 a text given as `Key` is a name (archived too, path must come from the step, names from outside refused, a record's key checked at birth); S5 zero plain bytes; S6 start-up check of the draft-11 vector, missing libsodium an Error; S7 notes for a real lock.

**Next:** the coder takes K-C1 and K-C2 before any row is saved. Ingi's open questions: E3 (how the app knows a key is the friend's, blocks stage 3), rule 29, D4/O1 with the webserver talk. Security reads each later stage's diff.

```text
first ask:  lock = the SYSTEM's setting (not the asker's); bound = lock, id, part, algorithm, hash(public half), version
open:       derive the public half from the secret once per run and compare
```
