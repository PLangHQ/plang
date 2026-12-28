# Decision 49: is the rule enough? (by reading, nothing run)

The rule (act on the judged place, look right before each touch) closes what was run and the architect's two cases. Where
it doesn't reach:

1. **A folder a program is held to** (`terminal/code/Sandbox.cs`). `Allow` opens the rule's path with `O_NOFOLLOW`,
   which guards the last part only; `Take`'s real-path check is before the gate's events. A parent swapped for a link
   holds the program to where it leads. This door can be closed whole: after the open, read where the descriptor is
   (`/proc/self/fd/N`) and compare with the judged place.
2. **A stream's write** (`filesystem.Write(stream)`: download, pack). The content streams for as long as it likes, then
   the side file is renamed onto the place. The look must be right before that rename too, not only before the first
   byte; and the method's own `p.Landing` must not follow anew. No row (66-71) has it.
3. **Opened by others, by name:** the program and its working folder at spawn (49c; the look belongs at the spawn, after
   `folder.Authorize`'s events and the arguments, not in `Locate`), and sqlite's `-wal`/`-journal`, opened for as long as
   the store lives. An app can't replace a folder on the way to its own `.data`, so sqlite is theory.
4. **No link needed:** a folder move is one rename, so what arrives in the folder after the walk goes with it, a store
   made meanwhile included. Narrow.
5. **`/dev/stdout`** must be opened by its written name; say the look as "what is about to be opened still lands at the
   judged place".

**Closing the window itself** (2nd question): for anything opened, look after the open instead of before: open without
truncating, read the descriptor's path, compare, then truncate or read. Exact, no new API beyond a `readlink`. Delete and
rename would need `unlinkat`/`renameat` on a checked folder descriptor. I measure the window when 49 is built.
