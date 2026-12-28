# permission-gate, decisions 49-62: cfc2f2c5d..abd967c7c

Read: `place`, the gate, `filesystem/this.cs` and `file/this.Operations.cs` whole; the changed lines of the overlay, http,
the archive kinds, terminal, browser, display, sqlite, channel, `give` and PLNG008. Paths are under `PLang/app/`.
**run** = a throwaway probe (deleted, nothing committed); **read** = not run.

## Verdict: FAIL on 1

## Blocking

1. **A file being rewritten is refused as a moved link.** `type/item/path/file/filesystem/this.cs:182-195` (`Opened`):
   a write that renames a new file in place (`Write(place, stream)`) leaves an already opened one named
   `<path> (deleted)`, which isn't `<path>`. One retry, then `PlaceMoved` (403, "a link on the way there was changed
   since"). No link exists. **run**, one file, 8 s:

   | writers at once | writes refused | reads refused |
   |---|---|---|
   | 1 | - | 0 of 8110 |
   | 4 | 180 of 23583 | 112 of 16951 |
   | 16 | 84 of 19061 | 77 of 21872 |

   A writer hits it too (`:263` opens the file that is there). Any other program that saves by rename does the same to a
   reader. And from a stream write it comes out of the verb as a thrown `AppException`, not an answer.
   One way: an opened file named `<absolute> (deleted)` whose link count is 0 was at the judged place when it was opened,
   so it is the place (no retry loop). The test: the four-writer case, no refusal.

## Not blocking

2. `filesystem/this.cs:178`: `Devices => ["/dev/", "/proc/", "/sys/"]` is a new array on every ask, and `Named` asks on
   every read, open and stat. A field. **read**; the bench will say what it costs.
3. `module/archive/type/archive/kind/oci/layer/this.cs:157-176` (`Emptied`): walks the whole tree (`Tree`'s `subfolder`
   is true by default), then keeps the top level by comparing folder names. `filesystem.List(place, "*", recursive: false)`
   is that list. **read**.
4. `PlaceMoved` leaves `Delete`, `Pour`, `Write(stream)`, `List` and `Transfer` as a thrown exception (their catches take
   IO errors only), though each can answer. CLAUDE.md "A program's error answers". **run** for the stream write.
5. `module/screen/type/screen/display/this.cs:71`: the look is after the display is built and its closing hooked; a
   refusal returns with the display not disposed and the note loop still waiting. **read**.

## Looked hardest, as asked

- **Listing (60): fixed, run.** 30 folders each linking to the others: 30 files in 1.7 s. A chain of 14 diamonds: its one
  file once, 69 ms, under the first links by name.
- **Copy by two handles:** a file copied onto itself is refused and keeps its content (**run**).
- **A link over a file, target a folder:** as the coder says, the last rename's failure loses the file; same folder, just
  written to, so hard to reach (**read**).
- **Pack's stat then gate, and a link into a store packed as its text:** no finding (**read**).
- The database's later connections open by name: in the coder's known limits.

## Re-read of the fix (313a6ba10): the blocker is gone

Read: the changed lines of `filesystem/this.cs` and `this.Authorize.cs` (`Touch`). 2 (the device folders), 4 and 5 are
done as said.

- **run**, one file, 4 readers, 7 s: replaced by rename 14,768 times, **0 of 127,360** reads refused.
- **run**, a website url through `Readable` then `Use`: runs on.

Not blocking:

6. **A file renamed away as it is opened is refused.** Its handle names the new name, and the one retry is gone.
   **run**: `busy.txt` moved to `busy.1` and made again, 2,870 times in 7 s: **860 of 119,375** reads `PlaceMoved`, no
   link anywhere. That rate takes a rotation in a loop, so it is small in real use, but the message ("a link on the way
   there was changed") is then wrong. One more open when the handle names something else would cover it.
7. A real file named `<place> (deleted)`: it is taken for the gone one if it is renamed away between `File.Exists` and the
   second read of the name, and back. **read**; it needs a yes for one file alone and a sibling made by another, and the
   window is two calls wide.

## Bench

To follow, with a listing of the repo and a copy of it.
