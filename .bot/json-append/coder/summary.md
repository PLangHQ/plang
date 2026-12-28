# json-append — coder

**Version:** v1, on the architect's plan (`.bot/json-append/architect/plan/start.md`).

**What this is:** `append %order% to orders.json` adds to the list in the file, and a file is written by one step at a time.

## What was done

**One writer at a time.** `app/type/item/path/file/filesystem/lock/`: the files being written, each with its lock, by where
the gate said the file is. The root app's file system holds them; a sub app's asks its maker's, an overlay its disk's. The
path waits for the lock around each write (`this.Operations.cs`: save, append, copy, move, link); a stream (a download, an
unpack) waits for it itself, once the content is here. The value is judged, opened and encoded before, so nothing of the
program runs while a lock is held. A lock nobody holds or waits for isn't kept.

A read of a whole file waits for the lock too, so it never sees half a write. It waits inside the disk's `Read`, once the
file is open: a pipe opens only when both ends are there, and its writer holds the lock, so a pipe (and a device) is read
with none. What holds a lock and needs the content opens it with `Open`, never `Read`. What is read as it streams (a copy's
source, a pack, a file sent) waits for nothing.

**json knows how it's added to.** `kind.Append(value, file)` answers what the file ends with and from where; the disk writes
it (`filesystem.Append(place, end, from)`). Every kind adds at the end and never opens the file. json: a list gets the value
before its `]` and only its end is read; one value becomes a list with it first; nothing there gets a list.

```csharp
var (from, end) = await Kind(context).kind.Append(bytes, () => filesystem.Open(place));
await filesystem.Append(place, end, from);
```

A `Prefix` and `Postfix` are part of what is added, and all of it must be one json value: a line break passes, a dash is the
error (decision 6). The error names the file (`NotAppended`), its cause says why (`JsonNotAppended`).

## Known
- An append that breaks halfway (a full disk) puts the file back as it was, and a file it made is deleted again (on Linux;
  elsewhere an empty one can be left). When that fails too, the error (`AppendLeftover`) says the file isn't as it was. A power cut in the middle isn't covered: a list can then be without its `]`.
- Two plangs on one folder don't see each other's locks (not in the plan).

## Next
The builder teaches `append` to a `.json` file, and measures `append line %order% to orders.json`. Then the review.
