# json-append — code review (at 12b1d52a0)

Patterns: the value answers (the kind says how it is added to), one door (the disk writes). **No blocking finding in the code. The bench is still to run**, so no `verdict.json` yet.

## Checked and fine

- **The lock.** Save, append, link, copy, move, a folder's copy and the stream write each take it once. Nothing under it takes it again (the disk's and the overlay's `Copy` and `Move` take none), and nothing of the program runs under it. A sub app and an overlay reach the root's.
- **json's `Append`** (run): `.JSON`, a `]` in the last row, a trailing comment, a byte order mark, 70 levels of nesting. Nothing that plang reads as valid JSON is broken or refused. A refused file stays as it was.
- **Locked core, added:** `kind.Append` and json's override (decision 7), the disk's `Append` with its new shape and the internal constructor (5), the lock (3). Nothing else.

## Findings (none blocking)

1. **When putting back fails too, nothing says the file is broken** (`path/file/filesystem/this.cs`, `Append`'s `catch`; by reading). A second exception from `SetLength` or the rewrite replaces the first, the new file isn't removed, and the step's error says nothing about the file. Fix: `try` around the put-back, and answer the first cause with "the file isn't as it was".
2. **`isThere` is asked by name before the file is opened** (by reading). A file another program makes in between is opened, and a failed append deletes it. Small window, only on a failure. `Opened` already knows whether it made the file.
3. **A move to another disk doesn't lock what it takes away** (by reading): a row appended to the source between its copy and its delete is lost. The lock covers writes that land, as decided (4). To the backlog.
4. **A write to a pipe or device holds the lock while its content still arrives** (`Write(place, stream)`, the two early branches). A download to one holds others for its whole length.
5. **Names:** in `lock/list/this.cs` the variable `file` holds a lock. `_maker` holds, for an overlay, the disk under it, which made nothing. In `kind/json/this.cs`, `row` is the file's one value, `whole` a stream and `Whole()` a check.
6. **`kind.Append` answers an error by throwing**, and the path wraps it again. Its `catch (AppException)` also turns a `PlaceMoved` from opening the file into `NotAppended` (kept as its cause). The signature has Ingi's yes; noted, not asked for.

## The change to 4160ecc32 (read, nothing run)

No way to stand still for good: no holder of a lock reads through `Read`, and `Read` takes nothing under its own. Findings 1, 2 and 5 are done.

- **To confirm with a probe:** disk `Copy` opens its target `FileShare.None` (an exclusive flock on Linux). `Read` now opens before it waits, so a read during a copy onto the file would fail rather than wait, and a copy onto a file a reader has open would fail. Fix: `Share = ReadWrite`.
- `Read` waits with `default`, so a cancelled or timed-out step keeps waiting (the plan's "The end"). Not blocking.

## The copy fix, 43a9b6b27

The target is open for others, the copy writes over it and cuts afterwards, and the same place is refused by name. A hard link onto itself keeps its content.

- Not blocking (by reading): a copy over a file that breaks halfway now leaves the new beginning with the old file's tail, where it left a short file before. The step still errors. Fix: cut at the position reached when it fails.

## Tests seen red (each reverted)

| Broken on purpose | Red |
|---|---|
| `Read` doesn't wait | FileLockTests, 3 (read during append, save, copy) |
| the put-back and the cut taken out | AppendTests, 3 (halfway: `.json`, `.jsonl`, `.txt`) |
| the lock holds nobody back | FileLockTests, 13 |

## Backlog (not caused here)

- plang doesn't read a `.json` file that begins with a byte order mark (run: `read` fails `MaterializeFailed`), so `append` refuses it as "no valid json", and appending a value read from one fails `JsonSerializeError`. Windows editors write that mark.

## Tests

Not yet seen red: the run was stopped once for low memory and then timed out (load up to 98). Edits reverted both times, tree clean. To run with the bench, when the machine is free.
