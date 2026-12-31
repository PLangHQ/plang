# signature-bytes: a signature covers the bytes as sent

Branch `signature-bytes`, from runtime2 d5846d1e7 (`encryption` is in it). Planned by `ph-architect-webserver`; `architect` runs the build with their bots, on Ingi's yes (2026-12-31). The numbers in parentheses are decisions in [`../summary.md`](../summary.md). Everything said here about today's code is by reading at d5846d1e7, except the table under "Why", which the coder on `encryption` ran. What stage 2 says is read at 7ee7e6c02.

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
- A page can sign with the browser's own Ed25519 key, and plang accepts it. P-384 is a small branch after this one (8).
- **A normal `.plang` file keeps what is about a value** (15). Today only the store and a file saved with `use encryption` do:

```plang
- read 'order.plang', write to %order%
- set %order!note% = 'call them back'
- set %order.lines[0]!note% = 'sold out'
- save %order% to 'order.plang'

/ in the next run: both notes are there, and Bob is still who signed it
- read 'order.plang', write to %order%
- write out '%order!note%, %order.lines[0]!note%, %order!signature.identity%'
```

- It keeps every `!`, also what plang itself put there: of an http answer its headers, a cookie among them; of an llm answer the whole conversation; of a program that ran, where it lies on the disk. Whoever is given the file can read them. Another app skips them. No message has them, neither from this app nor from one that was given the file.
- An llm answer read from a normal `.plang` file can be continued.
- The stores and `.plang` files made since `encryption` stop opening, once more (7). The docs say how to start fresh, as they do for `encryption`.

## The rule

**The signed record is written once. Those bytes are what is hashed, what goes out and what is kept, and what a read hashes again.** Nothing is left out of the hash, and nothing is written a second time to check it.

The bytes live on the signature that is next to the data (2). So one thing decides how long they last: what drops the signature today (`data.Changed()`) drops them. No second copy to keep in step, and no flag.

**Whoever puts another value in a Data drops its signature** (9). This is the one mistake the design makes silent: today a value that changed under its signature fails at the next hash, and with the bytes the old content would be sent, and a row would say that Bob signed a value he didn't. So it isn't left to each writer to remember. **After its birth, a Data's value is replaced through one private member, and that member drops the signature** (11). Nothing else sets `_item`:

- `Declare` (`data/this.cs:365`, asked by `data<T>.Settle`) goes through it. One that is already of the type is no other value: it stays, and so does its signature.
- `SetValue` and `SetValueDirect` (`:424`, `:496`) go through it.
- A copy, a typed face and an option (`From`, `Face`, `option<T>`) take the value first and the signature after, since they are the same value under another holder.
- `Keep` (`:395`) is the one exception: what takes the value's place is the same content. Two ask it: a read, whose answer takes the unread value's place, and a `!` set on something inside (20), which leaves the same content with a note in it. Of a read the value itself says when that is so: `Cacheable` is true only when the answer depends on nothing but the value. It holds for a file or a url too, whose bytes are sampled once and kept in the reference. Tested over each value that answers another when it is read (an unread slice, a source, a file, a url): signed, then read, then sent, and what was read is what the bytes say. A signed `.plang` file that is read keeps its signature. And one whose signature is read, then written over on disk, then its value read: the first content's value or a refusal, never the new content under the first signature (a pin, expected green today).
- `As<T>(answer)` (`:634`) is called only by tests: 43 calls in 7 files by `architect`'s grep. It goes. The test designer turns them to what production asks (`await data.Value<T>()`), and one that tests nothing else goes with it, in a commit of its own before the bytes, so its reds aren't mixed with theirs.

A program's own structure changes where it stands, so no such member sees it: each of those writes has its own test.

**The signature holds a copy of its own record's bytes, never a piece of the message.** So one small value kept in a variable doesn't keep a whole message in memory.

## The shape

**A message: as today.** The layers lie over each other, and the innermost `value` is the record. Its hash is over the record's bytes, from its `{` to its `}`.

```json
{"@schema":"signature", …the sender's…, "value":
  {"@schema":"signature", …Bob's…, "value":
    {"@schema":"data", …as Bob wrote it…}}}
```

**What plang keeps: the app's own record, under the app's signature, and in it the layer Bob signed, untouched** (14). One shape for a row of the store, a value closed with the app's own key, and a normal `.plang` file. Ingi's words for it: ".plang - signed - ! properties - value - signed by Bob".

