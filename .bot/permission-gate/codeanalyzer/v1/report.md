# permission-gate, code review

3911f1222..d1b659551, then 6356cfa29 (30-34). Not reviewed here: `List`'s handling of links (decision 35 replaces 8;
reviewed from its commit), and the commits still to come (35, 36, 37). Paths are under `PLang/app/`.
**run** = reproduced with a throwaway probe or mutation (all reverted, none committed); **read** = not run.

## Verdict: FAIL on one (finding 1, with the coder as 37)

The gate itself holds on reading: the second ask is asked with no event, a question and a refusal come back whole from
every file verb, `AuthGate` is gone and `Authorize` answers one way. `Clear` and `Transfer` ask before they touch.

## Blocking

1. **A failed unpack destroys the file it was to replace.** `module/archive/type/archive/kind/compression/this.cs:60` and
   `bundle/this.cs:168` `Clear` the old file before the write, so 30's whole-or-nothing write has nothing left to protect.
   **run** (d1b659551): a bad gzip over a file leaves it empty. 6356cfa29 changes neither line. Taken: decision 37,
   row 60.

## Not blocking

### The gate and the disk

2. **A refused read of a link outside names where the link leads** (`type/item/path/this.Authorize.cs:33`: the place is
   the landing). **run**: reading `app/peek` answers `Permission denied: read <...>/elsewhere/hidden-name`. A looping
   link answers `LinkLoop`; a file and nothing there answer alike, so existence isn't told. Older than the branch.
3. **A refused unpack is not all or nothing** (`bundle/this.cs`, entry by entry). **run**: `[a.txt, d]`, `d` over a
   folder holding a store: `PermissionDenied`, store kept, `a.txt` already overwritten. The plan's "asked before anything
   is touched" holds for `Clear`, `Transfer` and `Delete`, not for an unpack as a whole.
4. **PLNG007 lets two things by** (`PLang.Generators/Diagnostics/Plng007.cs`). **run**: flagged are a direct call and a
   module's own filesystem subclass calling `Read`; **not** flagged `((dynamic)filesystem).IsFile(p)`, `p.IsProgram(fs)`,
   `p.Landing(fs, true)`. The last two are `internal` on a path and ask nobody, so any module inside plang may call them;
   today only the terminal and the archive bundle do. (`Executor.cs`, unscanned at d1b659551, is scanned since 6356cfa29.)
5. **Two mutations no test catches** (of 9; 209 tests of Gate*, unpack, archive, file, stores): `Clear` without its own
   write ask (`path/file/this.Operations.cs:314`; every caller today asks before it), and `Relink` ignoring `Clear`'s
   answer (`:647`; a waiting question would become an `IOError`). The other seven are caught.

### A waiting question taken for a yes, in files the branch touches (read; all older than the branch)

They wait only on a channel that answers later. Most consequential first.

6. `module/build/code/Default.cs:97-107`: the question's text is parsed as the goal's source.
7. `module/build/code/Default.cs:211-218`: `pr.Save`'s question answers `Ok(true)` and prints "Saved", nothing written.
8. `module/llm/code/OpenAi.cs:402-404`: a validator goal that stops on a question passes, and the answer is cached;
   `:507-543`: a tool goal's question goes to the model or is dropped.
9. `goal/setup/this.cs:82`: the next setup goal runs while a step's question waits.
10. `test/list/this.cs:116,200-216` (no tests, or junk source), `module/screen/type/screen/display/this.cs:54-65`
    (the font), `type/schema/list/this.cs:184-188,235-237` ("not found"), `goal/list/this.cs:68,236,305`,
    `module/browser/type/browser/this.cs:66-69`, `if %path% exists` (`path/file/this.Operations.cs:124-128`,
    `path/http/this.cs:283`), `test/report/this.cs:101`.
11. `goal/list/this.cs` (6356cfa29): `_app ??= await …List(…)` keeps a refused or waiting listing for the app's life, so
    the walk stays empty; before, an added goal made it list again.

### What a whole write loses (38, accepted)

12. `type/item/path/file/filesystem/this.cs` `Write(stream)`, **read**: owner and group (under root a user's file becomes
    root's), hard-link names, ACLs and xattrs, an open handle's view. New failures that leave the old file: a folder
    that can't be written, another's file in a sticky folder, a bind-mounted file (EBUSY). A crash leaves `.<guid>.part`.

### `IsLink` (38, the helper stays)

13. `bundle/this.cs`: `at.Link(context)` would answer it for `pack`, not for unpack's folder entry (it asks a read, 29).

## Cost of the gate's second ask (run, 500 writes of one byte, load ~39)

| A write | both asks | second ask off |
|---|---|---|
| outside, with a grant | 110.5 KB, 3.6-4.3 ms | 65.8 KB, 1.8-4.1 ms |
| in the app's own folder | 11.4 KB | 11.4 KB |

Bytes are stable: **+45 KB (68 %) a write outside**, a second signature check. Time under that load says nothing. An app
in its own folder pays nothing, as the plan says.

## Added members in the locked folders: none without a yes

| Member | Decision |
|---|---|
| `filesystem.folder`, the `path/file/folder` type with `list` and `Get` | 16, 20, 21 |
| filesystem's and overlay's disk methods, now `protected internal`; `Write(.., overwrite)` | 20, 22 |
| `path.Authorize` answering null for a yes, `AuthGate` removed | 10 |
| `path.WriteBytes(.., overwrite, ..)` | 22 |
| `file.@this.Link(context)`, `Clear(context)`, `IsProgram(filesystem)` | 24 |

## Smells in the touched files

New on the branch:

14. `Properties["skipped"] as list<path>` written at 7 sites (`goal/list/this.cs:30`, `module/build/goals.cs:22`,
    `build/code/Default.cs:45,82`, `test/list/this.cs:174`, `bundle/this.cs:50`, `type/schema/list/this.cs:227`): a name
    every reader must know. Decision 19 chose the property over a type, so this is its price, noted.
15. `module/permission/give.cs:39,46`: "does `Expires` hold an end" asked two ways (**second answer**); `:58` takes
    `bool run` where a `data<bool>` came in (**opened box**).
16. `goal/list/this.cs:25`: `_app`/`_system` hold listings and are named for places (**creative name**); `bundle/this.cs`
    `under`, `listed`, `none`, `stopped`; `give.cs` `Both`, `ends`.
17. `module/build/unreached.cs` and `goals.cs` say "since it is a link": not so once 35 is in.

Older, in touched files (for the coder or `two-answers`): history comments (`module/http/code/Default.cs:47,131,207`,
`llm/code/OpenAi.cs:226-228`, `path/http/this.cs:44,77`, `goal/setup/this.cs:106`), `Async` names
(`goal/setup/this.cs:36`, `LoadAssemblyAsync`), a wrapping `if` (`test/list/this.cs:244`, `browser/this.cs:111`).

## The flake

`S537_ARowTakenOut_…`: 40 runs of it alone and 8 runs of all schema tests at load ~50, **never red**. In one of the 8,
`S626_NothingOfTheAnswer_IsInTheError("I liked it, sent-7731, 4411")` was red once instead (1.0 s), unexplained.

## How it was read

The gate, the file verbs, the disk and overlay, PLNG007, the archive kinds and the terminal by me. Two readers took the
outer files (waiting questions; smells); the claims above that I use I checked where marked, the rest are theirs, read.
`llm/code/OpenAi.cs` and `module/http/code/Default.cs` were read in their changed parts and those methods, not whole.

## Bench

(row to follow)
