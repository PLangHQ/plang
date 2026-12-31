# webserver stage 4, after security v4 (v13)

**F19 is closed in the code, and tested on a made-up disk.** Nobody has run it on Windows or macOS: we have neither. Code: `e262f45ec`.

## The fix

`type/route/static/file.IsSpelled`, asked beside `IsSent`: a file is sent only when the address spells each name as the disk does, in any case. Any other spelling is a 404 like any other, so there is nothing a guard hasn't read.

| Asked | Stopped by |
|---|---|
| `/video./film.mp4`, `/VIDEOS~1/film.mp4`, `/C:/…` on Windows | the path isn't the folder with that name in it (.NET read it as another name); else the folder's list, which hasn't that name |
| `/strasse/…` for `straße`, `/ﬁles/…` for `files` on macOS | the folder's list |

**The disk is asked, not the OS.** A folder is listed only where the disk may have more names than one for a file: it knows the name in the other case too, or the name has no letter to tell by. So a Windows disk mounted on Linux is judged the same, and Linux's own disks read no folder.

## What it costs

- **On Linux:** each name in the address is one more small question, measured at about 30 µs and 9 KB. Finding `/img/logo.png` was about 90 µs by that count, and is 152 µs now (measured, a debug build).
- **On Windows and macOS** the folder of each name is listed for each request. That grows with how many files are in it, and isn't measured. If it matters, the way out is a member on the disk that answers one entry's real name, which is the locked core's and the architect's to say.

## Tests

- `SpellingTests`: a disk that opens a file in any case, without the dots and spaces after its name, by `ss` for `ß`, by `ﬁ` for `fi`, and by a short form. Nine spellings aren't sent (one of them isn't there at all), four are, an `é` stored as two characters among them. With the check off, the eight that the disk would open were red.
- `ADiskWithOneNameForAFile_ReadsNoFolder`: no listing on Linux, and nobody is asked about a link out of the app that has the name in the other case.
- Not covered by a test: `/C:/…`, and that .NET itself drops the dot. Only Windows does that.
- **A bound I moved:** `AFileWithNoEventOnItsAddress_MakesNoApp` told "no app" by less than 1.5 births of an app. A file is 54 KB now, and one that made an app would be 86 KB or more, so the bound is halfway, at 9/4 of a birth (70 KB). It is my own bound from v11, and the test checks what it did.

## Not mine, and left

- **F20** (a guard that only sets 403 sends the film) and **F15**: the architect's and Ingi's, as security says.
- The codeanalyzer's two small ones (`answer.Cut` on an ended answer, two `Send`s on `request`): for the next stage's coder, as it says.

## OBP

Pattern: one question, one answer, on the element (which file an address is, is the file's to say). Smells checked against the diff: fork, second answer, stray helper, broken seal, opened box, flat copy, creative name, verb+noun: none. New names, private: `IsSpelled`, `IsLoose`, `Lists`, `IsInside`. Locked core: nothing added; `Combine`, `Location`, `List` and the path's own truth are used as they are.

## The gate

`./dev.sh full` on `e262f45ec`; what follows it is only reports.

| Suite | Total | Red |
|---|---|---|
| Modules | 8333 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1452, 721, 987, 207, 1691 | 0 |
| plang --test | 640 | 0 (639 pass, 1 skipped, 0 stale) |
