# Trace 9: what a send signs (decisions 53 and 54)

On `encryption-shape` at 8e4904cc6 with 51 and 52 uncommitted. **Nothing of this is built.** What was run says so; the rest is by reading.

- the one **next to the data**: who wrote it, `%x!signature%`
- the one **on top**: who sent it. With one signature they are the same

## To be ruled

| | What | What I suggest | Whose |
|---|---|---|---|
| A | One internal member on `signature`, `Next(item)` (body below) | yes | Ingi |
| B | Telling the read that a signature inside an encryption has no window (54) | one internal birth fact on `Wire` and on the json reader, beside `Location` | Ingi |
| C | Decision 51 refuses the word `plang encryption …` over data that arrives. Under 53 Anna's opened letter, sent on by Bob, arrives with just that, under Bob's | drop the refusal | architect, security |
| D | "What the step said goes along" also takes along the contract `encrypt` made, when the app sends on what it encrypted for itself | that contract alone is left behind. It is a test of the word, in one place | Ingi, since he said no to one in `Encode` |
| E | The nonce of the one next to the data, when it names an end | asked only when the one on top was sent by somebody else (run 1) | Ingi |
| F | What `encrypt` signs over | any signature the value holds, the app's own too | architect |
| G | `verify` after a `decrypt` step, where there is no mark | open, see `verify` | architect |
| H | What the one on top is a hash of | the signature under it, as a value | security |

## Runs (throwaway, removed)

1. Bob gets Anna's plain message, saves it to two files, reads them back in the same run: `NonceReplay` for both. In a new run the first reads and the second is `NonceReplay`. The file carries Anna's nonce, which Bob's app has seen.
   - With 53 each file has Bob's signature on top, with a nonce of its own, so this is mended.
   - **It comes back if the inner nonce counts whenever Anna named an end**: Bob got her offer, saved it, and can't read his own file. Hence E.
2. A decrypted value of the app's own, saved with the inner signature kept and today's write: `DataHashMismatch` when read back.
3. `sign %x% with contracts ["C1"]`, then post: goes out under the step's own, with C1.

## The shape

`Data.Signature` stays one field and holds the one on top. A signature's `Data` is what it is over; when it is over another signature, that Data holds that one:

```
got.Signature = Bob's          Bob's.Data.Signature = Anna's          Anna's.Data.Signature = none
```

- A copy, a carry and a change of the Data take the whole chain along, or drop it, as today. Nothing new to keep in step.
- No signature knows what lies over it. Each knows what it signed, which it does today.
- Today a signature's `Data` is the very Data that holds it. It becomes a copy that holds only what is under. That is one more Data for each sign and read; the byte pins say whether it matters.

**A, the one member**, on `type/item/signature/this.cs`:

```csharp
/// <summary>The signature next to <paramref name="item"/>: this one, or the one it is over that is.</summary>
internal @this Next(global::app.type.item.@this item)
    => Data.Signature is { } under && !ReferenceEquals(under, item) ? under.Next(item) : this;
```

- `%x!signature%` is `x.Signature.Next(x.Peek())`: Anna's.
- That answer is a Data whose value is Anna's signature and whose own signature is the one on top. So `%x!signature!signature%` runs the same line again and answers Bob's, and a third works the same way. No second member. With one signature the answer holds none, as today.

**H, the hash.** Bob signs the digest of a Data whose value is Anna's signature (its type name is in it). It must cover her layer whole, else Eve could put another writer under Bob's signature. So `%x!signature%` put in a variable and sent holds too, since it is what Bob signed. The cost: `sign %x!signature%` has the same hash as sending `%x%` on, so a stranger can turn the one form into the other. The writer, the data and the sender stay the same in both. If security says no, the hash is made of the layer as written, and `!signature!signature` needs another member.

On the wire the two differ: the layer directly under `value` is a signature under a signature; one inside a record is a value. The reader goes by that place alone.

## The write

**One place: `identity.Sign`** (`module/identity/type/identity.cs:108`), where every signature is made. Today it takes off whatever is held. It becomes:

- none held: signs, as today
- the top is the app's own, in use or archived (`setting.IsOwn`, there today): taken off, what lies under it stays, and signs over that
- the top is somebody else's: signs over it

`Encode` (`wire/kind/plang/this.cs:41`) then always calls it, except in the Store and Snapshot views, which stay as they are (sign if there is none). It hands the old one's contracts, and its end as the time left. One already past its end is `Expired` at the send, and nothing goes out.

