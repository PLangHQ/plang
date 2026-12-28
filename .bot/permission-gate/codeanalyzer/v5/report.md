# permission-gate, decisions 68-70: 4c026bf19..a9c694df2

Read: `type/item/path/file/filesystem/this.cs` from line 126. **run** = a throwaway probe (deleted, nothing committed).

## Verdict: PASS

- **No-overwrite (v4's 1): fixed. run**: 4511 writes against a save by rename, 4234 written, 277 refused, **0** of the
  other program's files overwritten.
- **Move without `/proc/self/fdinfo` (v4's 2): read**; the test designer's row 95 covers the held program.
- **`Stat` in the held folder (70): run**: 40,955 `exists` while its file and two folders were made and taken away
  1450 times: no error.
- `renameat2` on a libc without it: in the coder's summary, fix coming as 73.
- Nit, not worth a round: `Stat`'s local `Said` (makes the answer) shares its name with `Folder.Said` (rewrites an
  error).

## 73 (148dd7f7a)

`Folder.Move` only, **read**: with overwrite plain `rename`; without, `renameat2`, and a libc lacking it takes the copy
road, which refuses to overwrite. No finding.

## Bench

`bench.md`. Root request +100 KB and root birth +35 KB are outside their bands with no reason in the decisions.
