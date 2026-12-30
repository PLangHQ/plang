# The shape: all who signed a value stand in one list (decisions 53 to 55)

It replaces the shape in trace 9; the places listed there stand, but for what is said here. **Nothing is built, and nothing here was run.** The bodies are sketches.

```
%x!signature%                       next to the data: who wrote it
%x!signature.list%                  all, from the data outwards, over an encryption too
%x!signature.list.last.identity%    who sent it
```

- `%dict!key%` / `%dict!key.list%` is the pattern: a node of the value's, which read alone is its first.
- `%x!signature%` put in a variable is the signature alone, so the cost of H goes.
- `!signature!signature`, `!encryption!signature` and `Next` go. `encryption.Signature` and its `Fact` (mine, uncommitted) go too.

## What is locked, for Ingi's yes

**1. A new type `signature.list`** (`type/item/signature/list/this.cs`), never offered as a type, as a dict's key isn't:

```csharp
public sealed class @this : item
{
    private readonly signature[] _signature;   // from the data outwards
    private readonly int _data;                // how many lie on the data itself; the rest lie over an encryption it came in

    internal signature First => _signature[0];
    internal signature Last => _signature[^1];
    internal signature Top => _signature[_data - 1];      // the one a new one goes over

    internal @this Add(signature signature);    // one more on the data; what lay over an encryption doesn't go along
    internal @this Over(@this encrypted);       // these, then the ones over the encryption they came in
    internal @this? Without(Identity identity); // without those on top of the data that identity made; null when none is left

    internal Task<error?> Check(data bearer);   // why one of them doesn't hold, asked from the data outwards; null when all do
    internal Task<error?> Once(data bearer);    // each nonce that counts, presented when all hold

    public list<signature> list(context context);
}
```

**2. `Data.Signature` answers that list**, in place of one signature:

```csharp
public signature.list.@this? Signature { get => _signature; internal set { … as today … } }
```

- A copy, a carry and a change treat it as today.
- Every place that asks must say `First` or `Last`, and the compiler finds each one. That is what security asked for in R2: nobody takes the writer for the sender by leaving it out.
- **What it costs**: 121 lines in 32 C# test files name `.Signature`, 42 of them a member of it. They need `.First`. No test's claim changes. I ask for the word before I touch the test-designer's.
- The other way: `Data.Signature` stays the first, and a second member holds the list. No test changes, but then one question has two members, and nothing makes a new place choose.

**3. `signature` knows what it is over**: a private field, given at birth by its internal constructor. No member.

```csharp
private readonly @this? _under;     // the signature it is over; none when it is over the data itself
```

- What it signs, for one over another: the digest of a tag, the signing bytes of the one under (signer, algorithm, hash and its kind, contracts, times, nonce) and its signature's own bytes. For one over the data: as today, so **a value signed once keeps its form and its bytes, and the kept files stand**.
- `Covers` asks the one under first. So one kept as a value and checked with `verify` is checked from the data outwards too, and never alone.
- `Write`: under `value` stands the layer of the one under, else the Data, as today.

**4. `Wire` and the json reader: `Location` becomes `Arrival`** (internal on both). This is what is left of B, and it adds nothing:

- `Location` is used for one thing, to make the arrival of the signature that is read.
- `Decode` is the only one that gives it. The three encryptions read without it.
- So `Decode` hands the arrival whole, and only the outermost signature gets it. One with none has no message's time, which is 54.

**5. Marked for plang**: `created`, `expires` and `contracts` on `signature`, beside `identity` and `expired`.

**6. Behaviour behind the lock, no member**: `Encode`, `Decode`, the signature reader (a signature under a signature), `Data.Encrypt`, `Data.Decrypt`.

## The write

- **`identity.Sign` always signs over what the Data holds.** It asks nothing of whose it is. `encrypt` calls it as it is (F), so an order signed for five minutes ends after five minutes inside the encryption too.
- **`Encode` and the `sign` step** first take off what the identity signing now made: `Signature.Without(identity)`. So 'work' and then 'home' are two, and signing twice as one is one.
- **`Encode`** hands on what the step said: the contracts and the end of the one taken off, on every channel, with a new nonce and its own time. With no `sign` step it signs as today. The end is handed as the time left. Past it, the send is `Expired` and nothing goes out.
- A contract of `encrypt`'s own is left behind, by the check the `sign` step refuses it with. That check moves to one place both ask.
- The Store and Snapshot views write what is held, as today.
- A closed value that arrived keeps its mark: `Without` that leaves none would drop it through the setter, so `Encode` puts the mark back.