| Sender | Today | After |
|---|---|---|
| post (`http/code/Default.cs:97, 750`) | under what is held | from `Encode` |
| `.plang` file (`channel/type/file/this.cs:51`) | under what is held | from `Encode` |
| stream channel | line 72 drops it | line 72 goes |
| a program run in plang's format (`terminal/type/process/this.cs:98`) | a new Data of the value alone, so who wrote it is lost | hands the Data itself |
| `crypto/code/Default.cs` `Save` | puts the old signature back so the app signs anew | those lines go |
| the signed request header (`path/http/this.cs:480`) | a `sign` step, then `Encode` | signed twice; the `sign` step there goes |
| plang's store (`store/sqlite/this.cs:352`) | as it is | as it is |
| `sign` step | drops Anna's | signs over hers |

`permission.give`, a setting's row and `save snapshot` each sign a Data they just made, which holds none.

**A closed value that arrived** loses its mark when its signature is set to none (`Data.Changed`), and then goes as a value and not as its layer. That is what a channel does today, so 33 doesn't hold there. With somebody else's signature on it nothing is taken off, so it is mended. With the app's own on top (from its own file) `Sign` puts the mark back after taking the old one off; the setter is there.

**A secret** that Anna's message held: a channel writes `****`, and her signature under Bob's then doesn't hold, so the receiver refuses it all. The write must stop and name it instead. To be tested.

## The read

- `data/schema/signature.cs`, `Under`: takes a signature under a signature.
- **At most 8**, refused in the reader with `SignatureTooDeep`, before anything is hashed. Each one more is a hash of everything under it, so eight cost eight times the message. Eight senders in a row is more than I can find a use for. The send is refused too at the limit, so nobody makes one that can't be read.
- `signature.Check` first checks the one under it (its hash, its signer, its own end), then itself, and its nonce last. One under it that doesn't hold refuses the whole message and uses up no nonce.
- **54**: the one on top is as today. One under another, or inside an encryption, has no window: it ends only where its signer named it. For the first, the signature reader knows, since it is reading it. For the second (`XWing.cs:102`, `Argon2id.cs:123`) nobody tells the read, hence B. `Secret.cs:77` reads in the Store view, which has none already. The view can't say it for the others: they must be read as what comes from outside.
- **E** stands in one place, `Check` of the one under.
- 52's error then comes only for one that named an end. The error itself stays as built.

## Who asks what

**Who sent (the one on top)**

| Place | Note |
|---|---|
| `Encode`, `identity.Sign` | is the top one the app's own |
| `Decode` (`plang/this.cs:94, 98`) | is there one, does all of it hold |
| `XWing.Opens` | neither the writer the layer names nor **any** in the chain is the app |
| `Secret.Opens`, the trust list | **every** one in the chain is the app's or trusted, so a stranger's on top keeps it closed, as rule 28 says |
| `resume` | see below |
| a request's identity | no place reads it today: there is no `webserver` module here, and `%Identity%` isn't taken from a signature. It asks the top when it is built |

**Who wrote (`Next`)**

| Place | Note |
|---|---|
| `!signature` (`variable/code/Property.cs:104`, `content/this.cs:28`) | |
| `permission` `Counts`, `Keep` | Eve sending on Anna's permission gives nothing of Eve's, and Anna's counts. The row is kept whole, both signatures |
| `verify` | |
| `XWing.Open`, `Secret.Open` | the one `encrypt` made, which is the top one inside: asked as today, not by `Next` |

**Both**

- The cache's key (`action/this.Fingerprint.cs:122`): who signed and with which contracts, for each in the chain, in order. With only one of them, what Eve sent on could be answered with what was kept for Anna.
- A saved run keeps none, as today.
- A setting's row (`actor/setting/this.cs:366, 461`) has one, the app's own.

On a value still closed `%got!signature%` and `%got!encryption!signature%` are both the one next to the encryption, and `…!signature` after either is the one over it.

## `resume`

A snapshot goes on when **all** of these hold:
- the one next to it is the app's, in use, not past its end, with no contract
- every one over it is the app's too
- it didn't come in an encryption that somebody else sent. Without this Eve sends back the app's own encrypted snapshot, a goal says `decrypt`, and what is left holds only the app's signature. `decrypt`'s answer has no `!encryption` today, so **this isn't told there**. By itself it stays closed (rule 28), so it takes a goal that decrypts what was sent to it and resumes it. Security's to weigh

**Does anything hand a snapshot out and take it back?** I found nothing that does:
- `callback.start` calls `snapshot.resume` and is checked by it.
- A message channel's `ask` puts the snapshot on the answer in memory (`channel/type/message/this.cs:26`), and no format writes it.
- `CallbackTests`, `ResumeInAnAppTests`, `SignedSnapshotTests` sign with the app or with one stranger's signature, which is refused already. I expect none to break; not run.

## `verify`

