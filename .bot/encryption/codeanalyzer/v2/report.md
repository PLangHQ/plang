# encryption stage 1: the fixes, at ce7d8faa1

**Verdict: FAIL**, two small ones (1 and 2), both on the key's way in and out. Everything from v1 is closed.

## v1's findings

| v1 | Now |
|---|---|
| 1, empty record is a key | Refused at both doors (`KeyRecordTests`, probed) |
| 2, arrived text names a key | Refused in `Out`; the architect's "unless `Store`" is not in this commit |
| 3, the only one archived | Refused, `force` or not (`NamedTests`) |
| 4, rows not held, cost per ask | 1,752 bytes an ask my way, 2,552 before, 1,720 on the parent. Removing the read at `named/code/this.cs:113` turns two `NamedTests` red |
| 6, `NotInUse` | One `Archived` on the base |
| 8, the other base64 alphabet | Reads as the same key |

A row saved by the parent (06dd1c95d), with an identity archived in it, reads here: same public keys, the archived one found, unarchived and saved. So moving `Archived` to the base costs no stored row.

## Findings

1. **A reader answers or declines, never crashes: `"publicKey": null` is a `NullReferenceException`.** `crypto/type/encryption/key/this.cs`, the `PublicKey` init (new in de59da93a), and `identity/type/identity.cs`, the same init. Probed: unsigned bytes `{"@schema":"data","type":{"name":"identity"},"value":{"publicKey":null}}` make `Plang.Decode` in `Out` throw it, for `encryption.key` too; a program's record does the same for a key. It is thrown before the unsigned content is refused, so anyone can send it. For identity it came with stage 1's reader: the parent's `Create` asked `is string` (read, not run). Take null as empty in the init, and the key's `Wrong` says "it has no publicKey".
2. **A key held by name is saved and never read back.** `set %k% = 'work'` typed `encryption.key` holds a key with a name and no public half. Probed with `variable.set(Name=%k%, Value="work", Type="encryption.key")`: it writes in `Store`, and the read is `CreateItemDeclined`, alone or inside a dict. `Wrong` (`key/this.cs`) declines the record the key itself wrote. Before de59da93a it read back. A key with no public half should write as its name, a text, which the reader takes where the app wrote it and refuses elsewhere. With "a text only in `Store`", check a snapshot that holds one: its view is `Snapshot`.
3. **Shape (your question), not blocking.** `Create` catches what its own `Read` throws. Plainer: `Read` only reads; `Wrong` answers an `Error?` and is the one place that says what is wrong; the `Reader` throws it as `DeclinedException`, `Create` does `data.Fail` with it. No `try`. Also: `{"publicKey": {}}` is an `AppException` from the reflection read, which that `catch (DeclinedException)` lets through `Value<Key>()`.

## `Load`: a throw, and a nested ask

- **A throw** is kept in the faulted task on that served setting, and every ask throws it again until a save builds the setting anew. A bad row would throw the same if read again, and the read takes no token, so no passing failure is pinned that I can see.
- **A nested ask** of the same setting while the read runs would recurse before its first suspension (`_load` isn't assigned yet), and await itself after it. Neither is reachable: reading a row is the identity's or key's reader and the reflection read, and none asks a setting.

Both by reading; not probed. No finding.

## Tests run

NamedTests (36 in that filter), encryption 69, identity 115, crypto 58, SurfaceTests 3: all green, the five changed ones included. Mutation reverted, probes deleted. No full run, no `plang --test`, no bench beyond the identity ask.
