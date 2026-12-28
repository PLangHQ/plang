# Filesystem Permission

The gate between PLang code and the host's files. Every path verb runs `path.Authorize(verb, context)` before any I/O (`PLang/app/type/item/path/this.Authorize.cs`). Access follows the app, never the actor, and the gate asks nobody itself: it answers the place it judged, or the answer to hand back whole (a refusal, or a question that waits for its answer).

The user's side is in `docs/modules/permission.md` and `doc/files-and-permissions.md`.

## The gate

```
1. Place: where the verb acts (see "Where a verb is judged"). A place the gate can't tell (its links loop, or run past 40) is LinkLoop (403) at every door of the gate. An unpack that makes a link whose target loops answers LinkLoop (400).
2. Standing(verb, place): in the app's folder, every verb; in the os folder, read and execute. Never in an app's stores. → the place
3. An app's stores → PermissionDenied (StoreDenied), never asked, never given
4. named && AskedByOs → the place (a step of a goal that ships with plang, naming the path itself)
5. permission.check, with its events → a refusal, or a waiting question, is the gate's answer
6. it said ok: the permission module's own check, asked with no event around it → the place, or PermissionDenied
```

Step 4 is the trust of what ships with plang, by the asking step's own goal (`this.Authorize.cs`, `AskedByOs`), never a goal further up the call. A path such a goal was handed (a parameter, a variable) is judged as any other; only the running app's anchors (`%!app.filesystem.root%`, `%!app.filesystem.os%`) may stand in what it names.

Step 5 goes through the composed action, so `permission.check` is an ordinary action with its events around it. **An event may see the question, ask for a permission, have the check tried again, and refuse; it never turns a no into a yes.** A cancel, an ignored error, a recovery or a replaced `system/event/PermissionDenied.goal` can leave step 5 answering ok, so step 6 asks the permission module again, directly, for the same place and verb, and that answer opens the place. A permission given during step 5 is found there, one for this run too, so the person is asked once. A step's own `check permission` answers what its events say and opens nothing. A provider an app loads itself (`code.load`) can answer anything: a loaded DLL is past every gate.

The path verbs call the gate; so do the terminal, browser, screen and file-channel doors that need a raw path (see `bans.md`, "System.IO"). Its answer is read one way, `(await path.Authorize(…)).Use<place>(…)`, never by its `Success` alone, which a waiting question also has.

## The place the gate allowed is the place touched

The gate's yes for a file is a `path.file.place` (`path/file/place/this.cs`): where the path led when it was judged. What touches the disk (`path/file/filesystem/this.cs`) takes a place, so nothing is read, written or taken away that wasn't judged. Three questions take any file path and ask by name: is it a file, is it a folder, what does a link say. So do `Add` and `Remove`, which only an overlay answers. Two build errors hold this:

- **PLNG007**: only a path calls a filesystem's methods, those that take any file path included. They ask no permission. Its folders (`root`, `os`, `folder`) are paths, and anyone's to read.
- **PLNG008**: only the gate makes a place, and a place makes the ones for what is under it.

A link can be moved after the answer, so the disk looks as it acts. What is opened is asked where it is once it is open, before anything is read or emptied. What the OS does by name (a delete, a rename, a new file, folder or link, a listing, a stat) is done in the folder held open. A file replaced while it is open is still the judged one; one renamed away, as a log being rotated is, is opened again, a few times at most. Anything else answers `PlaceMoved` (403). A program, a library, the database and Chromium open by name themselves, so their door calls `filesystem.Look(place)` right before.

These looks are Linux only. On Windows and macOS a link moved after the gate's answer is not seen.

A filesystem can be replaced: its methods are `protected internal` and overridable, and `Look` is there for one written outside plang.

## The permission

`permission` is `{identity, verbs, run?}` (`module/permission/type/permission/this.cs`): who it is for, by public key, and what it allows. It is a property on the path's Data (`%x!permission%`), the path's value saying where, the Data's signature saying who gave it and until when. There is one `path.verb` choice: `read`, `write`, `delete`, `execute`.

`permission.give` builds that Data and signs it with the giving app's System identity. It sets `run` when the step names no period: neither `Always` (for good) nor `Expires` (a length of time). A step that names both is refused (`AlwaysAndExpires`), at build, or when it runs if a variable holds `Always`. Nothing stops an app signing for a place outside it; such a permission just counts for nothing (the signer must be the app the place is in). No permission is made or kept for an app's stores.

## Where permissions live

The asking app keeps them, in its own store (`module/permission/code/Default.cs`):