- It asks the one next to the data: its end, and the contracts. The one on top was checked when it arrived.
- On an opened message: by the mark (`Encryption`), with no test of the word. Asked for no contract, it passes when the value holds `!encryption`.
- **G**: after a `decrypt` step there is no mark, and `verify` answers `ContractMismatch`, where 51 says it passes. Either `decrypt`'s answer keeps the mark, which would also tell `resume` above, but `%x!encryption%` then isn't empty after `decrypt`, and a save would close it again; or 51 is changed for it.
- At Carol, on Anna's letter that Bob sent on: `ContractMismatch`. True: it wasn't written to her.

## C, the refusal of the word

It guarded a write that told "from inside" by the word. Nothing tells by it any more:
- it vouches for nothing (`Asserts` with none asked)
- `XWing.Open` and `Secret.Open` compare it only inside what they opened
- Carol sees that Anna wrote it, and for which key, so a letter sent on shows that it is one

With the refusal kept, nobody could send on an opened letter.

## Does the app's own part need `key.Contract`?

- **For who wrote it: not when there was a signature.** With F the stranger's stays under the app's, and `!signature` says the stranger.
- **For what nobody signed: yes.** A snapshot or a path from a json file or a db row, encrypted here and opened, would hold the app's signature alone, with no contract, and vouch. A plain `save` to `.plang` does the same today, so it is no new hole, only one the contract closes here.
- So I'd keep it: one rule for every key, and it is built.

**F.** If `encrypt` replaced the app's own signature, the app's own snapshot would come back with only `encrypt`'s, whose contract makes `resume` refuse it. Signing over it, `encrypt` and `decrypt` give back what went in. The same goes for a permission.

## Tests

- Eve sends on Anna's message: `!signature` Anna, `!signature!signature` Eve; the same by post, channel, file and a program
- a forged one of Anna's under Eve's refuses the message and uses up no nonce
- Eve sends on Bob's own file to Bob: a friend's part and his own part both stay closed
- 8 pass, 9 are refused, both at the read and at the send
- one of the app's own replaced: contracts and end go along; past its end, nothing is sent
- a signature that is a value stays one through a send
- run 1 with an end named, both ways of E
- `resume`: each of its three conditions, alone
- an old message of Anna's sent on after an hour arrives; one with an end past it is `Expired`
- a secret in Anna's message, written to a channel, stops the write

Three tests of the test-designer's assert that the writer isn't in what goes out (`SentOnInAMessage…`, `SentOnInAnHttpBody…`, `AnOpenedMessage_SentOn…`). Under 53 it is, under the app's.

---

# Corrections after security's v21 (PASS, with changes)

These replace what stands above.

**H. The hash of a signature over a signature carries a tag** that no other hash has, so `sign %x!signature%` can never be turned into "the app sent `%x%` on". The form is told by the Data holding a signature, never by what its value looks like. It is made in one place on `signature`, asked by `identity.Sign` and by `Covers`.

- What it costs, which v21 doesn't have: the answer of `%x!signature%` is a Data whose value is Anna's signature and which holds Bob's. Put in a variable and sent, Bob's no longer covers it, since his was made over the other form, and the receiver would refuse it.
- So `identity.Sign` takes such a one off first: `top.Next(value).Data.Signature` is the value itself. It is a check with what is there, and no further member. Kept in the store it would be written as it is, so the same is needed there: a store write of `%x!signature%` is to be tested.

**E. The inner nonce counts by how it came, not by who is on top**: it counts when it names an end and it arrived in a message or from a url; from a file it doesn't. What the app sent on and gets back then counts, and Bob's own file reads back.

- Told by the arrival's window: a file has none (`path/file/this.cs:70`). Not by the view, as v21 has it: a file is read in `Out` too, and must be, or it would be held to its signature as plang's own store is.
- The one on top of a file is as today, its nonce once (54). Reading one file twice in a run is `NonceReplay` today (run 1), and that stays unless it is ruled otherwise.

**C. The refusal goes, on a condition**: every place that takes a signature's word for who wrote asks that it asserts no contract.

| Place | |
|---|---|
| `Counts`, `Keep`, `resume` | built, uncommitted (51) |
| the trust list, over an encryption (`Secret.Opens`) | to be added |
| the trust list, inside one (`Secret.Open`) | not there: that one must have the key's contract, and asks for it |
| a setting's row (`actor/setting/this.cs:461`) | to be added |

Test: a stranger's own signature with the word in it vouches for nobody.

**`resume`** after a `decrypt` step: accepted by security as it is, with a line in the docs.

**Waiting for Ingi's answer to 54, before it is built**: an end by default in `encrypt` (T2; the architect has ruled no to it), an end for what the app hands out and takes back (T3), and a cap on how long a nonce is remembered (T5).
