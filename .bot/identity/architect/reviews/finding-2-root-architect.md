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
