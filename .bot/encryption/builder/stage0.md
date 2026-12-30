# encryption, stage 0: do the wordings build

Measured 2026-12-30 on f857ff784 (refusing action classes, teaching 92b7f5a65). Ten builds of each, decider and
writer uncached. Probe goals outside the tree. No wording measured is one of the teaching's own examples.

| Step | Right of 10 |
|---|---|
| `encrypt %order%, write to %secret%` | 10 |
| `save %secret% to 'order.plang'` | 10 |
| `read 'order.plang', write to %order%` | 10 |
| `write out %order!encryption%` | 10 |
| `set %order.total% = 9` | 10 |
| `save %order% to 'order.plang'` | 10 |
| `create encryption key 'work'` | 10 |
| `set 'work' as default encryption key` | 10 |
| `rename encryption key 'work' to 'office'` | 10 |
| `list encryption keys, write to %keys%` | 10 |
| `archive encryption key 'office'` | 10 |
| `unarchive encryption key 'office'` | 10 |
| `encrypt %order% with key 'work', write to %secret%` | 10 |
| `get my encryption key, write to %key%` | 10 |
| `save %key% to 'friend.plang'` | 10 |
| `read 'friend.plang', write to %key%` | 10 |
| `encrypt %message% for %key%, write to %secret%` | 10 |
| `encrypt %x% with password %password%, write to %secret%` | 10 |
| `decrypt %secret% with password %password%, write to %x%` | 10 |
| `set %!crypto.setting.encryption% = 'aes-256-gcm'` | 10 |
| `encrypt %x% with aes-256-gcm, write to %secret%` | 10 |
| `load code 'mylock.dll'` | 10 |
| `set %!crypto.setting.lock% = 'mylock'` | 10 |
| neighbour `create identity 'work'` | 10 |
| neighbour `set 'work' as default identity` | 10 |
| neighbour `get my identity, write to %me%` | 10 |
| neighbour `sign %x%, write to %signed%` | 10 |
| neighbour `hash %x%, write to %digest%` | 10 |
| neighbour `if %dict% has key 'a', write out 'yes'` | 10 |
| neighbour `remove key 'a' from %dict%` | 0 (refused) |

All tens are at the first answer. No encryption key and identity swapped, and no dict key went to the `key` module.

## `remove key 'a' from %dict%`

No action takes a key out of a dict (`variable.remove` takes a whole variable, `list.remove` a list's item). The
decider picks `variable.set` (0.92), the writer invents the dict without the key (`Value={b: 2}`) and is refused
for the `2`. Not the `key` module: the decider put the step in `variable`.

`remove %dict.a%` builds `variable.remove(Name=%dict.a%)` 10 of 10, and at run it succeeds and removes nothing
(`write out %dict%` still shows `{"a":1,"b":2}`). A silent wrong in `variable.remove`, older than this branch.

## Stage 2a (on 0a74f17fb)

`Algorithm` is now a choice: `encrypt %x% with aes-256-gcm` 10 of 10, `encrypt %order% with key 'work'` 10 of 10.
The 9 crypto tests, `ReadTheOrder.goal` and `start.goal` built as written at the first answer; `test/plan/encryption`
16 of 16 pass. The two stage-one pins moved by the type word `encryption` alone. No type page is written for
`encryption` or `encryption.key` (teaching, stage 5).
