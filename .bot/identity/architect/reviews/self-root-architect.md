# What replaces Self — the architect's own trace

Written before reading the codeanalyzer's, to compare. Ingi: `Self` is the wrong architecture, a stand-in that holds nothing. Bound by: `Peek()` is never awaited; "myidentity is just content"; a local run's `%Identity%` is the app's, a request's whoever signed it.

## The chain

1. **What `Self` caused:** a signed pointer moves (finding 2); the open meant to fix that loads files at every sign-if-missing write (86's five pins); a failed read stamps a Data every read shares (check 8). Three fixes at three spots, all about one value that is not content.
2. **Why a stand-in:** the app's identity has to be awaited (`Default` reads the identity setting and makes one on a first run), and two doors that can't wait ask for it: the system variables' factories (`myidentity.cs:6`, `identity.cs:6`, both `DynamicData` with a sync `computed`) and the actor's `Identity` property (`actor/this.cs:129`), which the start copies (`Executor.cs:46`, `test/list/this.cs:187`).
3. **Why those doors can't wait:** a system variable is one stored Data per memory, made at its first ask (`variable/list/system/this.cs:35-38`), and every read is handed that object (`variable/list/this.cs:303-306`, `Find`). Its answer is computed through `Peek`'s sync cell, because the stored object must answer `Peek`.
4. **But the read door can wait:** every read of a name goes through the memory's `Get` (`variable/list/this.cs:318-320`), which returns a `ValueTask`, from `Variable.Start` (`variable/code/Variable.cs:27`), which awaits it. And plang already answers a name worked out per asker this way: a `!` name the memory doesn't bind runs its shortcut, awaited (`Variable.cs:30-31`). The memory's sync `Peek(name)` is diagnostic only (`:293-299`; one use, `!data`, `app/this.cs:135`).
5. **The shape:** a system variable is stored as one Data per memory, so its answer must come through a door that can't wait. An answer that needs loading then needs a stand-in.

**Root:** `%MyIdentity%` is a stored Data whose answer is computed sync, while the read door that hands it out could await it.

## The shape I'd take

A read of `%MyIdentity%` is answered at the read, through the awaited door, as that read's own Data holding the identity: content. No stored Data, no stand-in.

- `%MyIdentity%`: the memory's `Get` awaits the identity code's `Default` and answers a new Data holding the identity. Each read its own: a failure is that read's (check 8 gone); a copy, a sign or a set holds the identity itself (finding 2 gone, and 86 not needed); a switch is seen by the next read.
- `%Identity%`: who the actor acts for. A request's User holds whoever signed it, a stored fact (content). The System, and a local start's User, act for the app: their read answers as `%MyIdentity%` does.
- **Goes:** `Self` (`module/identity/type/self.cs`), 81's line in `computed`, the `myidentity` and `identity` DynamicData, the role's `Self` (`system.cs:14-15`), 86's two lines, check 8's fix.

Open before it's code:
- how a local start says "this user acts for the app" without copying a stand-in (`Executor.cs:46`). A stored identity would go stale after a switch.
- the system list is variable memory (locked core). This is a behaviour change inside it, with no new public member, I think; to confirm.

## Comparison with the codeanalyzer's (read after mine was pushed)

- **The same root:** a holder that can't wait (a property, a factory cell, the start's copy) was given an answer that must be awaited, so it holds a question; the memory's read door (`Get`, a `ValueTask`) can wait and should answer.
- **The same shape:** a read of `%MyIdentity%` answers a new Data holding the identity, at the read; nothing holds it. `Self`, the two DynamicData cells, 81's `computed` line, 86's two lines and check 8's fix go.
- **Better in its:** the open question I left (how a local start acts for the app) answered by the element: the actor's identity is the role's answer (pattern 4). The System's role and a local start's User's role ask the identity code; a request's role answers the identity it was started with. So the start's copy (`Executor.cs:46`) goes. And the consumers to check: `variable/list/this.Snapshot.cs:9` lists `MyIdentity` among the always-fresh cells; `list/this.cs:378,406` enumerate the system names; a task's memory falls through to its caller's, and the asked names must answer in the asker's own context.
- **Locked core, both:** the memory's `Get` (a behaviour of an existing door, two cells removed) and the actor's `Identity` becoming the role's awaited answer (an `app` member's shape): Ingi's.