```json
{"@schema":"signature", …the app's…, "value":
  {"@schema":"data","name":"order",
   "value":{"@schema":"signature", …Bob's…, "value":{"@schema":"data", …as Bob wrote it…}},
   "properties":{"note":"call them back"},
   "encryption":{…},
   "inside":[{"path":[{"property":"lines"},{"index":{"number":0}}],"properties":{"note":"sold out"}}]}}
```

When nobody signed the value:

- **In a row,** and in what the app's own key closed, `value` is the value itself with its `type`, as today, and a note inside it lies in its place. Neither ever leaves the app.
- **In a normal file with a `!`,** the app signs the value first, as it signs one it sends, and that layer is the `value` (22). So the form is always the one above, and what is about the value is in no bytes that go further: a friend who is given the file sends on the value's own layer.
- **Those two signatures are one act:** the same nonce and the same time (23). So a later send from this app takes the value as one nobody signed, and signs it anew, as it does today with what it reads from its own file. Without that the file's signature would go along in each message, with a nonce nobody has seen, and could be taken out and sent once more. A layer a `sign` step made has a nonce of its own, and goes along as today.

- **Which signatures lie in `value`:** those a send goes over today (`identity.Send`), over each other. So all of them but the app's own that the value came in under. The app's own `sign` is among them.
- **A record that has nothing to say isn't written** (17), as for a closed value today. So a normal file of what Bob signed, with no `!` on it, is the layers over each other, as it is now. A row has a name, so it has the record.
- **Beside a layer lie only** `name`, `properties`, `encryption` and `inside`. The layer says the type. A value that *is* a signature (`%order!signature%`, kept) has the type `signature`, and that tells the two apart. A dict can't be taken for one: `@schema` is refused as a key.
- **What is in the layer is read in `Out`,** whatever the record around it is read in (a run in its own view, as today). Bob's bytes can't say a name, a `!` or an `encryption` of ours.
- **Only the record right under the outermost signature may hold such a layer** (16). Anywhere deeper it is refused, as today. So a permission inside a saved run still has no signature, and still counts for nothing.
- **The app's signature covers the app's whole record,** the name and `encryption` too. Today those two are under none.
- **The read asks both:** the app's own (its bytes, time, math and nonce, as now), and those in the value (their bytes, times and math). Today the outermost is asked through the one under it; here it is over the record. The Data's `Sender` is the row's own and those in the value are the chain, which is how `signature.list` holds them already. `Secret.Opens` and `snapshot.Refusal` ask `Sender`, and hear the same.
- **A signature made for the row itself is the row's own,** whoever made it, and is written as it is, with no layer in the value: a setting's, and a permission's, which is its giver's. Signed anew by the app, the app would be the giver. That holds for a row read back and saved again unchanged too (`AResavedPermission_KeepsItsGiversSignature`), and it keeps the name it was signed with. Every other row is signed anew at each save. A closed value that arrived is still signed with no word (`encryption` 61), and its test stays.
- **A signature over a record the app keeps is never sent on** (6), a normal file's too: what is sent of it is signed anew, in `Out`. That holds also when the app signs as another identity now than when it saved.
- What the app's own key closed is opened by the record's own signature: it must be the app's, and name the key (`key.IsFor`), as `Secret.Open` asks today. Opened, the value says who signed it by the layer in it, and by the app when nobody else did.
- Up to 256 signatures may lie in the value, each a level down. `Wire.Over` counts them only at the root, so the reader's depth must take them one record further down too.

**A `!` on something inside** (`%order.lines[0]!note%`) has no place in Bob's bytes, so it lies in `inside`, with its path (19).

- One row for each value inside that has something about it: its `properties`, and in the store what it came encrypted with (`encryption`). The path is a variable's own steps, as a `.pr` writes them, so a key with a dot in it needs no quoting. Only a member (`property`) and an `index` with its number or its text: a method, or a variable in an index, is refused, so a path never runs or reads anything.
- **At the save** they are found by walking the rows of the opened value, once. A part nobody opened holds none, and isn't opened for it.
- **At the read** they go on first and the signature after, as in a copy (11). Only when there are any, and only what lies on the path is opened. A path that leads nowhere is the read's error: the app signed it, so it can only be plang's own mistake.
- **Such a note doesn't land today, by reading** (20). `Hop.Landed` hands the write a copy of the row, and ends when the row's value is the same after it, so the note goes with the copy and nothing says so. Only a value that had its note before it was put in a list keeps it. No test reads one back: `ANoteOnARunInASignedList_DropsTheListsSignature` sets one, and asks only for the signature. The fix: a write about a value goes on up as any other does, each level through `Keep`, so Bob's signature stays.

