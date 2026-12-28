# permission-gate, decisions 66 and 67: 313a6ba10..4c026bf19

Read: `path/file/filesystem/this.cs` from line 128, and the changes to `this.Authorize.cs` and `this.Operations.cs`.
Paths are under `PLang/app/type/item/path/file/`. **run** = a throwaway probe (deleted, nothing committed); **read** =
not run.

## Verdict: FAIL on 1 and 2

## Blocking

1. **A write without overwrite can overwrite.** `filesystem/this.cs:184-212` (`Opened`): for `CreateNew`, `New(p)` makes
   the file and disposes it, then the name is opened with `FileMode.Open`. A file renamed onto the path in between is
   opened, passes `IsAt`, is emptied and written. **run**: 6337 `WriteBytes(overwrite: false)` against another program
   saving by rename, **361 replaced the other program's file**. Before 67 the exclusive create was the handle. `Copy`
   without overwrite and a move between disks go the same way. `New` returning the stream it made, as the file, closes it
   and drops the second open.
2. **A held plang can't move.** `filesystem/this.cs:532` (`Mount`) reads `/proc/self/fdinfo` on every move. **run**:
   under Landlock (`terminal.start` with `Read`) that read is `Permission denied`, while `readlink /proc/self/fd/N` works;
   `/proc` is not in the sandbox's base. **read**: so `Move` in a plang held to folders fails. `rename(2)` called
   directly, taking the copy road on `EXDEV`, needs no `/proc`.

## Not blocking

3. `filesystem/this.cs:175-177` (`IsDevice`): a new array and two closures on every ask again (v3's 2, fixed in
   313a6ba10, back with the `/dev/shm` exception). **read**.
4. `filesystem.List(.., recursive: true)` on the disk goes through a link that leads out of the place: **run**, it names
   `/out/hidden/secret`. No verb asks the disk recursively; the overlay's `Move` does, and then refuses at the read
   (**read**). Not new with 67.

## Looked hardest, as asked (all **run**)

- Two writers on one new file (write and append), 1563 rounds: no failure.
- Append through 2786 rotations: 7961 appends, 7961 characters on disk, no failure.
- Between disks (`/tmp` to `/dev/shm`): a file, over a file with and without overwrite, a link (moved as the link) are
  right; a folder is refused (`Invalid cross-device link`).
- Error texts (long names, under a file, between disks): none names `/proc`. A stream write to a too long name is thrown,
  as 64 leaves it.

## Bench

Not run: 1 changes how every new file is opened.
