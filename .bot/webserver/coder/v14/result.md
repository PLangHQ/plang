# webserver stage 4, after the codeanalyzer's v12 (v14)

Its two findings and the small one are fixed. Code: `0e0b9a8b1`.

1. **Another case is sent again on a case-blind disk under Linux.** The listing's pattern has `?` for each plain letter and `*` for what isn't ASCII, so it is wider than the name; the exact compare after it still decides. `SpellingTests`' made-up disk now lists with .NET's own matching. Three rows were red before the fix.
2. **What isn't there makes nobody read a folder.** The spelling is asked last, of a file the disk has said is there (`type/file.Refused`, which `route/static/file` overrides). Each name is listed once, not twice. Three rows were red.
3. **A folder that can't be read** answers why, so the `error` channel has it. The visitor still gets a 404. Its test was red.

## What it costs

A folder of 20,000 files, a debug build, least of 8. The first column is the codeanalyzer's.

| Asked | There | Before | Now |
|---|---|---|---|
| `/big/a.png` | yes | 0.22 ms, 37 KB | 0.19 ms, 37 KB |
| `/big/1` | yes | 5.6 ms, 38 KB | 4.5 ms, 38 KB |
| `/big/99999999` | no | 10.0 ms, 40 KB | 0.03 ms, 17 KB |
| `/big/ö` (theirs: `/big/é`) | no | 59 ms, 25 MB | 0.03 ms, 17 KB |
| `/big/é` | yes | not measured | **52 ms, 25 MB** |

**What is left, the price of the check:** a file or folder that is there, with no plain letter a to z in its whole name (`5`, `é`, `写真`), has the folder it is in listed at each request, on Linux too. With nothing ASCII in the name, every entry of the folder is made a path. `é.png` has plain letters, and lists nothing on Linux's own disks. A visitor can ask for such a file again and again, so it matters where one lies in a big served folder. On Windows and macOS every name is listed so. The way out is a member on the disk that answers one entry's real name: the locked core's, so the architect's to say.

v13's report said that Linux's own disks read no folder. That was wrong for such names.

## OBP

Pattern: a type per kind (`Refused` is each kind's own answer). Smells checked against the diff: fork, second answer, stray helper, broken seal, opened box, creative name, verb+noun: none. New names: `file.Refused` (protected, in the module), `Unlisted` (private). `IsSpelled` and `Lists` are gone. Locked core: nothing added.

Left for the next stage, as ruled: `answer.Cut` on an ended answer, two `Send`s on `request`. F20 is the architect's, F15 Ingi's.

## The gate

`./dev.sh full` on `0e0b9a8b1`; what follows it is only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 8342 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1452, 721, 987, 207, 1691 | 0 |
| plang --test | 640 | 0 (639 pass, 1 skipped, 0 stale) |
