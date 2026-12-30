# Trace 2: the encryption layer at the root of a file or a store row

Read at 1ecad2903. Reading only, nothing run. Rule 29 is traced as the architect's suggestion, not as settled.

**Answer:** the root is written in one place and read in one place, `Encode` and `Decode` of plang's format (`type/item/wire/kind/plang/this.cs`). A write can learn that something inside came encrypted from the pass that hashes it for the signature, which already meets every record. What `Encode` can't know today is that it writes a file or a row and not a message. That needs a fourth thing in the core, or a second place that closes.

## Where the root is

| | Write | Read |
|---|---|---|
| a `.plang` file | `channel/type/file/this.cs`, `Use` → `format.Encode(…, view)`, a view made for that send | `type/item/content/this.cs`, `Decode` → `format.Decode(…, origin: Path)` |
| a store row | `store/sqlite/this.cs:352` → `Encode(…, View.Store)` | `Hydrate` → `Decode(…, View.Store)`, no origin |
| a message | http, process: `Encode` with a view made for that send; a stream channel: `Encode` in `Out` | `Decode` in `Out`, no origin |

**Read:** nothing is missing. `Decode` checks the signature in async code, has the view and has the `origin`, so rules 25 to 28 can be asked there, after the check. The read before it is sync and only makes the closed value.

**Write:** `origin` has no twin. A file and an http body come with the same kind of view, so a view doesn't tell them apart. Only the store's does.

## How the write finds out, with no second walk

Today a write of an unsigned value passes over it twice: `identity.Sign` → `Digest` writes it all into the hash, then `Encode` writes it out. Both go through `Writer.BeginRecord` for every Data inside.

1. The hashing pass notes when it meets a Data with an `Encryption`. `digest.Add` makes that writer, and the digest is the crypto module's own class. The writer's `Hashed` is a bool today; if it holds the digest instead, the writer can tell it. No member is added.
2. Nothing noted: sign with that hash and write, the same two passes as today.
3. Something noted: that hash is thrown away. The value is written into bytes, closed, and the closed value is signed and written. The cost is one more pass, and only for what has to close.

For 2, `Sign` has to take a hash that is already made, or answer what the pass noted. `Identity` is the module's own class, so that isn't the core.

**Where it doesn't work by itself:**

- **The value is signed already** (`sign %report%`, or one that arrived). `Encode` signs nothing then, so no hash is made. It costs one pass of its own, in that case alone.
- **The root itself came encrypted.** The Data says so, and no pass is needed.
- **A file inside the value.** `Writer.Open` makes a new record from what the file held and drops what came with the read other than its properties. It would have to note `Encryption` there too.
- **A list added to a list** joins as a chunk, without its Data (`list.Enroll`), so a list that came encrypted loses the mark. What is in it would be saved open. The same for `Spread`. This is the one real hole I found.
- **Bytes that are pasted as they came** (a `wire` nobody opened) hold no mark. An encrypted value in them is closed already.
- **A snapshot** isn't written by `Encode`: its text is written by the goal's format, bare and unsigned (`snapshot/this.Wire.cs`). Rule 29 names snapshots, so that is a second place to close, or the rule leaves it out.

## Where a Data's `Encryption` has to go along

`Signature` travels in two members: `Take` (`data/this.Result.cs`; every `Copy`, `Clone`, `Settle`, `As`) and `Carry` (`data/this.cs`, from a read). `Encryption` goes in both, and **not** in `Changed`, which is what drops a signature. A write through a path (`set %order.total% = 9`) makes its new Data with `Copy`, so the mark stays, as the plan wants. To check when it is built: `variable.list`'s `Replace` also starts from a `Copy`, so a variable given a whole new value must not keep the old one's mark if it comes that way.

## Written as the layer, with no `@schema: data` around it

The one place both the hash and the write pass is `data.Output` (`data/this.Output.cs`) with `layer: true`. A signature's layer writes its value through it, and the hash goes through it. A Data whose value is a layer made here would write that value alone there. Two things follow:

- Properties are written with `layer: true` too (`Writer.EndRecord`), so "made here" (rule 33) must be asked, and a property's value is never the root. Otherwise an encrypted property stands as a bare layer in the middle of the value.
- **Reading it back:** the signature's reader reads its `value` with the data reader only (`data/schema/signature.cs`, case `"value"`). It has to ask which schema stands there, as `Wire.ReadCore` does at the root. It can hand the value's raw bytes to `Wire.ReadBuffered`, which is public and asks that, so it is a change inside that reader and no new member.

## What each way costs the locked core

Allowed: `Encryption` on `data`, `Encrypt` and `Decrypt` doing their work, the layer's reader (a class and its line in the schema registry).

| How `Encode` learns it is a file or a row | Adds | Without it |
|---|---|---|
| **A. `Encode` takes the `origin`, as `Decode` does** (the path; the store's view tells for a row) | **a fourth thing:** a parameter on `kind.Encode`, a public virtual, and on each override of it | B or C |
| **B. The file channel and the store close the value themselves**, before `Encode` | no member; one line in each | `Encode` hashes too late, so each write to a `.plang` file or a row has one more pass to find out, needed or not. And two places know about encryption, which rule 19 says none does |
| **C. A view for a file** | a fourth thing too, and a view says what is shown, not where it goes | |

I would take A. It is the same fact, under the same name, on both sides of one format, and closing then stands in the one place that opens.

**Nothing else needs a fourth thing.** One choice inside `data.Output` is worth your word: it has to know that its value is a layer. Asking the value for its type there is a type check in a door every Data goes through. A virtual on `item` would be the clean way, and would be a fifth thing in the core.
