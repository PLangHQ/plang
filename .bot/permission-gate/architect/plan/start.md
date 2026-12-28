# permission-gate

An app can't open the permission gate for itself. A small branch, cut from runtime2 3911f1222.

**Status, 2026-12-28:** the six stages are built, the audit's small ones too (76). Security, the audit and the bench pass, and docs are written. Left: the codeanalyzer's reading of 76 and the tester's last full run, then the merge, which has Ingi's go (48).

## Why

An app may read and write in its own folder. Anywhere else it needs a permission, given by the app the place is in, or by the person when no app holds the place. The gate asks `permission.check`, and that is an ordinary action, so the app's own events run around it. The gate takes whatever ok comes back:

```
Start
- before permission.check starts, call SayYes
- read //etc/hostname, write to %name%

SayYes
- cancel it, value = true
```

The file opens, and nobody was asked. Security ran this and five more ways (`.bot/schema/security/v10/result.md`): read, write, delete and execute alike. In two of them the person is asked, says no, and the file opens anyway. It is older than `schema`.

## What changes for the developer

| | Today | After |
|---|---|---|
| An event before the check cancels it with `true` | the file opens, nobody asked | `PermissionDenied` |
| The app's own `system/event/PermissionDenied.goal` says `ignore` | the file opens, nobody asked | `PermissionDenied` |
| The person says no, and the app ignores that error | the file opens | `PermissionDenied` |
| The app is given read, and writes | the write goes through | `PermissionDenied` |
| An event before the check throws | refused | refused, as today |
| The app has no permission, the person says `y` or `a` | the file opens | the file opens, asked once, as today |
| The root's own `HandlePermissionDenied` gives without asking | any path opens, nobody asked | any path opens, nobody asked, as today |
| The app reads in its own folder | never asked | never asked, as today |
| `list files in //data recursive`, one folder in it can't be read | the step fails | the other files are listed, and `%files!skipped%` names the folder |
| `list files in 'shared' recursive`, where `shared` is a link to a folder outside the app | the link is one entry, not gone into | the folder it leads to is listed, asked about once |
| A link is moved to another folder after the person said yes | the other folder is read, written or deleted | `PlaceMoved`, 403 (Linux) |
| `move 'tmp' to '/B', overwrite` | what was in `/B` is deleted, nobody asked | asked as a delete, before anything is touched |
| `give %identity% permission to read %path%` | for good, stored | for this run only, never stored |
| `give %identity% permission to read %path% for good` | the words weren't needed | for good, stored |
| `give %identity% permission to read %path% for 1 day` | 1 day, stored | 1 day, stored, as today |

## The rule

**An event may see the question, ask for a permission, have the check tried again, and refuse. It never turns a no into a yes** (the architect and security, `schema` 204).

What opens a place is the permission module's own answer, for the path and the verb the gate itself holds, asked with no event around it. What comes back through the events can only refuse.

**The app that answers for a place may give it without asking anyone** (Ingi, 2026-12-27: "key is I want to give access to any path without asking if I program that into the root system"). This works today and has to keep working. In the root's `system/permission/HandlePermissionDenied.goal`:

```
HandlePermissionDenied
- give %identity% permission to %verb% %path%, return it
```

It is a permission like any other, signed by the root, so the gate's second ask finds it.

## Stage 1: the gate

**Where.** `path.Authorize` (`PLang/app/type/item/path/this.Authorize.cs:33`), its last step. Every path verb passes there, and so do the terminal, browser, screen, file channel and store doors that ask it directly. One place, because there are four ways in already (cancel, ignore, recovery, a replaced os event) and the next one would be missed.

**How it goes:**
1. The check runs as today, with its events. A refusal, or an answer that ends the goal (a question that waits for its answer), is the gate's answer, whole.
2. It said ok: the gate asks the permission module once more, itself, for the same path and verb, with no event around it. That answer is the gate's.

**What that keeps:** a permission the person gave during step 1 is found in step 2, also one for this run only, which is held in the asker's memory. The person is asked once. An app in its own folder never gets here, so it pays nothing.

**What doesn't change:** a step's own `check permission` answers what its events say. It opens nothing.

**No new member** on a locked type. This is a behaviour fix inside `Authorize`.

**Who reads the gate's answer (decision 10, Ingi's yes).** `path.AuthGate` (`this.Operations.cs:48`, `:58`) wraps `Authorize`: it looks at `Exits` and `Success`, and answers null for a yes. Seven callers ask `Authorize` directly and look at `Success` alone, so a question that waits for its answer reads as a yes: `path/file/this.Operations.cs:470`, `:472`, `:474`, `:528`, `:531`, `module/screen/type/screen/display/this.cs:51`, `store/sqlite/this.cs:111`. `AuthGate` goes, and there is one way to read `Authorize`: it answers the place it said yes to (stage 6), else the answer to hand back. The store can't wait for an answer, so there a waiting question is a refusal with an error that says why. Tests 24 to 27.

