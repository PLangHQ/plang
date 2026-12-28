# read-memory — coder

**Version:** v1, on the architect's plan (`.bot/read-memory/architect/plan/start.md`).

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

## Tests

`PLang.Tests/Modules/App/Modules/file/ReadIsLetGoTests.cs`, 16 cases, all green. 11 are red with both changes undone (20 of
20 alive). 5 are guards. Row 3's tasks side by side is one of them, not a red as the plan expected: a task's context ends
with the task, so its tables hold nothing.

Classes around it, on the final production code: Modules 2882, Types 214, Wire 235, Data 250, Runtime 503 passed, 0 failed,
7 skipped. The class filter was wide and took in most of Modules. The full run (`dev.sh full`) and the plang tests were not
run, as the task said.

400 reads one after another of a 1.09 MB file, 1 GB cap (own program after the tester's, sequential):

| | result | peak |
|---|---|---|
| before | out of memory after 11 s | 1,096 MB |
| after | 400 reads, 27 s | 148 MB |

## Found beside it
A url's content isn't opened by a step into it: `read https://…, write to %orders%` then `%orders[0].id%` answers
VariableNotFound ("a url has no '[0]'"), where a file's works. In `.bot/architect/backlog.md`.

## Next
The review (codeanalyzer).
