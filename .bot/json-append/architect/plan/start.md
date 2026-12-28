# json-append

`append` to a `.json` file adds to the list in it, and one file is written by one step at a time. Ingi's design, 2026-12-28, out of the talk on `file.append` (`two-answers`).

**Two hours**, from when the coder begins. Worked the lighter way, as `two-answers`: only what's here, one review at the end, small fixes tested by the coder. No permission, key or signature is touched.

## Why

`append` adds text at the end of a file. In a `.json` file that leaves two values after each other, which is no JSON. `two-answers` stops such a step with an error; this branch gives it its meaning.

## What the developer sees

```plang
- append %order% to orders.json
- read orders.json, write to %orders%
- write out %orders.id%
```

| The file | After the append |
|---|---|
| isn't there, or is empty | `[{"id":1}]` |
| `{"id":1}` | `[{"id":1},{"id":2}]` |
| `[{"id":1}]` | `[{"id":1},{"id":2}]` |
| one value that is no valid JSON, or a list that doesn't end as one | an error that names the file, and the file as it was |
| a list that is broken before its end (`[{bad]`, `[1,]`) | added to, and as broken as it was: only the end is read (decision 8) |

- A step that read the one order still works: `%orders.id%` on a list is its first row's (`type/item/list/this.cs`, `Get`).
- Two steps that append at the same moment both land, whatever the file.
- A `.jsonl` file is added to as today, a line each.

## Stage 1: one writer at a time

Plang's file system holds a lock for each file that is being written: a step that wants to write waits until the one before it is done. Ingi: "now I'm locked and now I'm released, and then the other process can continue". `channel/type/stream/this.cs` does the same for output, one lock for its one stream.

- **Who takes it:** every write that lands in a file: `save`, `append`, a copy or a move onto it, a download, an unpack. A read of a whole file waits too, or it sees half an append (decision 9); what is read as it streams doesn't. Two files never wait for each other.
- **For how long:** while the bytes land, and no longer. The value is judged, opened and encoded before (the file channel's `Use`), so nothing a value runs when it's read happens inside. A step holds one lock at most, so two steps can't wait for each other.
- **Which file:** the place the gate answered, so a link and what it leads to are one.
- **Whose:** each app has a file system of its own (`actor/this.cs`, `origin/code.cs`), and a sub app may write the same file. So the locks are the root's, found by the first who asks, never a static.
- **The end:** a write that fails gives it back; a step whose run is cancelled or timed out stops waiting; a lock nobody holds or waits for isn't kept, or an app that writes many files keeps growing.
- **Not here:** two plangs started on one folder. They can't see each other's locks. That is the operating system's file lock, in the same place, when somebody needs it.

## Stage 2: json knows how it's added to

- **The file's kind answers how a value is added to it,** and `append` never asks whether the name ends in `.json`. Every kind adds at the end, as today; json has its own way.
- **A list:** the last `]` is written over with `,`, the new value and `]`. Nothing before it is read or written, so a big file costs what a small one does. An empty list gets no comma.
- **One value,** whatever it is: the file is read, and written whole as a list with the value first. Once in a file's life.
- **Which it is:** its first character that isn't a space. One that begins as a list and doesn't end as one is the error, and nothing is touched.
- **A list appended** adds its rows, as it does in `.jsonl`.
- **`append line` to a `.jsonl`** gives no `Postfix`: a record ends its own line. The builder measures it with the rest.
- **`Prefix` and `Postfix`:** all of what's added, they and the value, must be one JSON value. A line break is only a space in JSON, so `append line %order% to orders.json` adds the order; a dash or a comma is an error, and the file is as it was.
- All of it, the look and the write, is under stage 1's lock.
- To a url it stays a POST: the server decides.

**On the locked core,** with Ingi's yes ("Okay, let's go for it", 2026-12-28), told to him as: a method on the JSON format that says how a value is added to a file (then `Append` on every kind, decision 7), a method on the disk class that writes over the end of a file, and the lock on plang's file system. Anything beyond these three is asked first.

## Tests

Plang, in words, at `test/plan/json-append/module/file/append/`, by the test designer, before the code:

1. the first append makes a list
2. a file with one order becomes a list, the first order first
3. a list grows
4. after an append, `%orders.id%` is still the first order's id
5. a `foreach` that appends in parallel: every row is there, in `.json` and in a `.txt`
6. appending a list adds its rows
7. a `.json` file that isn't valid is an error, and is as it was

C#, by the coder: an empty list; spaces and a line break after the `]`; an append to a list that reads nothing before its end (bytes pinned between the two states); a link and its file share a lock; a sub app and its maker share it; a failed write and a cancelled wait give it back; nothing is kept when nobody writes; a value that writes to the same file while it's read doesn't stop for good.
