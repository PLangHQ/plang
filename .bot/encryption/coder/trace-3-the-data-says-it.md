# Trace 3: does a Data's own `Encryption` say that its value stands as the layer?

Read at 7fb9a0711. Reading only, nothing run.

**Answer:** yes, with no type check and no new virtual, but "it has an `Encryption`" isn't enough. The question is whether the value it holds **is** its `Encryption`, the same object. One case doesn't fit yet: a layer that arrives and stays closed.

## Why the same object

| The Data | `Encryption` | Its value | Written at the root as |
|---|---|---|---|
| `encrypt` made it, or the closing write did | the layer | that same layer | the layer |
| arrived and opened (`%order%`) | the layer it came in | the order | open when sent; closed again when saved |
| arrived and stays closed | none, by the plan | a layer | a value inside a `data` |

The first two both have one. `ReferenceEquals(Encryption, Peek())` in `View.Record` (or in `data.Output`) tells them apart. The hash and the write both pass there, `digest/this.cs:42` and `Encode`.

**The object stays the same** through `Copy`, `Take`, `Settle`, `As`, `Face` and `From` (`data/this.cs`): each hands on `_item` itself. Two make another one:

- `Data.Clone` clones the value, and `item.Clone` is a deep clone unless a type says otherwise. The encrypted value answers itself, as `source` and `clr` do. That is an override on the crypto module's own class.
- `Retype` (`set %y% = %secret% as …`) makes a copy with another type. The mark is then on another object, so the Data looks like one that was opened, and a save would close it a second time. It loses nothing, but it needs a test.

So a path that loses the mark leaves the value closed (rule 33). A path that keeps the mark and changes the object closes twice.

## What doesn't fit: a layer that arrives and stays closed

1. **The check of its signature needs the mark.** `signature.Covers` hashes the Data again, by writing it. The sender hashed the bare layer. With no mark the check would write `{"@schema":"data", …}` around it, and every message or file that is a layer would be refused as `DataHashMismatch`. So the reader has to set the mark, and `Decode` can take it off only after the check.
2. **Its signature stays on the Data.** `Encode` keeps a signature it is given. A file and an http body take the variable's signature along (`Settle` → `Copy` → `Take`); only a stream channel drops it (`channel/type/stream/this.cs:72`). Saved without the mark, the value would be written inside a `data` under a signature that covers the bare layer, and the file couldn't be read again.

Two ways out:

| | What a save writes | Cost |
|---|---|---|
| **A. The mark goes with the arrived signature** | while the Data holds that signature, the same layer under the sender's own signature: what the sender sent. When the app signs it, a value inside a `data` | the write asks two things instead of one |
| **B. `Decode` takes both off** | always a value inside a `data`, signed by the app | `%secret!signature%` is empty, so nobody can ask who sent it |

I would take A, if security agrees. Rules 25 and 28 ask who signed, so such a file is judged as it was when it arrived. But it can then open at a later read if its key has come since, where rule 33 says it stays closed until `decrypt`.

## A better word than `origin`

`location`. The same format already uses it: `Wire.Location` ("The location the bytes were read off"), and the signature's `Arrival` is born with it. It fits a place written to as well as one read from. `Decode` keeps `origin`; it is locked, and renaming it would be a proposal of its own.
