# signature-bytes: a signature covers the bytes as sent

Branch `signature-bytes`, from runtime2 d5846d1e7 (`encryption` is in it). Planned by `ph-architect-webserver`; `architect` runs the build with their bots, on Ingi's yes (2026-12-31). The numbers in parentheses are decisions in [`../summary.md`](../summary.md). Everything said here about today's code is by reading at d5846d1e7, except the table under "Why", which the coder on `encryption` ran.

**The heavier way**: security reads this before a test is written, and each stage is reviewed before the next. It changes how a value is saved and what is believed of what comes from outside, and both are hard to take back.

## Why

Today a signature is checked by writing the value again and hashing what was written (`signature.Covers` → `Data.Digest`). It holds only when the reader writes the value byte for byte as the signer did.

- **A browser signs too.** plang.js would have to write json exactly as C# does, for ever. It signs the bytes it wrote (its decision 15), and plang can't check that.
- **A value read and saved is lost.** An api's json sent on unread, then saved by the one who got it, can't be opened again:

| the api answers | read before the save | next run |
|---|---|---|
| `{"a": 5}` | no | `DataHashMismatch` |
| `{"a": 5}` | yes | `DataHashMismatch` |
| `5` | yes | `DataHashMismatch` |

- **`encrypt` refuses what it can't promise to open** (`SignedFormNotKept`), for the same reason.

## What the developer sees

No new word and no new step. Steps that fail today work:

```plang
/ an api's answer goes on to a friend, unread
- get https://shop.example/order, write to %order%
- post %order% to https://friend.example/order

/ at the friend's: saved, and opened in the next run, still signed by who sent it
- save %order% to 'order.plang'
- read 'order.plang', write to %order%
- write out %order!signature.identity%

/ the same when it is encrypted for the app itself
- save %order% to 'order.plang', use encryption
```

- What somebody signed goes on exactly as they wrote it, for as long as nobody changes it. `set %order.total% = 9` drops the signature, as today.
- A page can sign with the browser's own key, and plang accepts it, P-384 too.
- What the app keeps in its own store of a value somebody signed takes more room: the value, and the bytes they signed (3).
- The stores and `.plang` files made since `encryption` stop opening, once more (7). The docs say how to start fresh, as they do for `encryption`.

## The rule

**The signed record is written once. Those bytes are what is hashed, what goes out and what is kept, and what a read hashes again.** Nothing is left out of the hash, and nothing is written a second time to check it.

The bytes live on the signature that is next to the data (2). So one thing decides how long they last: what drops the signature today (`data.Changed()`) drops them. No second copy to keep in step, and no flag.

## The shape

**A message, and a `.plang` file: as today.** The layers lie over each other, and the innermost `value` is the record. Its hash is over the record's bytes, from its `{` to its `}`.

```json
{"@schema":"signature", …the sender's…, "value":
  {"@schema":"signature", …Bob's…, "value":
    {"@schema":"data", …as Bob wrote it…}}}
```