**A normal `.plang` file** (15, 18):

- **Written** in a view of its own, `View.File`: what `Out` shows, and `!`. It holds no name and no `encryption`, as today: the reader names it, and what came encrypted is written closed.
- **The file's channel asks for it.** Today it asks `format.View.Sent`, the very member an http request asks, so the two can't be told apart. NEW beside it: `View.Saved`, by default `Sent`; `Out` answers `File`. A `.json` or a `.txt` file holds nothing of `!`, since only plang's writer writes it.
- **A secret on a `!` stops the save and is named,** as `ASecretAboutARun_StopsTheSave_AndIsNamed` has it: the view judges as a send does, and what is beside a value is nothing the step named.
- **`View.Keeps` is asked two questions today,** and a file answers them differently. Whether what is about a value is written here: yes. Whether what a step wrote stays as written, with its variables (`identity.Signed`): no. The second goes to `View.Settle`, which answers it already for each view.
- **Read** in `Out` and checked, as today. Then, when the file wasn't sent (`Arrival.Sent`) and the signature on top is the app's own (`setting.IsOwn`), its record is read from the bytes that were just checked, in the file's view, with its `!`. Proved first, believed after. Any other file stays as it was read, and `properties` and `inside` are skipped.
- **In somebody else's app** the file's own signature is the `Sender`, and the value's layer says who signed it. A send there goes over the second and leaves the first, as today, so the record and its `!` stay in the file.
- What the llm module keeps of a conversation is tagged for the store alone (`message` and `tool.call`), so in a file each message would be an empty object. Its members get `[Out]`. Their text holds no secret already.

**What is not kept** (21). In a value the app signed with `sign`, what is read back is what was signed, as from a message:

| Inside it | Not there after the read |
|---|---|
| an identity | `Name`, `Created`, `Secret` |
| an encryption key | `Name`, `Id`, `Lock`, `Created`, `Secret`, `PrivateKey` |
| a value made by a schema | the schema, so a later `set` isn't checked against it |

An identity's and a key's own rows are signed for the row, so they lose nothing. What is lost is in the copy inside a signed value, and an identity taken from there says that it can't sign (`NoPrivateKey`).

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

Each field is its length in four bytes, the largest first, then its utf-8 bytes. That is what `crypto/type/encryption/bound` already does for what is closed: it moves up to `crypto/type/bound` and serves both. A signature over another signature signs the same way: the form `plang signature over signature 1`, the bytes the one under it signed, and its signature (its 64 bytes, not their base64: 30).

## What comes from outside (first in stage 1)

**The check by writing again does a second job today.** What the reader takes and the writer never writes to others fails the hash. With the bytes that filter is gone: the signature would hold, and the field would be read. The sender signs it themself, so the signature is no defence.

**It never looked inside a value nobody had opened** (security, run on runtime2, `security/v2/design.md`). So a path `a/../../b`, a number `1e999`, a field plang doesn't know inside a dict, and a dict with a key twice arrive today, and go on arriving. Each is pinned as it is now, and is no red row.

What it does look at is the record itself, its type, and what is beside the value:

| Field | Today | After |
|---|---|---|
| `variable`, with `template` on the type | read from any record, and harmless: `source`'s constructor gives a value from outside no variables, and `LoadVarsTests` pins it | the same guard stays, and the field isn't read at all |
| `name` | read from any record. The top one is replaced by the receiver's (`Decode`); one on a row inside the value has only the hash against it | **not read**: "No name is accepted from outside" |
| a value of the type `variable` | its reader makes a live variable of the name at once (`variable/serializer/Reader.cs`). **Run by security: at the top of a message it arrives today, and after `set %x% = %answer%` our own `%password%` is in `%x%`.** Inside a dict it arrives too, by reading (security couldn't make one, since a sender's own writer resolves it first). In a program's own property (`property`) only the hash refused it | **refused by its reader**, wherever it stands (12) |
| `schema` on a type, and a type whose name is a file | refused: the type reader answers a dict or a text for it, so the record has no type | the same, with a test |
| `encryption` | only where plang keeps the record | the same |
| `inside` (new) | | only in the app's own record: its store, what its own key closed, and a normal file under its own signature |
| `properties` | where plang keeps the record, and beside a run (`snapshot`), whoever sent it | the same, and in a normal file under the app's own signature (15) |
| a layer as the value of a record | refused | taken right under the outermost signature, since a file of the app's may be given to somebody (16). A stranger's says no more than their signature over that layer does today: who sent it, and who signed it |

