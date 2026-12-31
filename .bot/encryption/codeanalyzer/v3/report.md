# encryption stage 1: f1011ef9b

**Verdict: FAIL** on one small thing, identity's program door. The commit's own changes hold.

## What holds (probed)

- `null` publicKey through `Decode` in `Out`: `CreateItemDeclined`, for a key and an identity.
- A key held by name writes and reads back in `Store` and `Snapshot`; in `Out` it stops with `KeyIsAName`.
- A whole key in a `Snapshot` reads back as the same key. Neither secret is in it.
- encryption 83, identity 118, crypto 58, snapshot 66, NamedTests, SignedSnapshotTests green. No full run (the coder's). No mutation this round.

## The finding

1. **One question, one answer: an identity's two doors differ.** `identity/type/identity.cs:197`, the dict arm of `Create`, added on this branch (2d4554a20).

   | record | a program's (`Create`) | arrived (`Reader`) |
   |---|---|---|
   | `{"publicKey": ""}` | an identity with no key | refused |
   | `{"publicKey": {}}` | `MissingMethodException`, .NET's own, out of `Value<Identity>()` | refused |

   The same shape the commit mended for the key. Fix: take the text as the key's `Create` does (`record.Get<text>("publicKey", …)`) and refuse an empty one.

   My v2 said the parent's `Create` asked `is string`. It had no dict arm.

## Your question: two births?

**Right as they are for stage 1; they answer alike.** Nine records through both doors: the same accept or refuse every time (good, other casing, extra fields, a name that is an object, null, object, number, empty). Only the message differs for an object or a number as publicKey.

The one way they could drift: a new `[Out]` member on the key is filled by `Read` and dropped by `Create`. Whoever adds one has two places. Not blocking.

## To note

A snapshot now holds a whole key's `Name` and `Id` (probed with `Encode` in `Snapshot`), where an identity in a snapshot is its public key alone. Decision 24 says whole. Decision 22 says a file a step saves holds neither one's name, and a program can save a run to a file. Whether 22 covers a saved run is yours to say.
