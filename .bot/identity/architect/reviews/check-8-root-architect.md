# Check 8: a failed %MyIdentity% read stays failed — the architect's own trace

Written before reading the codeanalyzer's, to compare. The coder's test is red at 9e9bfb3f2, from its probe.

## The chain

1. **A failed read stays failed:** the error is on the `myidentity` DynamicData that variable memory keeps, one per memory (`_system[name]`, `variable/list/this.cs:306`). Every read gets that same object (`Get`, `:318-320`; the coder's probe: `ReferenceEquals` true).
2. **Who writes it:** `Self.Value(data)` fails the Data it is asked through (`self.cs`, `data.Fail(target.Error!)`). That's the item convention: a value that can't answer fails the Data it was asked through (`type/item/this.cs:137`).
3. **Why `Self` is handed the stored Data:** `computed.Value(data)` hands its holder down to its answer: `await Compute(data.Context).Value(data)` (`computed.cs:34-35`, 81's locked line). Before 81, the computed returned its answer without asking it, so nothing could fail the holder.
4. **Why nobody saw it before:** the other system variables' answers (`Now`, `GUID`, `app`, `context`, `Identity`) never fail. `Self` is the first answer that can fail.
5. **The shape:** a read's outcome is written onto an object every reader shares. The item convention assumes the Data a value is asked through is the reader's own; a dynamic variable's stored Data isn't. The rule that names it: "a run never writes an object its app shares" (CLAUDE.md, branch rules).

**Root:** a dynamic variable hands every read its one stored Data, so a read's failure lands on all reads. Its own contract is "a Data found at every read" (`data/this.cs:946-951`), so a read should get the Data found now, its own.

## The coder's options against it

- **a** (Self throws instead of `data.Fail`): fixes `Self` only. The next computed answer that can fail repeats it, and it breaks the item convention ("a failure surfaces as Error, never a throw into a courier", `data/this.cs:361`).
- **b** (memory hands a read its own Data): at the root. Locked core (variable memory, data), so it's Ingi's.
- **c** (clear an Error at the next read): a second rule hiding the first; no.

Mine: b. To confirm before Ingi: whether a step reaches the stored Data (an `is` compare follows it and opens it, `Operator.cs:174-182`), and what `set %me% = %MyIdentity%` holds after b (today `Replace` keeps the DynamicData itself, `data/this.cs:992-993`).

## Other places like it (Ingi: "are there other places like that?"), my own first pass

- **`%Identity%`, the same bug:** `identity.cs:6` answers `context.Actor.Identity`, which for the System and for a local start's User is the same `Self` (`system.cs:14-15`, `Executor.cs:46`). A failed read stamps the stored `identity` DynamicData the same way.
- The other system variables (`Now`, `NowUtc`, `GUID`, `app`, `context`) answer final values that don't fail.
- A program's Data, shared by every run: `Settle` already asks a copy for that reason ("this Data may be a program's, shared by every run", `data/this.cs:158-159`). Whether `Value()`'s rebind (`:371-372`) or `Open`'s narrow (`:393`) writes a program's Data from a run: sent to the codeanalyzer's sweep.

**Why I didn't find it in my 81–83 read:** I read `self.cs` whole and checked who asks and who answers, but not what each door writes, or onto whose object. The codeanalyzer flagged it as an unprobed check; I didn't flag it at all.

## Comparison with the codeanalyzer's (read after mine was pushed)

- **The same chain**, sharper in its: the answer is fresh, but the holder keeps the old outcome (`Value()` never clears an `Error`, `Success` is `Error == null`, `data/this.Result.cs:62`). A step reaches it through `source.cs:182`. `%Identity%` is the same.
- **Its pick:** a (`Self.Value` throws). Probed: with a failing store then a repaired one, every read recovers. **Mine:** b. Both now wait: Ingi says `Self` itself is the wrong architecture (a stand-in that holds nothing), so a fix inside `Self` may go with it.
- **Wider than identity (by reading, not probed):** any variable holding an item whose `Value(data)` fails (a file or url content, a source, `base64`, `duration`, `culture`) stamps the variable's own Data, and nothing resets it. Sent to the codeanalyzer to probe: a file variable that fails, is repaired, and is read again through a step.
- **Its why-not-before:** it saw it in v4 ("not probed") and left it as a note. What would catch it: for every `Fail`/`Error =`/rebind inside a door, who owns the Data it is handed; a "fail, repair, read again" test kind; a smell name for an outcome written on a shared holder.

## The wider shape, probed (the codeanalyzer): a file variable is poisoned for the run

A variable `doc` holds an unread file; the file is deleted; a step that opens `%doc%` fails (NotFound, right). Then the file is made again: every later read still fails, and `doc` holds a null item. Two writes onto the variable's own Data, which every read gets (`source.cs:182`, `resolved.Value()` on the variable's Data):
- `content/this.cs:90-93` fails the Data it is asked through (`data.Fail`), so the variable keeps the Error;
- `data/this.cs:371-372` keeps the answer when the item is cacheable, and a failure's answer is `Empty`, so the variable's file reference is replaced by null. The file item itself would have retried (`content/this.cs:112-117`), but nothing holds it any more.

**The shared root with check 8:** a read writes its outcome onto the Data that holds the value, which outlives the read. `Self` shows the first write, a file both. It's in `data` (locked core: a behaviour fix inside it), so it is its own item for Ingi, after `Self`'s root. The parse case (`source.cs:227-260`) is not probed.
