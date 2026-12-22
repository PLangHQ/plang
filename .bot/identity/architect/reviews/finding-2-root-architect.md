# Finding 2's root: a signed %MyIdentity% moves after `set default` — the architect's own trace

Written before reading the codeanalyzer's, to compare. Bound by Ingi's rule: `data.Peek()` is never awaited.

## The chain, from the code (at 9e9bfb3f2)

1. **The signed value moves.** Sign settles the data (`data/this.cs:146-155`). `%MyIdentity%` is a reference, so the settle copies the Data it names: `answer = named.Copy(Name, named._context)` (`:151`). "Nothing is read through a value door" for a reference (`:133-135`).
2. **The copy holds the pointer.** `DynamicData.Copy` "captures the current answer" with `_cell.Compute(ctx)` (`data/this.cs:995-1001`), and `%MyIdentity%`'s answer is `context.App.actor.list.System.Identity` (`myidentity.cs:6`): the `Self` pointer.
3. **The pointer is never content.** `Self` holds nothing, is never kept (`Cacheable => false`), and every copy is itself (`Clone() => this`) (`self.cs:23-65`). Each write asks the identity code again (`self.cs:44-49`), so the signed Data writes B after the switch.
4. **Why a pointer:** the app's identity is an awaited answer (a first run makes it, `Default.cs`). `%MyIdentity%`'s answer comes through a door that can't wait (`computed`'s factory, `computed.cs:13`, read by `Peek()`, `data/this.cs:988`, never awaited). The pointer bridges the two: it is handed out at once, and asks later.
5. **Why it stays fixed elsewhere:** every other value becomes content when it is used. `%Now%`'s copy captures a datetime; a template renders through the value door (`Rendered`, `:160-167`), which is why the letter holds A; a file is read by its first use and then kept. The pointer is the one value that never becomes content.

**Root:** an awaited answer is handed through a door that can't wait, by a value that never becomes content. Everything plang does with a value (copy, sign, store, compare) assumes the value is content once used.

## The shape of the fix (not code yet)

`Self` becomes content on its first use and keeps it, the way a file reference does: `Cacheable` true, so the holding Data takes the identity when it is first opened. To keep "`%MyIdentity%` follows `set default`", each read of `%MyIdentity%` hands a new pointer, never a stored one. Then:

- a signed `%MyIdentity%` is opened when its hash is written, and holds A from then on;
- `%MyIdentity%` read twice, across a switch, gives A and then B;
- `set %x% = %MyIdentity%` holds a pointer that becomes the identity at x's first use, as `set %f% = %file%` does.

Open before it's code:
- the System's `Identity` is stored once (`actor/this.cs:129`, `??=`), and a local start copies it to the User (`Executor.cs:46`, `test/list/this.cs:187`). A stored pointer that keeps its first answer goes stale after a switch. What answers a local User's `%Identity%` without a stored pointer?
- whether the write door opens through the Data, so that the identity is kept, or asks the item directly (`self.cs:44`).

## Comparison with the codeanalyzer's trace (read after this was pushed)

- **The same chain:** settle → `named.Copy` (`data/this.cs:151`) → `DynamicData.Copy` captures `Compute` → `System.Identity` is the `Self` → `Self.Write` asks again on every write. Why a pointer at all: the answer must be awaited, and `Peek`/`Copy` can't wait.
- **Its root:** `Settle` captures through the sync `Copy` and keeps a deferred item unopened. **Its fix:** in `Settle`, open an `IsFinal: false` item after the copy (four lines). Proven by mutation: all three signs verify after a switch.
- **My concern with it:** `Settle` has twelve callers (a set, a call, `list.add`, `foreach`, the views). Opening every non-final item there reads a file, source, list or dict at a set or call, against Settle's own rule "nothing is read through a value door" (`:133-135`), and puts the decision in data, about its item (pattern 8).
- **Mine, sharper after reading the code:** the value answers whether its holder keeps what it answered: `Cacheable` (`type/item/this.cs:358`, read at `data/this.cs:371`). `Self` says false (`self.cs:23`), so no Data ever keeps the identity it opened. With true, a Data that opens `Self` keeps A, as a file's content is kept; the `Self` on the actor holds nothing and never changes; `%MyIdentity%` stays fresh per read (its DynamicData holds the computed, not cacheable). One line. Not proven: sent to the codeanalyzer to probe as a mutation.

## My fix probed: it failed, and where

The codeanalyzer ran `Self.Cacheable => true` as a mutation: the signed `%MyIdentity%` still moves. The link I missed: the hash writes the Data through `Record` (`View.cs:79-84`, `data.Peek().Output(writer)`), not through `Template`/`Open`, since a Data holding `Self` holds no variable. No Data door is ever asked, so there is nothing to keep.

**The next link of the chain:** the signer sends a value out (into a hash and a signature) and never uses it. Every other layer that sends a value out opens it at the last moment (CLAUDE.md "A value always writes itself"; the file channel, `channel/type/file/this.cs:38`).

**Candidate, both existing doors:** `Self.Cacheable => true`, and the signer uses what it signs (`await data.Value()` after its settle, `Ed25519.cs:34`), so the Data keeps A. Sent to the codeanalyzer to probe, with the sweep and `plang --test`. Its own second form, a flags check in `Ed25519` (`Cacheable: false, IsFinal: false, HasVariable: false`), works by probe, but it is a check about the item made by the signer (pattern 12).

## Agreed (the codeanalyzer's probe of the two lines)

Both mutations applied: the three signs (`%MyIdentity%`, `%me%`, `%Now%`) verify before and after `setDefault`; `%MyIdentity%`, `%me%` and `%Identity%` answer `second` after the switch. The C# sweep (Modules 1509 / 1 baseline red, Types 1049, Wire 656, Data 882, Generator 191, Runtime 1517) and `plang --test` (324 / 323 / 0 / 1 skipped) are the same as 9e9bfb3f2. The codeanalyzer picks the two lines over its flags form: they ask the item. Its two checks go with the fix as tests: `me` opened through `Value()` before the switch; signing a file reads its content (intended: a signature hashes the content).

## 86's open breaks five pins (the coder, from runs)

With the mock signer given 86's open too, five tests that were green at 9e9bfb3f2 go red: a path-backed image loads and a directory lists inside an encode (sign-if-missing at the wire, `wire/kind/plang/this.cs:38`, signs every unsigned write, and the signer now opens it), and a file narrows to text. The codeanalyzer's probe and sweep didn't show it because the suites sign with the mock (`PLang.Tests/Shared/TestSigning`), which doesn't open. So 86's open puts every wire write's content open before the channel, against "a value's content is opened at the last moment by the layer that sends it out".

**What it says:** the open was needed only because `Self` is a value that writes differently each time. Another fix at the spot of the stand-in, spreading to every signed write. With no stand-in, signing needs no open: 86 waits on `Self`'s root.

**My miss:** I proposed the open without asking where else the signer runs (every unsigned wire write). The test I relied on ran with a mock that doesn't do what the real signer does.
