# codeanalyzer v12: webserver stage 4, round 3 (F19)

Judged 4daf2a6e1 (code: e262f45ec). Since v11 the code that changed is `type/route/static/file`, one line of
`type/route/static`, `SpellingTests` and a bound in `FileEventTests`. **Verdict: FAIL. Next: coder.** Nothing for the
builder (v6 is the newest; C# only since).

The fix holds in what it refuses: the other spellings security named are not sent. What it gets wrong is what it still
should send, and what it costs.

## 1. A case-blind disk on Linux answers 404 to another case (run)

`Lists` hands the asked name to `folder.List` as the pattern (`PLang/app/module/webserver/type/route/static/file/this.cs`).
The disk matches a pattern with .NET's platform casing: in any case on Windows and macOS, **as written on Linux**. So on a
case-blind disk mounted on Linux (a Windows or macOS folder in a Docker container, SMB, vfat, ext4 casefold):

| File `img/logo.png`, asked | sent |
|---|---|
| `/img/logo.png` | yes |
| `/IMG/logo.png` | **no** |
| `/img/LOGO.PNG` | **no** |

Probe: a disk case-blind in `Stat`, listing by the real `List`. Before e262f45ec nothing listed, so these were sent. It
goes against "the disk decides", against the method's own comment ("as the disk does, but for its case") and coder v13
("a Windows disk mounted on Linux ... the same"). It fails closed: no guard is passed.

**The test hides it:** `SpellingTests.Loose.List` matches with `FileSystemName.MatchesSimpleExpression`, which ignores
case by default; the real disk on Linux doesn't. With `ignoreCase: false` there, the `/VIDEOS-Paid/FILM.mp4` row should
be red (read, not run).

**A fix that keeps the rule:** each ASCII letter of the pattern as `?` (`????.???`), then the exact compare that is there.
Run over 15 names with dots, spaces, `*`, `?`, `<`, `"` through `Directory.EnumerateFiles` on Linux: each is found in the
other case. It only widens what is listed; the compare still refuses. No disk member is needed.

## 2. A visitor makes the server list a folder, for an address that is nothing (run)

`Allowed` asks `IsSpelled` before anything has asked whether the file is there. A name with no ASCII letter (`2024`, `5`,
`þú`, a non-Latin name) is "loose" on every disk, Linux's too, so its folder is listed, twice (files, folders). A name
that isn't pure ASCII is listed by `*`, and every entry becomes a path. Folder of 20,000 files, planghost (i5-11300H),
debug build, least of 5:

| Asked | there | time | allocated |
|---|---|---|---|
| `/big/a.png` | yes | 0.22 ms | 37 KB |
| `/big/1` | yes | 5.6 ms | 38 KB |
| `/big/99999999` | no | 10.0 ms | 40 KB |
| `/big/é` | no | **59 ms** | **25 MB** |

With `/**` served, `GET /é` lists the app's own folder, and any served folder can be named. No file, account or guard is
needed. Coder v13 says Linux's disks read no folder; they do for these names, and `ADiskWithOneNameForAFile_ReadsNoFolder`
asks only a lettered one.

**Fix:** (a) list only for what is there: a name that is nothing needs no spelling check, the 404 comes from `Stat`.
(b) The pattern of a name with non-ASCII in it need not be `*`: keep what is ASCII and put `*` for the rest
(`café.txt` → `???*.???`); not run. What is left (a real file with such a name in a big folder) is the price of the check;
say it in the summary. The way out of it is the disk member coder v13 names, which is the architect's.

## Small

- `Lists`: a folder that can't be listed (traversable, not readable) makes its digit-named or non-ASCII files a plain 404
  with nothing on the `error` channel: `listed.Success` false is dropped. The brief has the channel say why. Read, not run.
- Still open from v11: `answer.Cut` on an ended answer; two `Send`s on `request`.

## Passes on the diff

- OBP (pattern: one question, one answer, on the element): `IsSpelled` sits on the file, which is right with the core
  locked. Fork, second answer, stored twice, flat copy, broken seal, late stamp, verb+noun, glued and creative names: no
  hit. No history in comments. Locked core: nothing added. `route/static` got smaller.
- Deletion test: not repeated; the coder saw eight rows red with the check off.
- `FileEventTests`' bound at 9/4 of a birth: between 54 KB and 86 KB, as a byte pin should be. The growth of a static
  file's request (about 9 KB a name) is F19's check.
- Bench: not run. Since v11's row at 036c9c614 only static-file code changed, which `run.sh` measures no part of. The cost
  of this round's code is the table above.

## Tests run

SpellingTests 14, FileEventTests 40, NeverSentTests 36, FileSentTests 52, StaticRouteTests 8: no failures. No full run
(the coder's gate on `e262f45ec` stands). The probe file is deleted; no production source was edited.
