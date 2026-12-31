# security v5: stage 4, files. PASS

## Pattern

One question, one answer: the disk now answers "which file is this". `file.Refused` (a type per kind) sends a static file
only when every asked name is the disk's own name of that entry, ignoring case. So what guards the letters and what opens
the file agree.

## F19: fixed

- A trailing dot or space, a rooted child (`C:`): `Combine` reads another path than the names joined, so `Absent`.
- An 8.3 name, `ss` for `ß`, a ligature, `::$DATA`: the folder is listed and no entry has that name, so `Absent`.
- A `\` can't arrive (the address refuses it), and the address is NFC before anything reads it.
- A part, a 304 and a HEAD all go through `Found`, after the guard.

**Read, and run on Linux only,** against a made-up loose disk (`SpellingTests`, 23 of 23). There is no Windows or macOS
here.

**One assumption, unverified:** a folder is listed only when the disk also knows the name in the other case (or the name
has no plain letter). A disk that is case-sensitive and still takes another spelling would not be listed. The one I can
think of is an NTFS folder marked case-sensitive with 8.3 names on. Too narrow to call a finding.

## F21, low: a visitor can have a folder listed at each request

On Windows and macOS every static file that is there has its folder listed; on Linux one with no plain letter a to z in its
name. The coder measured 52 ms and 25 MB per request at 20,000 files (debug build). Small folders cost little. There is no
limit on connections (F14), so it can be repeated at will. The way out is a disk member that answers one entry's real name:
the locked core's, the architect's to say.

## Still open, none the coder's today

- **F20, medium** (architect): a guard that only sets 403 still sends the file. Unchanged since v4.
- **F15, medium** (Ingi): `cancel` with a step after it.
- F14 (connections, stage 6), and F1, F4, F5, F8 to F12 (stage 3 and later).

## Notes, no finding

- `Unlisted` hands a waiting question up as success (codeanalyzer v13, item 1). Not reachable: only an in-app folder is
  listed.
- `write out file` in a goal does not ask for the disk's spelling. A guard on one file, on a goal route that takes the
  file's name from the visitor, can be passed by another spelling on Windows or macOS. The name is the developer's to take;
  a guard on the folder holds.

## The builder

Nothing built since v4; no `.pr` changed.

## Run

`./dev.sh build`; SpellingTests 23, NeverSentTests 36, FileEventTests 40, FileSentTests 52, StaticRouteTests 8: no
failures. No full run (the coder's gate on `0e0b9a8b1`). Semgrep: 29 findings, the count of v4.

`FileEventTests`' "no app is made" bound moved from 1.5 to 2.25 births. Both sides are still asserted, so it still tells
the two apart.
