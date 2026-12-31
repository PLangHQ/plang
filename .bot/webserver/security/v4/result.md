# security v4: stage 4, files. FAIL (one high: F19)

## Findings, by pattern

### F19, high. One question, one answer: "which file is this" is answered twice

A guard matches the **request's names**; the disk opens **its own name**. Where the disk takes two spellings for one file,
`before request to /video/**` doesn't cover the request, and `add static route "/**"` sends the file.

Read from the code, Microsoft's path rules and .NET's `PathHelper`. **Not run: there is no Windows or macOS here.**

| Server on | The visitor asks | Why the guard misses, and the file is sent |
|---|---|---|
| Windows | `/video./film.mp4` | `GetFullPath` (path canonicalizing) drops the dot: it opens `video\film.mp4` |
| Windows | `/VIDEOS~1/film.mp4` (folder `videos-paid`) | .NET expands the 8.3 name to the long one |
| Windows | `/C:/…/app/video/film.mp4` | `root.Combine` with a rooted child answers the child, still under root |
| macOS | `/%EF%AC%81les/a.txt` (folder `files`); `ß` for `ss` | APFS folds in full; `OrdinalIgnoreCase` does not |

The never-sent rules are not passed this way: they judge the canonical place, so `.data` and `.goal` stay refused.
On Linux the same spellings are 404 (run). This is rows 69 to 72, and the ruling "what guards ignores the case
everywhere, so a case-blind disk opens nothing" does not hold for full folding.

**Fix (coder; the shape is the architect's).** In `type/route/static/file`, send only when each asked name is the disk's own
name of that entry (ordinal, ignoring case), and answer `Absent` otherwise. That is one rule for all four. A cheaper first
half: `Path.Absolute` must be root + the asked names, which closes the three Windows rows and not the macOS one. Make the
judge a function of names, so Linux can test it.

### F20, medium. A guard that only says 403 still sends the film (run)

`before request to /video/**` whose goal is `set response status 403` answers **403 with the whole film**. With
`write out "denied"` after it, the body is `denied` then the film. Redirect, throw, and cancel as the last step hold.
A goal route behaves the same since stage 2, and I missed it then.

Where it is fixed is the architect's, with F15: a `before request` that set a 4xx/5xx status or wrote output could end the
request there.

### F15, still open (waits for Ingi)

`cancel` with a step after it sends the film too (run).

## Closed

- **F16:** a pattern is read as a route's address is; one that covers nothing is refused.
- **F17:** `text/xml`, `application/xml` and every `+xml` escape. A `.js` template still writes values as they are.
- **F18:** a text of one of image's formats goes out as its characters (`image/this.cs`).

## Asked, and holds

- **A file no route covers, or one 112 names:** not on Linux. Dot segments and `%2F` are settled before anything; a link out
  of the app is refused without asking anyone; a link inside is judged where it lands.
- **A name that changes between asking and opening:** the place judged is opened, and on Linux the handle is looked at
  (`filesystem.Opened`/`IsAt`). On other systems there is no look, as for every file read in plang.
- **Past the guard by a part, a 304, a HEAD, a cache, a packed copy:** no. The guard runs before each; a guarded answer is
  `private`; nothing packed is stored.
- **Parts:** one range only, several are ignored.

## What a visitor can make the server hold (read, not measured)

Per download: a file handle, a 64 KB buffer, a compressor for text, and for a guarded file a whole request app, with the
time standing still. Kestrel's default response rate drops one that stops reading; one that reads slowly stays. There is no
limit on how many (F14, stage 6). Nothing is held that grows with the file's size.

## Method

Semgrep: 29 findings, none read as this stage's. Probe: a throwaway `ServerFixture` test (4 cases), deleted after.