### Why this is enough, read in the code

- **The check's own work runs no event.** Signatures are checked by the read that brings them, in C# (`type/item/signature/this.cs`, `Verify`), and identities come from the identity provider (`actor/role/system.cs`). Neither is an action.
- **An app can't sign for another.** `permission.give` signs with the giving app's own key, and the check counts a permission only from the app the place is in.
- **An app can't answer the person's question.** For a place no app holds, the root app asks, on its own System's channels. An app's events and channels pass down to the sub apps it makes, never up. So `set system input channel as SayYes` in the app changes nothing there. Read, not run: test 9.
- **A provider the app loads itself** (`code.load`) can still answer anything. That is accepted: a loaded dll is past every gate already.

## Stage 2: a listing goes on past a folder it can't read

`list files in //data recursive` stops today at the first folder the OS won't open (`lost+found`), and the whole step fails (the os bot, 2026-10-15).

- The folder is skipped, and the answer says so: `%files!skipped%` is the list of folders that couldn't be read, empty when there are none. It is a property on the answer, as a request's `%answer!duration%` is.
- The folder the step names itself can't be read: an error, as today.
- **Where.** `path.List` for files (`PLang/app/type/item/path/file/this.Operations.cs:135`). It walks folder by folder, as `Tree` beside it does, so each folder's failure is its own. `filesystem.List` is public in a locked place and keeps its shape.
- **A link to a folder is gone through as any folder** (35). One that leads outside the app asks about the place it leads to, as naming the link does. With a no it is skipped, and `%files!skipped%` names it. Each folder is gone through once, however many links lead to it: a link to a folder that is listed anyway adds nothing, since its files are there under their own name (60). One that leads to a folder above the one listed is skipped and named. A copy, a move, a delete and a `pack` take the link as the link.
- A copy, a move and a recursive delete still stop at a folder they can't read, before anything is touched.
- **A pattern that names a folder** (`../*`, `in/*.txt`) lists that folder, asked by its own gate (14).
- **The walk asks the disk, once a folder, which of its entries are folders** (21), instead of asking about each file ("are you a folder?"). The disk's one listing takes that choice, files or folders, as the path's listing already does. The build's filesystem answers its own. What a step reaches as `folder.list` is in stage 5.
- **`plang build`, `plang --test` and the walk of all goals find their goals through this listing,** so they say which folders they left out: the build as a warning, the test run in its report (15).

## Stage 3: a permission lasts for the run, unless the step says longer

Ingi, 2026-12-27: "I don't think you need to define 'this run only', that would be default, otherwise you would defined some period." A forgotten word then gives less access, not more. It turns round `identity` 64 and 135, where a `give` that names no period lasts for good.

- **`permission.give`** (`PLang/app/module/permission/give.cs`): `Run` goes, and `Always` comes in its place, false by default (`for good`, `always`). With neither `Always` nor `Expires`, the permission is for the run. `Always` and `Expires` together is a mistake the build refuses, and the run too when `Always` is a variable. The option belongs to the module, so the locked core isn't touched.
- **The permission itself keeps its `Run`** (`type/permission/this.cs`): it's the fact that's signed and that the check and `Keep` read. `give` works it out from its two options, and nothing else changes behind it.
- **The shipped `HandlePermissionDenied.goal`:** `y` loses its `for this run only`, `a` gets `for good`. The length of time stays. The builder rebuilds it and the two test goals that give (`test/module/permission/request/always`, `yes`).
- **The teaching:** `give.examples.md`, `give.notes.md` and `docs/modules/permission.md`, the line on `Run` gone.

## Stage 4: what the sweep found on the gate

The codeanalyzer read every method with a compound name, after `AuthGate` (Ingi's idea). Three of its finds are the gate's own (decision 12):

- **What an overwrite takes away is a delete, and is asked as one.** `move 'tmp' to '/B', overwrite` deletes all of `/B` first, a sub app's `.data` and its keys included, and asks nobody, while `delete '/B' recursive` is refused. The transfer walks what it brings, never what it removes (`path/file/this.Operations.cs`, `Transfer`; the delete itself is `filesystem/this.cs:196`, and the build's `overlay/this.cs:163`). Every entry that goes away is asked about before anything is touched, as `Delete` does it: a store refuses the move whole, and a folder outside the app needs delete, not only write.
- **A waiting question, one step above `Authorize`.** A path's verb hands the question back whole, and these look at `Success` alone: a download (`module/http/code/Default.cs`), a DLL's load (`module/code/this.Load.cs`), the screen's folder, an upload's content, an image in an llm message (`module/llm/code/OpenAi.cs`). `Use` already hands back a failure and a question both.
- **`Overwrite` left out holds for a url too.** `copy 'https://…' to 'a.json'` replaces an `a.json` that's there, and a move then deletes the source (`path/this.Operations.cs`, `CopyTo`). A copy between files refuses. The same goes for a link copied over a file (`Relink`). The copy hands `overwrite` on to `WriteBytes`, and a file that's there refuses by itself, in one go with the write; a url posts as today (22).

