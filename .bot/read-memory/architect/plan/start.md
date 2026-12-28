# read-memory

A json file that was read and looked into is let go when nothing holds it any more.

**Status:** done, 2026-12-28. The first part was built on planghost, the loop's part here; what holds is in the log, `../summary.md`, decisions 5 to 8. 400 reads of a 1 MB file side by side peak at 254 MB, one at a time at 134 MB; before, both ran out of 1 GB.

**How it's worked:** the lighter way, two hours, one review at the end. C# only: no teaching, no `.goal`, no `.pr`.

## Why

```plang
- read orders.json, write to %orders%
- write out %orders[0].id%
```

A program that does this in a loop runs out of memory. Each round keeps the file's content and all that was parsed from it until the program ends, though `%orders%` is written over each time. A 988 KB file keeps 11,187 KB for each read (the codeanalyzer, run, 20 of 20 reads still held). A file that is read and never looked into keeps about 10 KB.

It's older than `json-append`: the same on runtime2 4aee30b31 (the tester, run).

## The cause

A json content that hasn't been read keeps what it parsed to, one for each context that asked (`_opened`, `type/item/kind/json/source.cs:21`). The table is meant to go when the content goes. It never does:

1. the context lives as long as the run, and what a `ConditionalWeakTable` holds for a living key is alive;
2. what it holds is the parsed value, whose history holds the content it came from (`type/item/source.cs:212`);
3. that content holds the table.

So the parsed value holds the table that holds it. Proved by a run: with `_opened` emptied by reflection, 1 of 20 is alive, the one still in the variable.

**The same shape beside it:** `_read` (`type/item/source.cs:367`), what a write opened. It's taken out by the write that opened it, so by reading it stays only when that write never comes (it failed in between).

## What must hold

- When no variable, no step and no other value holds what was read, nothing else does. Both tables.
- **The parse is still kept while it's of use:** `if %orders%` and then `%orders[0]%` parse once, as today. A second parse after the memory was cleaned up in between is fine.
- A parse is never handed to another context, as today.
- What a write opened is there when the write comes, always. If it could be let go in between, the value would be written as its characters instead of as what it stands for.
- The value still knows what it came from: `is json`, `!path` and an image's path answer as today.
- **The locked core gets nothing.** No new member on the context, on `item` or on the history. If it can't be done without one, stop and say so.

## Ways to cut it

The coder decides, with the reason in the report. None of these has been tried.

| Cut | For | Against |
|---|---|---|
| `_opened` holds the parsed value weakly | the smallest, private, and says what it is: kept while somebody else has it | not for `_read`, which has to hold until its write |
| the value's history gets a copy of the content that holds no tables (the codeanalyzer's) | covers both tables | one more object for each value opened, and the history no longer holds the very content it came from |
| the context holds the parses, keyed by the content | a weak table handles that way round | a new member on the locked core |

I lean to the first for `_opened`. For `_read`, see first whether a write that never comes can happen at all, and by which door.

## Tests

C#, each red before the change except those marked as guards.

| # | What | Expected |
|---|---|---|
| 1 | a json file read into one variable 20 times, a field read each time; then a collection | at most the last content is alive |
| 2 | the same, but asked only whether it's empty; the same, compared with another | the same |
| 3 | the same through a goal call, and in tasks that run side by side | the same |
| 4 | the same with an answer from an address, and with a value set `as json` | the same |
| 5 | written out each time | the same |
| 6 | a write that fails after the value was opened | nothing kept |
| 7 | guard: `if %orders%`, then a field, with no collection between | parsed once |
| 8 | guard: `%orders% is json` and `%orders!path%` after a field was read | as today |
| 9 | guard: one content opened in two contexts | two parses |

Test for what is alive with weak references, never for bytes: a count of 1 against 20 can't be mistaken.

**At the end, once:** the tester's program from `json-append`, 400 reads of a 1 MB file with a cap of 1 GB, which ran out of memory before.