One rule, at the one place a record is read: **a field is read only in a view that writes it; anywhere else it is skipped**, as `properties` is today. The view is the read's own (`reader.View`), never the type's. `properties` is the one field that asks the type first, since a run is written with its notes in every view. A `.pr` is read in the store's view, so it is not touched.

- **A stranger's record that calls itself a run** brings what it brings today: notes on itself and on what is inside it, and what an inner value came encrypted with. The writer writes those in a run, so the hash has always covered them. It brings no name and no signature, and the run doesn't go on (`snapshot.Refusal`).
- **A field said twice in one record, or in its type, is refused** (`SignatureInvalid`), as two values in a signature layer are today. Two readers could each take another one. A key twice in a dict arrives today, and is in the backlog.
- **Bytes that aren't utf-8 are refused** where every such read passes (`Wire.ReadBuffered`), one check over the whole message. Today they arrive, and are read as replacement marks with nothing said (security, run). The depth is counted by the reader also in what it skips, and `Raw` with bytes counts where they land, as the one with text does (`Deeper(Nesting(…))`).
- **`variable`'s reader asks whose bytes it reads** (`reader.Source`), never the view: a run is read in a view that keeps, so by the view a stranger's run would still bring a live one in its body.
  - No source: the program's own value, read where it is made (`type/this.cs:494`). It goes on.
  - The build's own (`IsBuilt`): a step's row. It goes on.
  - Any other: a record that came in, or one plang kept. **Refused**, at the top, in a dict and in a property alike, since a record hands its row on as the source (`data/reader/this.cs:118`). A template there gets no variables either, by the same rule.
  - Of what plang keeps, only `%!app.variable.list%` puts variables there. The run goes on, and those can't be read after it (13).
  - `file` and `goal` point at something of ours too. They are `from-outside`'s, which waits for Ingi; this branch changes nothing about them.
- **A name inside what Bob signed goes on inside his bytes** (10, Ingi), since they can't be changed. It is read by nobody, here or further on. Two tests in `NameFromOutsideTests` say otherwise today and change with it: `SignedBytesThatHoldAName_AreRefused` (it arrives, and the name is nowhere), and the `Out` row of `ANamedIdentityDeepInsideADict_ArrivesAndItsNameIsNowhere` (the name is in the bytes sent on, and in nothing that is read).

## How it goes

| | Today | After |
|---|---|---|
| **sign** (`identity.Signed`) | settles the data, writes it into a digest, and the send writes it again | settles it as today, writes its record once into bytes, hashes them, and the signature is born with them |
| **send** (`plang.Encode`, Out) | signs a copy, writes the layers and the record | the same, and the record is the bytes. Over somebody's signature it signs that signature's words, as today |
| **a secret inside** | `View.Use.Look` over the data, before it goes out | the same: the bytes going out change nothing of what is asked first |
| **arrive** (`data/schema/signature.cs`) | reads the inner value, then writes it again to hash it | takes the record's bytes where they stand in the message, hashes them, and reads the value from the same bytes, when somebody asks |
| **save a row** (`plang.Encode`, Store) | layers over the store's form | the app's record around the layer Bob signed, signed by the app |
| **read a row** | each signature asked in its own view | the row's own over its bytes; those in its value over theirs; then the notes inside, and the signature last |
| **save a normal `.plang` file** | as a message: no `!` | with a `!`, the app's record around the value's layer, Bob's or one the app makes now. With none, as a message |
| **read a normal `.plang` file** | as a message | as a message, and then, under the app's own signature, its record with the `!` |
| **encrypt for a friend, or with a password** | signed as it crosses, refused when the form isn't kept | the layers as a send writes them, closed. Never refused for its form |
| **encrypt for the app itself** | the store's form, signed as it crosses | the same record a row is, closed |
| **a signature kept as a value** | writes its data again | holds its bytes, and is checked by them |
| **a value changed** | the signature goes | the signature goes, and the bytes with it |

