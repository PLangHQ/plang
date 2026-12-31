# codeanalyzer v13: webserver stage 4, round 4

Judged 8ec9cfebe (code: 0e0b9a8b1). Since v12 the code that changed is `type/file`, `type/route/static/file` and
`SpellingTests`. **Verdict: PASS, with a small list. Next: tester.** Nothing for the builder (builder v6 is the newest; C#
only since).

## v12's findings

| v12 | Now |
|---|---|
| 1. another case was a 404 on a case-blind disk under Linux | Closed. `?` for each plain letter, `*` for what isn't ASCII, then the same exact compare. The made-up disk now lists with .NET's own matching. |
| 2. a request for nothing listed a folder | Closed. The spelling is asked by `Refused`, after the disk has said it is a file. |
| 3. a folder that can't be listed was a silent 404 | Closed. The listing's refusal is handed back, so the `error` channel has it. |

- **The pattern misses no name (run):** 36,053 random names as real files (quotes, `<`, `>`, `*`, `?`, non-ASCII, a
  decomposed é), each listed by the pattern made from its name in the other case: all found. (A first run through
  `FileSystemName.MatchesWin32Expression` said names with `"` were missed; it was wrong, since `Directory.Enumerate*`
  escapes `"`, `<` and `>` on Linux first.)
- **The fix's test is seen red:** with the old pattern put back (announced, reverted) three `SpellingTests` rows fail.
- A wider pattern lets nothing more through: the compare after it is unchanged.

## The files, and OBP

`type/file`, `type/route/static/file`: **CLEAN** but for the list. Pattern: a type per kind (`Refused` is each kind's own
answer). Fork, second answer, stored twice, flat copy, stray helper, broken seal, opened box, late stamp, eager placement,
verb+noun, glued names: no new hit. Creative name: 2 below. No history in comments. Locked core: nothing added
(`Refused` is a protected virtual on the module's own type). One place still sends a file, and one judges its name.

## Small, for the next stage's coder

1. **A question that waits would pass the spelling check** (`route/static/file.Unlisted`, read, not run):
   `if (!listed.Success || listed.Exits) return listed;` hands a waiting question up as `Found`'s answer, and it is a
   success. `Allowed` turns the same into `PermissionDenied`. Not reachable today: `IsInside` lets only an in-app folder be
   listed, and the gate asks nobody about one. If it were, a GET fails at `Open`, a HEAD would get the headers. Answer it as
   `Allowed` does.
2. **`at` is an index** in `Refused` (`var (at, name)`); in the same file `at` is a path. Name it `index`.
3. From v11, still open: `answer.Cut` on an ended answer; two `Send`s on `request`.

## For the architect

- **A file that is there with no plain letter a to z in its name** (`5`, `é`, `写真`) has its folder listed at each
  request: the coder measured 52 ms and 25 MB at 20,000 files. On Windows and macOS every name is listed, though only what
  matches becomes a path. A visitor can repeat it. The way out is a disk member that answers one entry's real name: the
  locked core's. Not blocking; it wants a backlog line or a yes.
- Still open from v10: the broken seal in `channel/this.cs` and the two "is this characters" answers (locked core); for
  security, a guard that only sets 403 still has the file sent with that status.

## Bench

- **`run.sh` not run.** Since v11's row (036c9c614, planghost) only static-file code changed, which no part of it runs.
  Request, birth and held memory with rests stand from v10 and v11.
- **Held memory after sending files** (planghost, i5-11300H, debug build, throwaway probe, deleted): `/**` served;
  rounds of 3,000 requests (a packed 50 KB css, a part and the whole of 1 MB, a 404, a small file in a folder of 2,000,
  30 of them `é`). Managed heap after a full collection: 5,994 KB after 100, then 6,190, 6,283, 6,291, 6,291, 6,355 KB.
  Flat. One request at a time; many slow readers are security's.

## Tests run

`./dev.sh build`, then SpellingTests 23, NeverSentTests 36, FileSentTests 52, FileEventTests 40, StaticRouteTests 8: no
failures. No full run (the coder's gate on `0e0b9a8b1` stands).
