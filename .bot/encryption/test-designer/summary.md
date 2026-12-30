# encryption — test designer

## Version
v1, stage 1 (2026-12-30).

## What this is
The tests of stage 1 of `.bot/encryption/architect/plan/start.md`, red before the change: no name taken from outside
(rules 17, 18, decision 11), and the app's encryption keys with their lock (rules 2, 11 to 15).

## What was done
| File | What |
|---|---|
| `PLang.Tests/Modules/App/Modules/key/KeyTests.cs` | 22 tests, all red (`KeyNotSupported`; one stops on the missing lock setting) |
| `PLang.Tests/Modules/App/Modules/identity/NameFromOutsideTests.cs` | 7 tests: 5 red, 2 green controls |
| `PLang.Tests/Modules/App/Modules/identity/SentIdentityTests.cs` | the name line turned round (decision 11): 2 red |
| `PLang.Tests/Modules/App/Modules/permission/GateQuestionTests.cs` | 4 tests: 1 red (the asker's public key), 3 green guards |
| `test/plan/encryption/` | 7 plang tests in words and `start.goal`; unbuilt, the `.pr` files are the builder's |

The keys are driven by formal steps, so nothing names a member of a key in C#. The helpers were checked by running
`KeyTests` once with `identity` in place of `key`: the shared behaviours went green.

## Names the tests assume (the plan doesn't say them)
A key's members `name`, `id`, `publicKey`; errors `NotFound`, `DuplicateName`, `CannotArchiveDefault`, `SettingUnsigned`,
as identity's; the lock setting `%!crypto.setting.lock%`; a loaded-lock error that names the lock.

## What can't be tested as written
- Rule 14: written once `ILock` was in (`key/KeyTests.Lock.cs`, 8 tests, red): what a key is closed and bound with, and
  that a new setting locks new keys only. Not yet: `Open` and "closes nothing new", which need `encrypt` (stage 2), since
  nothing in stage 1 uses a secret.
- Rule 18's line breaks: the gate already refuses a path with `"` or a line break, so no question is ever asked for
  one. The tests pin that.
- Rule 17 for signed bytes: a signature is checked over the value as read back, so dropping a name breaks the hash of
  bytes that signed it. The test takes either answer (refused, or read without the name), never the name.
- Rule 17 for a key arriving with a name: no such bytes exist to record until a key can be written.
- Rule 15 after `decrypt`, and passwords: stages 2 and 4.
- The archived list: identity's `list` has no `archived` a step can reach, so the tests don't ask for one.

## Code example
```csharp
await Into("made", "create(Name=\"work\")");          // key.create, its answer in %made%
var publicKey = await Read("made.publicKey");
await NextRun();                                      // a new app on the same folder
```