**What plang keeps for itself (a row of its store, a value closed with the app's own key): the app's own record, whole, and in it the layer somebody else signed.** New, and in the locked core: Ingi's yes (3).

```json
{"@schema":"signature", …the app's…, "value":
  {"@schema":"data","name":"order","type":…,"value":…,"properties":…,"encryption":…,
   "signature":{"@schema":"signature", …Bob's…, "value":{"@schema":"data", …as Bob wrote it…}}}}
```

Why the two forms can't be one: the store keeps more than what Bob signed. The name, `%order!note%`, a note on a row inside it, what it came encrypted with, a member only the store shows. Bob's bytes hold none of it, and must not be changed to hold it. Today the difference is handled by leaving the name and `encryption` out of the hash, and by asking each signature in two views. Both go.

What it gives beside that: the app's signature covers its whole row, the name and `encryption` too. Today those two are under no signature.

- The value is read from the app's record. Bob's bytes are read by nobody there. They are hashed, sent on, and closed.
- The field is only in the record the row's own signature is over. A record inside the value never has one, so a permission inside a saved run still has no signature and still counts for nothing.
- A signature made for the row itself (a setting's) is the row's own, and is written as it is, with no field.

**What the key signs** (5): the signer's words, each after its length, in the order below. Today it is json, and C# writes `&`, `'`, `<`, `>`, `+` and every letter outside ascii as an escape, so another language agrees only by copying C#'s json writer. A web address in a contract (`webserver` stage 3) holds `&`.

| # | Field | As |
|---|---|---|
| 1 | the form, `plang signature 1` | |
| 2 | `type` | the characters in the layer, the json escapes undone: never parsed and written again |
| 3 | `nonce` | the same |
| 4 | `created` | the same |
| 5 | `expires` | the same; empty when there is none |
| 6 | `identity` | the same |
| 7 | `hash.type`, then `hash.value` | the same |
| 8 | each `contract`, in its order | the same |

Each field is its length in four bytes, the largest first, then its utf-8 bytes. That is what `crypto/type/encryption/bound` already does for what is closed: it moves up to `crypto/type/bound` and serves both. A signature over another signature signs the same way: the form `plang signature over signature 1`, the bytes the one under it signed, and its signature.

## What comes from outside (stage 1, before anything else moves)

**The check by writing again does a second job today.** The reader takes some fields from any record, and the writer never writes them to others. So a message that has one fails the hash. With the bytes that filter is gone: the signature would hold, and the field would be believed. The sender signs it themself, so the signature is no defence.

| Field | Read today | What it would do |
|---|---|---|
| `variable` with `template` on the type | from any record (`data/reader/this.cs`, `case "variable"`; `type/serializer/Reader.cs`, `case "template"`) | **the receiver fills the sender's text in with their own variables**: `"%password%"` arrives, and is read as the receiver's |
| `template` of another kind | the same | the receiver runs the sender's template |
| `name` | from any record | an outsider's name on a row inside the value ("No name is accepted from outside") |
| `properties`, `encryption` | only from what plang keeps | nothing: guarded by `encryption` 60 |
| `signature` (new) | only from what plang keeps | would let a sender say who signed |

So one rule, at the one place a record is read: **a record says `name`, `variable`, `properties`, `encryption` and `signature`, and its type says `template`, only where plang keeps it for itself (`View.Keeps`). Anywhere else the field is skipped**, as `properties` is today. A `.pr` is read in the store's view, so it is not touched.

- **A field said twice in one record is refused** (`SignatureInvalid`), as two values in a signature layer are today. Two readers could each take another one.
- **A name inside what Bob signed goes on inside his bytes**, since they can't be changed. It is read by nobody, here or further on. Two tests in `NameFromOutsideTests` say otherwise today and change with it: `SignedBytesThatHoldAName_AreRefused` (it arrives, and the name is nowhere), and the `Out` row of `ANamedIdentityDeepInsideADict_ArrivesAndItsNameIsNowhere` (the name is in the bytes sent on, and in nothing that is read).

## How it goes

| | Today | After |
|---|---|---|
| **sign** (`identity.Signed`) | settles the data, writes it into a digest, and the send writes it again | settles it as today, writes its record once into bytes, hashes them, and the signature is born with them |
| **send** (`plang.Encode`, Out) | signs a copy, writes the layers and the record | the same, and the record is the bytes. Over somebody's signature it signs that signature's words, as today |
| **a secret inside** | `View.Use.Look` over the data, before it goes out | the same: the bytes going out change nothing of what is asked first |
| **arrive** (`data/schema/signature.cs`) | reads the inner value, then writes it again to hash it | takes the record's bytes where they stand in the message, hashes them, and reads the value from the same bytes, when somebody asks |
| **save a row** (`plang.Encode`, Store) | layers over the store's form | the app's record with the `signature` field, signed by the app |
| **read a row** | each signature asked in its own view | the row's own over its bytes; those in the field over theirs |
| **encrypt for a friend, or with a password** | signed as it crosses, refused when the form isn't kept | the layers as a send writes them, closed. Never refused for its form |
| **encrypt for the app itself** | the store's form, signed as it crosses | the same record a row is, closed |
| **a signature kept as a value** | writes its data again | holds its bytes, and is checked by them |
| **a value changed** | the signature goes | the signature goes, and the bytes with it |

## Stages

**1. What comes from outside says only what is sent.** The rule above. It stands alone, and the bytes must not land without it. *Red first:* a record read in `Out` with `variable` and `template` has no variable (it has today); its `name` is not taken; a field said twice is refused.

**2. The bytes.** A signature is born with its record's bytes, by signing or by a read; the check hashes them, and a send pastes them. Messages, files, a signature kept as a value, and what is encrypted for others. *Red first:* the four rows in `.bot/encryption/coder/json-rows.md` and its row that is never read before the save; a number with no kind (`encryption` 65); a message whose json has other spaces, another field order or a field plang doesn't know (64).

**3. What plang keeps.** The `signature` field, and the app's own key. *Red first:* the encrypted half of the rows above (`SignedFormNotKept` today); a row whose name or `encryption` somebody changed in the database is refused (it opens today); a value Bob signed, with a note set on a row inside it, saved and read back with the note and with Bob's signature, and then sent on under it.

**4. The signer's words, and P-384.** The words after their lengths (5). Which algorithm checks a signature is told by its `type`, through `Code.Get<ISigning>(name)`: today the default one is asked, whatever the signature says (`signature.Proven`). A name the app has none of is `SignatureInvalid`. `p384` joins `ed25519`: ecdsa over P-384 with sha-384, a signature of 96 bytes (r, then s), a key of 97 bytes (the uncompressed point) in the one form its bytes write back to, as `Ed25519.Verify` asks of its own. plang itself goes on signing with Ed25519. *Red first:* plang.js's four waiting rows (`PLang.Tests/Wire/js/plang/SigningTests.cs` on `plang-js`), as fixed bytes in a C# test here, since plang.js isn't on this branch; a contract with `&`, `þ` and an emoji.

## What goes

| Member | Why |
|---|---|
| `signature.Covers(bearer, view, …)` in two views, and its callers in `identity.Signed` and `signature.list.Reuse` | the bytes say what was signed; no view is asked |
| `signature.Over(bearer)` | a signature is over its bytes, and those don't change under it |
| `signature.Digest`'s and `ToSigningBytes`' json | the words after their lengths (stage 4) |
| `Data.Digest` | its askers are the check, the signing and the compare of two signatures: all have bytes |
| `SignedFormNotKept` in `Data.Encrypt` | the form is always kept |
| `View.Arrived`, `View.Signed` | they say in which view to write again. Check that nothing else asks |
| `Arrival.Over` | the same |

`Writer.Hashed` stays, with one asker left: the step cache's fingerprint (`digest.Add(data, view, …)`), which leaves the name out for its own reason. It leaves the new field out too.

`signature.View` stays: a signature made for a row must not leave the store, since its bytes are the store's form and may hold a secret's characters. The send signs anew there (6). The compare of two signatures (`Order`) compares the bytes they are over.

## By the patterns

| Pattern | Here |
|---|---|
| a value answers for itself | the signature holds what it is over, and says itself whether it covers it |
| one question, one answer | "what was signed" is asked of the bytes; today it is asked by writing, in one of two views |
| the first asker loads it | a value under a signature isn't opened to check it. Today the check reads it |
| one door | what a record from outside may say is decided where a record is read, once |
| stored twice | the bytes are on the signature alone. In a row the value and the bytes are two things: what the app holds, and what Bob said |
| late stamp | the bytes come in the signature's constructor, never after |

## The locked core: Ingi's yes

| What | Where |
|---|---|
| a `signature` field in the record plang keeps for itself | the store's shape. Never in a message or a `.plang` file |
| `Raw` that takes bytes, beside the one that takes text | the json writer and plang's writer. Through text the bytes would be held three times, and ones that aren't valid utf-8 would change |

Everything else is inside: `Write(plang.Writer)` is a door every value has already.

## For security, before a test is written

1. Is the table under "What comes from outside" whole? The question for every reader that runs under `View.Out`: does it take something the writer never writes to others?
2. A dict that has one key twice: refused today, since writing it again gives one. With the bytes it arrives, and the last one counts. Refuse it when the dict is read, or leave it?
3. The app's own signature on a value it closed for itself: today it is on the value after it opens, over Bob's. Here it is the row's, and is checked where it is opened (`Secret.Open`); what the opened value says who signed it is Bob alone, and the app when nobody else did. Does anything in `encryption` 61 lean on the old one?
4. The bytes of a message stay in memory for as long as somebody holds the value unchanged. The signature points into the message, so it costs no copy of its own. Is anything kept longer than today that shouldn't be?

## Tests

C# for all of it: a developer sees no new step. Two plang tests, in words, for what the developer sees and can be run in one app: a value signed, saved, read and verified with a note on it; a value signed, encrypted for the app, saved, read and verified.

- **The byte rule:** change one byte anywhere in the record, a space too, and it is refused (`DataHashMismatch`). Change none, and it holds, whatever the json looks like.
- **Sent on:** what Bob signed is in what Anna sends, byte for byte.
- **Unopened:** checking a message opens no value (count the reads).
- **From outside:** each row of that table, signed for real by a stranger, at the top and inside a dict and a list. The template row says what the receiver must never show: their own variable's value.
- **Dropped:** every kind of change that drops a signature today sends the changed value, never the old bytes. This is the one mistake the design makes possible, so it is walked for each write: a member, a row, `append`, `remove`, a property with `.`, a write inside a nested value. A note with `!` keeps the signature, and the note is saved.
- **The store:** a changed row is refused, its name and `encryption` too. A setting, a permission and an identity read back as they do today.
- **A program's own object** that changes where it stands is sent as it was when it was signed.
- **Broken:** bytes that aren't valid utf-8, and a message cut off anywhere, are the read's answer, never a .NET exception.

The gate: the coder's `./dev.sh full` on the last commit, and the bench for the parts the diff touches: signing, a request app, held memory. I expect a check to cost less, since nothing is written to make it, and a signed value to hold more: say both numbers.

## For plang.js

The message's shape is as it is. Two things change there: the word is `contract` (from `encryption`), and what the key signs is the table under "What the key signs" in place of json. The record's hash is what it does already.