## The read

1. The reader makes the list from the data outwards. **More than 32 is `SignatureTooDeep`**, before anything is hashed; the send refuses it too.
2. `Decode`: `Check`, all of them, from the data outwards. One that doesn't hold refuses the whole message and uses up no nonce.
3. `Once`: the last one's nonce as today. One under it when it names an end and the value came in a message or from a url (E).
4. An encryption that opens: the list inside, then `Over` the one it came in. What 52 built stands on the same two calls, `Check` as it opens and `Once` last, if it was sent.

**The json reader stops sooner than one might think**: at 64 levels for all (`System.Text.Json`'s default, set nowhere in `Wire`), and each signature is one level. 32 of them leave 32 for the value, where one leaves 63 today. A paper that many sign could then be sent and not read. So I'd give `Wire`'s reader 64 + 32. It is a private line, and the same goes for `signature/serializer/Reader.cs`, which reads one kept as a value.

## Who asks what

| Place | Asks |
|---|---|
| `Counts`, `Keep`, `verify` | `First` |
| `Counts`, `Keep`, `resume`, the trust list over an encryption, a setting's row | also that `First` asserts no contract (C) |
| `resume` | `First` as above and in use, and **every** one the app's |
| `Secret.Opens` | every one over the encryption the app's or trusted |
| `XWing.Opens` | no one over the encryption, nor the writer it names, the app's |
| `XWing`, `Secret`, `Argon2id` `Open` | `Last` of the ones inside, which `encrypt` made: the key's contract, and the writer the layer names |
| the cache's key | every one, in order: who, and with which contracts |

**`verify`**, asked for no contract: passes one with none, or one whose contract is exactly that of a key of the app's own, in use or archived (`key.setting`'s `Key` and `Archived`, there today). Never by the word.
- Closed with a password: it is no key of the app's, so `verify` answers `ContractMismatch` after `decrypt … with password`. Is that meant?

## What it closes

- **`decrypt` in a step** gives back the list with those over the encryption still in it. So a goal knows who sent it, and `resume` refuses the app's own encrypted snapshot that Eve sent in, also after a `decrypt` step. That was the gap in trace 9.

## What it leaves

- **A changed value has no list.** `%message!encryption!signature%` told who sent it after a change; now nothing does, as for a message that was never encrypted. A goal that needs it asks before it changes the value.
- What lay over an encryption doesn't go along when the value is sent on: it covers the closed bytes, not the value.

## For security

- One over another binds the data by the hash of the first, of the kind **its signer** chose. There are two kinds, `keccak256` and `sha256`, so it holds. A weak kind added later would let a first signer show the others one paper and keep another.

## OPEN

- Ingi: 1, 2, 4 and 5.
- Architect: 2's cost in the tests; `verify` after a password; the reader's depth.

---

# Settled since (these replace what stands above)

**One set, nothing put back.** `identity.Sign` is told what it signs over, the list or none. The old list stays on the Data until the new one is set in its place, so a closed value keeps its mark. `Encode` and the `sign` step hand `Signature.Without(identity)`, `encrypt` the list as it is, a snapshot, a setting's row and `give` none.

**From the architect**: the tests may be changed to `.First`, or `.Last` where a test is on the sender, in a commit of its own; `verify` after a password and a changed value are as meant; the reader goes 32 levels deeper, for one kept as a value too.

**From security's v22**
- **L1**: a signature's hash is of a kind signatures are allowed, asked in `Covers`: `keccak256` and `sha256`. A kind added to `crypto.hash` later isn't one by itself.
- **L2**: `Without` takes off only the unbroken run on top. [Anna, X, Eve] signed by X is [Anna, X, Eve, X']; [Anna, Eve, X] is [Anna, Eve, X'].
- **L3**: `Once` presents the nonces from the outermost inwards, and stops at the first that was seen.
  - The outermost seen: nothing under it is used up.
  - One under it seen: the outermost is used up, but it covers just that one, so that message could never open again. The same outer signature with a fresh one under it can't be made: it would no longer hold.
  - So no step that takes them all at once is needed. The test: a replayed inner one is refused; the same data under fresh signatures opens.
- **L4**, tests: 32 signatures over a value 60 levels deep; 33 is `SignatureTooDeep`, never an error of the json reader's; the same for one kept as a value.

**L1, as the architect ruled it** (in place of the check in `Covers` above): no list in `Covers`. A test pins the kinds of hash a signature takes, `keccak256` and `sha256`, and says why, so whoever adds a weak kind is stopped there. L3's order is ruled as written.