## Stages

**First, and alone: a `variable` from outside is refused** (12), by `brief-variable.md`. Built (ab5c38ab5). It needs nothing of the rest, and is merged alone.

**1. The bytes.** Its first commits are the two rules the bytes must not land without: what a record from outside may say, and the one member that replaces a Data's value and drops its signature. *Red first:* a record read in `Out` with a name on a row inside it, and the name is taken; a field said twice, and it is read; bytes that aren't utf-8, read as replacement marks with nothing said; a signed value made into a slot's other type, and it still holds the signature.

Then: a signature is born with its record's bytes, by signing or by a read; the check hashes them, and a send pastes them. Messages, files, a signature kept as a value, and what is encrypted for others. *Red first:* the four rows in `.bot/encryption/coder/json-rows.md` and its row that is never read before the save; a number with no kind (`encryption` 65); a message whose json has other spaces, another field order or a field plang doesn't know (64).

**2. What plang keeps.** Four commits, in this order.

- *A note on something inside lands* (20): alone, since it is so today, with no signature near it. *Red first:* `set %order.lines[0]!note%`, and `%order.lines[0]!note%` holds nothing; the same in a dict, two levels down, and on a value somebody signed, whose signature stays. A variable that shares the value (`set %copy% = %order%`) doesn't get the note. If it does land when this is run, my reading is wrong: say so, and leave the commit out.
- *The app's record around Bob's layer* (14, 16, 17, 19), in the store and closed with the app's own key. *Red first:* the encrypted half of the rows above (`SignedFormNotKept` today); a row whose name or `encryption` somebody changed in the database is refused (it opens today); a value Bob signed with a note on it and one on a row inside, saved and read back with both and with Bob's signature, and then sent on under it with neither.
- *The credentials in what is said about an http answer are `****`* (24, Ingi): `Set-Cookie` of the answer, and `Authorization`, `Proxy-Authorization` and `Cookie` of the request, by those names and no guessing, made so in `Describe` (`module/http`). *Red first:* `%page!headers%` of an answer that sets a cookie shows it. Said to Ingi with it: a step can't read the cookie then either, not only a file.
- *A normal `.plang` file keeps `!`* (15, 18, 22, 23). *Red first:* the same value and notes through a normal file; an llm answer from a normal file is continued.