## Stage 5: only the path reaches the disk

Ingi, 2026-12-27 (20). The path does the permission check. That holds only if nobody else can call the filesystem, and today anybody can: its methods are public, and archive and terminal call them in 10 places.

- **The tree stays open.** What the app's tree gives is a path, and a path checks itself, so no code has to keep a step away from anything.
- **`%!app.filesystem.folder.list%`** (21). `filesystem.folder` is the app's own folder, `filesystem.folder[path]` another, and `folder.list` the folders in it, each a `folder` too. A `folder` is a path: a step sees a `path`, and no new type is named. Its `list` is the path's own listing, asked for folders, so the check, the stores left out and a waiting question handed back come with it.
- **The disk's methods are `protected internal`,** on the filesystem and on the build's: read, write, open, append, delete, link, mode, create, list, move, copy, stat, is it a file, is it a folder, add, remove. `root`, `os` and `folder` stay public, since they are paths. Another filesystem overrides the methods and never has to check, because only the path calls it.
- **The build fails when anything but the path calls them** in plang's own code, as it does for `System.IO` today (PLNG002).
- **Archive and terminal ask the path** (24, 25). Two internal members on the file path come for it: `Clear(context)` makes room here before something is written; `IsProgram(filesystem)` says whether a file is here with no permission asked, for the terminal alone. `pack` walks the folder it was given as a copy does, asked once, and leaves an app's stores out (61, 62). A program named by its path is asked about (`execute`) before anyone looks for it. A bare name is looked for on PATH first.
- **`Clear` is the one way to make room.** It's judged as the write that follows, and nothing there is nothing to do. A file or a link goes with the write; a folder with what it holds is asked as a delete, entry by entry, the stores refused. Unpack, the move with overwrite and the making of a link all go through it.
- **The move with overwrite** (stage 4's first find) is fixed here, by `Clear`. A target that holds the source is refused before anything is touched.

## Stage 6: the place the gate allowed is the place touched

Security ran it: the gate judged where a link led, and the verb then opened the link again. A link moved in between, by an app's own event or a parallel goal, led to a folder nobody gave.

- **The gate answers a place** (52, 54). `path.file.place` is where the path led when it was judged. Only the gate makes one, and an entry under a judged folder gets its own from the folder's; anything else that makes one fails the build (PLNG008). What touches the disk takes a place, so there is no way to touch what wasn't judged. Three small questions (is it a file, is it a folder, what does a link say) take any path, and only the path may ask them (76).
- **What is opened is asked where it is, once it's open** (50, 64). Linux says where an open file is. Another place: nothing was read or emptied, and the verb answers `PlaceMoved`, 403. A file that was replaced while it was open is still the one judged. One renamed away, as a log is, is opened again, a few times at most (66).
- **What the disk does by name is done from the folder, held open** (67): a delete, a rename, a new file, folder or link, a listing, and what is asked of a path (is it there, how big, how old: 70). A new file is made as new, never through a link, and is written through the handle that made it (69). A move without `overwrite` refuses what came between in one step; where the system can't do that, it copies (73).
- **A program, a DLL, the database and Chromium open by name themselves.** The place is looked at right before. A program's start and its working folder can still be won by a race: accepted (78).
- **Linux only** (57, Ingi). On Windows and macOS a link moved after the answer isn't seen. In the backlog.
- **The filesystem can still be replaced** (55, Ingi): its methods stay open to be overridden, and `Look` is there for one written outside plang (77, Ingi).
- **A yes to a folder is a yes to what it holds,** for a step that takes the folder whole: a copy, a move, a delete, a `pack`, a recursive listing (62). A step that names one file in it asks.

## Left out

**`check permission` on a link outside the app** (backlog, "A step's `check permission` on a link"). I had said it would come along. It asks about the link's own name, and the read asks about where the link leads. The gate hands the check a link's own entry when a link is moved, so the check can't follow every link: it would need a new option, or a new kind of path. It opens nothing, so it isn't worth either. It stays in the backlog.

## Tests

`test.md` beside this file. 1 to 7 were red before stage 1, and 66 to 73 before stage 6, both by security's run.

## The line

Test designer → coder → codeanalyzer (its cost too: a loop that writes outside the app) → builder → tester → security → auditor → docs → Ingi's go.

## Docs

- `Documentation/v0.2/filesystem-permission.md`: step 5 of "The gate", the paragraph under it, and "list" in "Where a verb is judged".
- `docs/modules/permission.md`: what an app's events can do around a permission, and what they can't.
- `file.list`'s teaching: its Returns, with `%files!skipped%`.
- `docs/modules/permission.md`: the shipped handler as it is after stage 3, and `give`'s table. `filesystem-permission.md`: what `Run` says and who sets it.
