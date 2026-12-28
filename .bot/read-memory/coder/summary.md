# read-memory — coder

**Version:** v2, after the codeanalyzer's review of v1. On the architect's plan (`.bot/read-memory/architect/plan/start.md`).

**What this is:** a json file that was read and looked into stayed in memory until the program ended, though its variable
was written over. Now it is let go when nothing holds it.

## What was done

Two private changes; the locked core got no new member.

**`_opened` (`PLang/app/type/item/kind/json/source.cs`) holds the parse weakly.** The parse is kept while somebody else has
it; once collected, the next ask parses again.

```csharp
if (_opened != null && _opened.TryGetValue(ctx, out var weak) && weak.TryGetTarget(out var opened)) return opened;
```

**`_read` (`PLang/app/type/item/source.cs`, `Open`) still holds what a write opened strongly**, since it must be there when
the write comes. What is read is now read off a copy of the source that holds no table, so its history names the copy and
never leads back to the table. Only a value opened for a write pays for the copy.

```csharp
var copy = (source)Retype(Type);
copy._read = null;
var read = new global::app.data.@this("", copy, context: context);
```

**Can a write never come?** Yes. Both of these were seen to leak: a channel write cancelled while it waits its turn, and
unread bytes saved to a file, a step that succeeds (they land as `Plain`, and the value is never asked to write itself).

**Not chosen:** the copy for both tables (one more object for every value read, and a kept parse would get another prior
each time it is asked); the context holding the parses (a new member on the locked core).

## After the review (v2)

The review found the code right and one line of it untested. No behaviour changed; the production diff is comments in
`source.cs` (`_read` holds its value strongly, and why; the parse's summary now stands on `Value`; one stale comment gone).

- **`copy._read = null` has its test**, `OpenedInTwoContextsForNoWrite_IsLetGo`: two contexts open one value and neither
  writes. Without the line 40 of 40 opened values stay alive, with it none.
- **Row 7's guard shows row 7**, `AskedWhetherItIsEmptyThenRead_IsParsedOnce`: truth is asked first, then the value is read.
  Red when the parse isn't kept. It replaces `AParseStillHeld_IsTheOneTheNextAskGets`.
- `Retype` taking a source's tables with it is in `.bot/architect/backlog.md`.

## Reads side by side (after the tester's run)

400 files read by `foreach … in parallel` still ran out of memory: the loop holds every item's answer until the last item
has ended, and an item that went well answered with a Data of its own context, so all its variables stayed. Such an item now
answers with one of the loop's context (`PLang/app/module/loop/foreach.cs`, `Started`):

```csharp
return result.Success ? Context.Ok() : result;
```

An item that failed answers as before. Tests: `AnItemThatHasEnded_IsLetGo_WhileTheLoopGoesOn` (two cases, one returning the
value; 20 of 20 alive before, at most the running item's now), and a guard,
`ForeachChainTests.AFailureInAnItemSideBySide_IsTheLoopsAnswer_WithWhereItHappened`. Run on this change: ReadIsLetGoTests 19,
the foreach classes, the task classes in Runtime 48. The tester's 400 side by side and the full run come after it.

## Tests

`PLang.Tests/Modules/App/Modules/file/ReadIsLetGoTests.cs`, 17 cases, all green. In v1 11 of the then 16 were red with both
changes undone (20 of 20 alive). Row 3's tasks side by side is a guard, not a red as the plan expected: a task's context
ends with the task, so its tables hold nothing.

Classes around it, v2, by filter: Modules 1139, Wire 93 (3 skipped), Runtime 132, Types 43, Data 21 passed, 0 failed. The
full run (`dev.sh full`) and the plang tests were not run, as the task said.

Measured in v1, not repeated: 400 reads one after another of a 1.09 MB file, 1 GB cap (own program after the tester's, sequential):

| | result | peak |
|---|---|---|
| before | out of memory after 11 s | 1,096 MB |
| after | 400 reads, 27 s | 148 MB |

## Found beside it
A url's content isn't opened by a step into it: `read https://…, write to %orders%` then `%orders[0].id%` answers
VariableNotFound ("a url has no '[0]'"), where a file's works. In `.bot/architect/backlog.md`.

## Next
The codeanalyzer again (round 2). The full run is still owed before the branch lands.
