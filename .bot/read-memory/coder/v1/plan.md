# coder v1 — plan (branch read-memory)

Follows `architect/plan/start.md`. Two private changes in the source classes, nothing on the locked core.

## `_opened` (`kind/json/source.cs`): held weakly
`ConditionalWeakTable<context, WeakReference<item>>`. Kept while somebody else has it; the entry no longer keeps the
parse alive, so parse -> history -> content -> table is no longer held by the living context.

## `_read` (`type/item/source.cs`): what is read is read off a content of its own
A write that never comes can happen, by these doors:
- a stream channel's write cancelled while it waits its turn (`channel/type/stream/this.cs:73` opens, `:76` waits);
- unread plain bytes saved to a file (`channel/type/file/this.cs:45` opens, `:48` writes `Plain` and never the value): a
  step that succeeds;
- a send stopped by its judge, or a format that refuses, after the value was opened.

It must be held strongly until its write, so weak is out. `Open` reads through a copy of the source that holds no table:
the value's history then names the copy, never the source whose table holds the value. Only `Open` pays for the copy.

Not chosen: the copy for both tables (one more object per value read, and a kept parse would get a new prior each
time it is asked); the context holding the parses (a new member on the locked core).

## Tests
`PLang.Tests/Modules/App/Modules/file/ReadIsLetGoTests.cs`, the plan's nine rows; 1 to 6 seen red first.