| Home | Holds | Lifetime |
|---|---|---|
| `context.Given` (`permission/list/this.cs`) | the ones given `run` (a `y`) | the execution, in memory; a child context reads its parent's |
| `permission.exact` | a path with no wildcard, one row per verb, keyed `<verb>!<path>` | stored |
| `permission.glob` | a path with a wildcard, walked by every check | stored |

The row is the Data as its giver signed it. A permission with no signature of its own is refused (`PermissionUnsigned`), never signed by the keeper.

A check counts a permission only when all of these hold, asked at each use:

- its signature is within its end now, by the machine's clock, never `%NowUtc%`, which a program can set;
- its path covers the place (the same place, or a matching glob);
- it names this app's identity and the verb;
- it is signed by the System identity of the app the place is in (`app.App(place)`: the nearest app up the tree whose folder holds it, else the root);
- its `run` matches where it is held: a `run` permission that reached the store counts for nothing there.

A signature is checked by the read that brings it (hash and signer); a changed row does not count.

## Asking

A refusal becomes a question through an event, not inside the gate. `os/system/event/PermissionDenied.goal`:

```plang
- on error key 'PermissionDenied' in action permission.check, request permission for %!error%, then retry
```

`permission.request` hands the error to its own `Request`. A consent said no to, a store refusal, a path nobody is asked for (a wildcard, or a character that changes how the text around it shows) and an app in a folder that isn't legible all answer themselves. Otherwise the provider finds the app the place is in and runs its `/system/permission/HandlePermissionDenied` as that app's System, handed `%identity%` (the asker's public key alone), `%path%`, `%verb%` and `%folder%`. What it returns is kept in the asking app (`Keep`), and the failed action runs again.

An app replaces either goal with a file of its own. The app that answers for a place may give it without asking anyone, the root too. The root reads `/system/` from the os folder only, so no file of an app's changes its handler: a top-of-drive `/system/` belongs to whoever can write there, not to an app.

A missing handler is a 404, carried in the retry's `PermissionDenied`.

## The app's stores — `.data/`

`.data/` holds an app's stores, its identities' keys among them. A step's file verbs are refused there, for any app's stores; plang's stores open their files through a kind of path only they hold (`path/file/store/`). A link anywhere from `.data` down is refused with `StoreDenied`, and no app is born in a folder named `.data` (`apps.md`). The name counts as a disk opens it: in any case, cut at a `:`, trailing dots and spaces dropped.

A move never carries a folder that holds a stores' folder, whether the stores are there yet or not. A listing and a pack leave stores' folders out.

The folder a store's database is in is its owner's alone: opening the store sets it to 0700 (`store/sqlite/this.cs`). The mode is on the folder, not the file, so it covers the `-wal` and `-shm` files. On Windows nothing is set.

## Wildcards

A path with a wildcard covers by glob (`path/Glob.cs`), for file paths and URLs alike:

| Wildcard | Matches |
|---|---|
| `*` | any run within one part: it stops at a separator |
| `**` | any run across parts |
| `?` | one character of a part (in a file path; a URL's `?` starts its query, which holds no wildcard) |

A part ends at each of the OS's separators. The literal text is compared as an exact permission is: a file ignores case where the disk does, a URL never does. A path a goal writes is the same on every OS, `/` between its parts.

A URL permission with a `*` also covers an address holding `%2F`, which many servers read as `/`.

## Where a verb is judged

The gate judges a verb where the OS acts for it. The door that does the act names the place; the question and the permission are on that place.

| Act | Place | Reads as |
|---|---|---|
| open: read, write, execute, list, stat | `Location` | where the OS lands for the path: each link followed, the last one too |
| delete; a move's two ends | `Spot` | the entry itself: its folder's landing plus its own name, never followed |
| a copy's two ends | `Location` | links are followed (a copy opens its source and writes through a link at its destination) |

- **A move's source is asked read and delete.** A rename takes the name away, and what the folder holds is reachable where it lands.
- **A trailing separator names no other place.** `dl/` is the entry `dl`.
- **Deleting a folder link removes the link alone.**
- **A file is a tree of one.** A file copied or moved into an existing folder is judged as that one entry under the folder's landing.
- **To a copy, a move, a delete and a pack, a link in a tree is an entry of its own.** A copy re-creates it, a delete removes it, a move renames it, a pack packs it as the link; none reads through it.
- **A recursive listing goes through a link to a folder.** One that leads outside the app asks about the place it leads to; with a no the folder is skipped. Each folder is gone through once, however many links lead to it, and one that leads to a folder above the one listed is skipped. `%files!skipped%` names each folder left out, those the OS won't open included. The folder the step names itself is an error when it can't be read. A link that leads nowhere isn't listed.
- **A yes to a folder covers what it holds** for a step that takes the folder whole: a copy, a move, a delete, a pack, a recursive listing. An entry that a link leads out of the folder, or one in an app's stores, goes through the gate itself. A step that names one file in a folder asks about that file.
- **Check all, then do.** A copy, a move or a recursive delete asks the gate about every entry it touches, both ends, before anything is touched. One refused entry refuses the whole verb.
- **What an overwrite takes away is a delete.** A folder moved over a folder asks `delete` for every entry that goes, before anything is touched, and neither may hold the other (`MoveOverItself`). The folder there is taken away only once the other is in its place: a move that fails leaves it as it was. On Linux a folder moved to another disk is copied whole and then taken away; on Windows and macOS it can't be moved there.

What a move deletes (the folder that was at the target, the source once it is copied to another disk) goes entry by entry, from a list, never by a recursive delete. The list is what the old target held right before it gave way, and what the copy copied. Something that comes there in the meantime, or can't be deleted, stays in a hidden folder beside it named `.<id>.part`, and the step's error names that folder; the move itself is done. A copy that fails and can't all be cleaned up again is `MoveLeftover`, naming the folder with the rest. A file written to after it was copied goes with the folder it was in, as with `mv`.

If plang itself is stopped in the middle of a move (killed, or the machine goes down), a hidden `.<id>.part` folder can be left beside the target or the source, with no error to name it, since nothing is left running to say so. One beside the target can hold the folder that was there before. It can be moved back or deleted by hand.
- **A program named by its path is asked about (`execute`) before anyone looks for it.** A bare name is looked for on the machine's PATH first.
- **A pattern that names a folder** (`../*`, `in/*.txt`) lists that folder, asked by its own gate.
- **The anchors are landed once.** `app.filesystem.root`, `.os` and the stores' folder are paths, each landed once and kept for the app. Containment is the path's `IsUnder`: the folder itself, or a location past a separator (`/root2` is not under `/root`).
- **An unpacked link points inside its folder.** An archive unpack refuses a link whose target leaves the folder it was made in.

## One writer at a time

A file is written by one step at a time: `save`, `append`, a copy or a move onto it, a link, a download and an unpack wait until whoever has that file is done (`filesystem.lock`, `PLang/app/type/item/path/file/filesystem/lock/`). A read of a whole file waits too, and holds the lock while the bytes are read, so it never gets half a write. What is read as it streams (a copy's source, a pack, a file that is sent) doesn't wait, since a stream can stay open for long: a copy taken during an append can hold half a row. A pipe or a device is read with no lock. Two files never wait for each other.

- **Which file** is the place the gate answered, so a link and what it leads to are one. A hard link is another place, with a lock of its own.
- **Whose:** the root app's file system holds the locks and the apps under it ask it, so a file a sub app and its maker both write is one.
- **For how long:** while the bytes land or are read. The value is judged, opened and encoded before, and a download's content is all here first, so nothing of the program runs while a lock is held, and a step holds one at most. A step that waits to write stops waiting when it is cancelled or times out; a whole read that waits can't be cancelled, and waits until the write before it is done. A lock nobody holds or waits for isn't kept.
- **Append** holds it from its look at the file until it is written. One that breaks halfway (a full disk) leaves the file as it was, and a file it made is deleted again (on Linux; elsewhere an empty one can be left, since only there is a file known to be new). When putting back what was there fails too, the error is `AppendLeftover`, which says the file isn't as it was. A power cut in the middle is not covered: a `.json` list can then be without its `]`.
- **Two plang programs** on one folder don't see each other's locks.

## What the rules do not cover

They hold for plang's own steps. A program or DLL an app runs or loads from its own folder asks nothing and runs as the OS user, so it reads what that user reads, every app's `.data` included. A program held to a folder reads the `.data` in it.

## File map

| What | Where |
|---|---|
| The gate | `PLang/app/type/item/path/this.Authorize.cs` |
| The gate's yes for a file, and what an entry under it gets | `PLang/app/type/item/path/file/this.Authorize.cs`, `path/file/place/this.cs` |
| Where a file verb acts (`Location`, `Spot`, the transfer walk) | `PLang/app/type/item/path/file/this.Operations.cs` |
| The disk, the looks, the folder held open | `PLang/app/type/item/path/file/filesystem/this.cs` |
| A folder, `%!app.filesystem.folder.list%` | `PLang/app/type/item/path/file/folder/this.cs` |
| `check`, `give`, `request` and the provider | `PLang/app/module/permission/` |
| The refusals | `PLang/app/error/PermissionDenied.cs`, `StoreDenied.cs` |
| The shipped goals | `os/system/event/PermissionDenied.goal`, `os/system/permission/HandlePermissionDenied.goal` |
| Tests | `PLang.Tests/Modules/App/Modules/permission/`, `test/plan/identity/`, `test/plan/permission-gate/` |
