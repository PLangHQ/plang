# v2: signature-bytes, stage 1, the bytes (c7f88c1869): PASS

Read: the four production commits (`010079c01b`, `572e4c2177`, `eb8b980b4e`, `a2e8475363`), `identity.Signed`, `plang.Encode`, `signature/list`, and the places that carry a signature from one Data to another. Not every touched file whole. No full run (the coder's stands). `cbd5340a47` took v1's items.

## Patterns
Held: the signature holds what it is over (the value answers); one private member replaces a value and drops the signature (one door); the bytes come in the constructor (no late stamp). I found no path that keeps a signature on a changed value: `Settle` skips a signed Data, `Declare` drops on a new value, `Keep` is the same content.

## Findings
1. **Deletion test, a secret.** `signature/this.cs`, `Write(plang.Writer)`: the `View.Use.Look` that writes a signature by itself when a secret is under it. Switched off, every `encrypting`, `sensitive` and `signing` test passes, and a probe then sent a friend's secret in clear as `%got!signature%`, inside a dict and as `.list`. Switched on, none of the three holds it. The code is right; one test is missing (coder): a message with a named secret arrives, `%got!signature%` is written to a plang channel, the bytes don't hold the secret. **It should be in before stage 2 builds on this.**
2. **One question, one answer** (pattern 12). "Do the signed bytes cross in this view?" is `ReferenceEquals(view.Shown, View.Out)` in three places: `identity.cs:167`, `signature/this.cs` (`Write`), `wire/kind/plang/this.cs:58`. It is the view's to answer. Stage 2 touches all three.

## Mutations (reverted)
| Off | Red |
|---|---|
| replacing a value drops the signature | 44 in Modules (and the standing root one); Wire 726 and Data 1,002 green |
| a store row with a name or `!` keeps no bytes | the store can't read its rows: settings and database tests red in bulk |
| the secret look before somebody's signed value is sent on | 1: `ASecretInAnothersMessage_WrittenToAPlangChannel_...` |
| the same for a signature kept as a value | **none** (finding 1) |

## Numbers
**Signing** (a throwaway probe, A B A B at load 4.4 to 5; before is `b388d8ffd0`), a value of 1 row / 200 rows:

| | before | stage 1 |
|---|---|---|
| sign and send | 0.29-0.33 ms, 40.0 KB / 3.5 ms, 1,545 KB | 0.28-0.30 ms, 36.7 KB / 2.3-2.6 ms, 1,065 KB |
| check | 0.13-0.15 ms, 16.8 KB / 0.64 ms, 196 KB | 0.13 ms, 15.8 KB / 0.58-0.61 ms, 165 KB |
| held after the check | 2.3 KB / 62 KB | 2.6 KB / 92 KB |

As you expected: a check costs less (6% and 16% of the bytes; the time barely), and a signed value holds more, by the record's own size (+30 KB of a 30 KB message).

**Bench** (birth, request; row in `record.md`): 35 KB, 2,231 KB a root request app, 172 KB a sub one, held flat at 2.1 MB. The same bytes as the `db-stage1` row (170), which was measured on the other box; this box's last row is older than the database. Stage 1 adds nothing.

## Known, the plan's
A signed message written in other json than plang's is now taken at arrival and can't be read back once saved, until stage 2's record. So stage 1 shouldn't be merged without stage 2.

## Minutes
About 30, of them runs: full Modules/Wire/Data 5.5, Modules 3.5, filtered 2, probes 7, bench 3. Load 3 to 30.