*Carried over from stage 1* (the store still has its old form until stage 2's record, so it is still checked by writing again): `Data.Digest`, `View.Arrived`, `View.Signed` with `Arrival.Over`, `signature.Covers` in a view, `signature.Over` and `Reuse` go in stage 2 and not before. *One more red row for stage 2:* a message in json plang wouldn't write itself (other spaces, another field order), saved in the store and read back; by reading it can't be read back after stage 1.

**3. The signer's words.** Each after its length (5). It is on this branch so that people start fresh once and not twice. *Red first:* plang.js's Ed25519 rows that wait (`PLang.Tests/Wire/js/plang/SigningTests.cs` on `plang-js`), as fixed bytes in a C# test here, since plang.js isn't on this branch; a contract with `&`, `þ` and an emoji.

**After it, a branch of its own: P-384** (8). It adds an algorithm and changes nothing here. Which one checks a signature is then told by its `type`, through `Code.Get<ISigning>(name)`: today the default one is asked, whatever the signature says (`signature.Proven`). Until then this branch refuses any `type` but `ed25519` by its name (`SignatureInvalid`), and not by its math failing. `p384`: ecdsa over P-384 with sha-384, a signature of 96 bytes (r, then s), a key of 97 bytes (the uncompressed point) in the one form its bytes write back to, as `Ed25519.Verify` asks of its own. plang itself goes on signing with Ed25519.

## What goes

| Member | Why |
|---|---|
| `signature.Covers(bearer, view, …)` in two views, and its callers in `identity.Signed` and `signature.list.Reuse` | the bytes say what was signed; no view is asked |
| in `signature.list.Reuse`, keeping the signature a value arrived in from somebody else | that one is in the record's value, and the row is signed anew |
| `signature.Over(bearer)` | a signature is over its bytes, and those don't change under it |
| `Data.As<T>(answer)` | only tests call it |
| in the docs: the known fault and `SignedFormNotKept` (`Documentation/v0.2/encryption.md`, its release note there too) | neither is so any more |
| `signature.Digest`'s and `ToSigningBytes`' json | the words after their lengths (stage 3) |
| `Data.Digest` | its askers are the check, the signing and the compare of two signatures: all have bytes |
| `SignedFormNotKept` in `Data.Encrypt` | the form is always kept |
| `View.Arrived`, `View.Signed` | they say in which view to write again. Check that nothing else asks |
| `Arrival.Over` | the same |

`Writer.Hashed` stays, with one asker left: the step cache's fingerprint (`digest.Add(data, view, …)`), which leaves the name out for its own reason. It leaves `inside` out too.

`signature.View` stays: a signature made for a row or for a normal file must not leave the app, since its bytes hold what is about the value, and a row's may hold a secret's characters. The send signs anew there (6). The compare of two signatures (`Order`) compares the bytes they are over.

## By the patterns

| Pattern | Here |
|---|---|
| a value answers for itself | the signature holds what it is over, and says itself whether it covers it |
| one question, one answer | "what was signed" is asked of the bytes; today it is asked by writing, in one of two views |
| the first asker loads it | a value under a signature isn't opened to check it. Today the check reads it |
| one door | what a record from outside may say is decided where a record is read, once |
| stored twice | the bytes are on the signature alone, and in a row the value is there once, as Bob signed it |
| saved data is the structure | who signed, the `!` and the value lie over each other as they do on the Data. A note inside names its value by a variable's own path |
| a choice belongs on the element | which view a value is saved in is the view's to say (`Saved`), as `Sent` is. The file's channel doesn't look at the format |
| late stamp | the bytes come in the signature's constructor, never after |

## The locked core: Ingi's yes (25, 2026-12-31)

| What | Where |
|---|---|
| a record whose `value` is the layer somebody signed, and `inside` beside it | the shape of the store, and of a `.plang` file with a `!` on what somebody signed. Never in a message |
| `View.File`, the view of that record in a file, and `View.Saved` that a file's channel asks for it, beside `Sent` | the views. Both internal, so no program sees them |
| `Raw` that takes bytes, beside the one that takes text | the json writer and plang's writer. Through text the bytes would be held three times, and ones that aren't valid utf-8 would change |

What goes from it: `Data.Digest`, `Data.As<T>(answer)`, `View.Arrived` and `View.Signed`. All four are internal, so no program sees a difference.

Everything else is inside: `Write(plang.Writer)` is a door every value has already, and `Keep` stays private to `Data`. The `[Out]` on what the llm module keeps of a conversation is that module's own.

## Security's reading

It has read stage 2 as reshaped, at 30a7afe0f (`v4/design.md`), and passes it. It feared one thing: what the app signs only to keep could read as the app vouching for it. With 23 the send drops that signature, and a friend sees what they see today, the one the value was sent or handed over under (`OneOnlySent_TheSendersIsAlsoTheWriters`). It is a pin, and red means that security's change stands. Of the rest it looked at:

- Our own saved file that arrives as a http body or over a channel is a message, and none of its `!` is read. `Arrival.Sent` comes from who reads, never from the bytes. A pin.
- **One file of ours put in place of another, or an older one put back, is believed, with its `!`.** The signature doesn't say which file it is for, and it can't: a file may be moved and renamed. Whoever can write in the app's folder could do the same to its value before. Accepted, and a line in the docs.
- A `!` named as one of plang's own (`signature`, `sender`, `encryption`) answers nothing, in a file as in a row: plang's own answer is asked first, and a step can't write one (`variable/code/Property`). A pin.
- **The bound on `inside`** is the value itself: a path longer than a value can be deep is refused before it is walked, and each row must lead to a place in the value. The rows aren't counted against a number, since a note on each row of a long list is an honest save. Nobody else's are read at all.

The design before that it passed with five changes (`.bot/signature-bytes/security/v1/design.md`), and has run what was in doubt on runtime2 (`v2/design.md`). Each is above. It says yes to one member that replaces a value and drops the signature (11), in place of its own pair of bytes and item, and asks for a test at each place that sets `_item`.

One thing it asked is done another way: `Keep` limited to a `source`. A file and a url narrow to their content too, and a check of the type from outside is what `Cacheable` spares us.

A line for the docs, from its change 3: a signature says who signed, not that the bytes are well formed for every reader.

## Tests

C# for all of it: a developer sees no new step. Three plang tests, in words, for what the developer sees and can be run in one app: a value signed, saved to a normal file with a note on it and one on a row inside, read and verified, both notes there; a value signed, encrypted for the app, saved, read and verified; a note set on a row, and read.

- **The byte rule:** change one byte anywhere in the record, a space too, and it is refused (`DataHashMismatch`). Change none, and it holds, whatever the json looks like.
- **Sent on:** what Bob signed is in what Anna sends, byte for byte.
- **Unopened:** checking a message opens no value (count the reads).
- **From outside:** each row of that table, signed for real by a stranger, at the top and inside a dict, a list and a property. With the bytes a test signs any characters it likes, so the `variable` in a dict is made there. And security's list, each row pinned to what it does today.
- **A stranger's run,** at the top, in a list and in a dict, with `inside`, `name`, `variable` and `encryption` in it and in a record inside its body: only the notes and what an inner value came encrypted with are taken, no variable in it reads ours, and it doesn't go on.
- **Dropped:** every kind of change sends the changed value, never the old bytes, and a row of it doesn't say that Bob signed it. Walked for each write: a member, a row, `append`, `remove`, a property with `.`, a write inside a nested value; and for each place that makes a value into another type (`data<T>.Settle`). A `!` keeps the signature, on the value and on something inside it, and is saved.
- **The store:** a changed row is refused, its name and `encryption` too. A setting, a permission and an identity read back as they do today. A saved run goes on, and a permission inside it counts for nothing.
- **A normal file:** its `!` are back in the next run, under the app's own signature. Read by another app, fetched from a url, or come over a channel, none is, whoever signed it. One named `signature`, `sender` or `encryption` answers nothing. A `!` changed on disk is refused. Read and sent on, opened or not, the message holds no `!`: from this app, also after it signs as another identity, and from a friend's that was given the file. A secret on a `!` stops the save and is named. A `.json` file holds none.
- **One act** (23): a value nobody signed, saved with a `!`, read and sent, goes out under one signature. The value's layer, taken out of the file and handed to one who has read the file, is a replay. A layer a `sign` step made goes along, with its contract and its end. An api's unsigned answer, saved with a `!`, read and sent on: the friend's `!signature`, `!signature.list` and contract are the same as for one that was never saved (security's change A, as a pin).
- **What was signed, whatever is about it:** Bob's layer in the row and in the file is byte for byte the one that came.
- **Not kept** (21): one test for each row of that table, so it is known and not found.
- **At the limit:** a value as deep as plang writes, under 256 signatures, is saved in the store, closed with the app's own key, and read back from both; one more signature is refused where it is made (`SignatureTooDeep`).
- **Tests that turn with 15:** `AnAnswerSavedToAPlangFile_HoldsNothingOfTheAnswer` (`RequestActionTests`), which holds that a cookie, the address with a token in it and the host stay out of a file: the address and the headers are in it now, and the cookie as `****` (24). Its two neighbours, which post the answer on, stay as they are; `APlangFile_HoldsNothingAboutItsValue`; `AnLlmAnswer_OutOfAnOpenFile_IsNotContinued_AndTheErrorSaysHowToSaveIt`, and the error's own text; `APropertySetAboutAnArrivedValue_LeavesItAsItCame`, whose file now holds the note, and the sender's layer as it came under it. In the docs, `encryption.md` on `!` and on the llm answer, `wire-serialization.md` on `properties`, and CLAUDE.md's rule "Data is not enveloped" (a proposal to docs).
- **A program's own object** that changes where it stands is sent as it was when it was signed.
- **Broken:** bytes that aren't valid utf-8, and a message cut off anywhere, are the read's answer, never a .NET exception.

The gate: the coder's `./dev.sh full` on the last commit, and the bench for the parts the diff touches: signing, a request app, held memory. I expect a check to cost less, since nothing is written to make it, and a signed value to hold more: say both numbers.

## For plang.js

The message's shape is as it is. Two things change there: the word is `contract` (from `encryption`), and what the key signs is the table under "What the key signs" in place of json. The record's hash is what it does already. A `p384` signature is refused until the branch after this one.
