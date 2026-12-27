# Filesystem Permission

The gate between PLang code and the host's files. Every path verb runs `path.Authorize(verb)` before any I/O (`PLang/app/type/item/path/this.Authorize.cs`). Access follows the app, never the actor, and the runtime asks nobody: the gate answers ok or `PermissionDenied`.

The user's side is in `docs/modules/permission.md` and `doc/files-and-permissions.md`.

## The gate

```
1. Place: where the verb acts (see "Where a verb is judged"). A place the gate can't tell (its links loop, or run past 40) is LinkLoop (403), at every door.
2. Standing(verb, place): in the app's folder, every verb; in the os folder, read and execute. Never in an app's stores. → Ok
3. An app's stores → PermissionDenied (StoreDenied), never asked, never given
4. named && AskedByOs → Ok (a step of a goal that ships with plang, naming the path itself)
5. permission.check → Ok, or PermissionDenied carrying the path and the verb
```

Step 4 is the trust of what ships with plang, by the asking step's own goal (`this.Authorize.cs`, `AskedByOs`), never a goal further up the call. A path such a goal was handed (a parameter, a variable) is judged as any other; only the running app's anchors (`%!app.filesystem.root%`, `%!app.filesystem.os%`) may stand in what it names.

Step 5 goes through the composed action, so `permission.check` is an ordinary action with its events around it. The path verbs call the gate; so do the terminal, browser, screen and file-channel doors that need a raw path (see `bans.md`, "System.IO").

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

An app replaces either goal with a file of its own. The root reads `/system/` from the os folder only, so no file changes its handler: a top-of-drive `/system/` belongs to whoever can write there, not to an app.

A missing handler is a 404, carried in the retry's `PermissionDenied`.

## The app's stores — `.data/`

`.data/` holds an app's stores, its identities' keys among them. A step's file verbs are refused there, for any app's stores; plang's stores open their files through a kind of path only they hold (`path/file/store/`). A link anywhere from `.data` down is refused with `StoreDenied`, and no app is born in a folder named `.data` (`apps.md`). The name counts as a disk opens it: in any case, cut at a `:`, trailing dots and spaces dropped.

A move never carries a folder that holds a stores' folder, whether the stores are there yet or not.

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
- **A link in a tree is an entry of its own.** A copy re-creates it, a delete removes it, a move renames it; nothing reads through it.
- **Check all, then do.** A copy, a move or a recursive delete asks the gate about every entry it touches, both ends, before anything is touched. One refused entry refuses the whole verb. `list` leaves out the entries the gate refuses.
- **The anchors are landed once.** `app.filesystem.root`, `.os` and the stores' folder are paths, each landed once and kept for the app. Containment is the path's `IsUnder`: the folder itself, or a location past a separator (`/root2` is not under `/root`).
- **An unpacked link points inside its folder.** An archive unpack refuses a link whose target leaves the folder it was made in.

## What the rules do not cover

They hold for plang's own steps. A program or DLL an app runs or loads from its own folder asks nothing and runs as the OS user, so it reads what that user reads, every app's `.data` included. A program held to a folder reads the `.data` in it.

## File map

| What | Where |
|---|---|
| The gate | `PLang/app/type/item/path/this.Authorize.cs` |
| Where a file verb acts (`Location`, `Spot`, the transfer walk) | `PLang/app/type/item/path/file/this.Operations.cs` |
| `check`, `give`, `request` and the provider | `PLang/app/module/permission/` |
| The refusals | `PLang/app/error/PermissionDenied.cs`, `StoreDenied.cs` |
| The shipped goals | `os/system/event/PermissionDenied.goal`, `os/system/permission/HandlePermissionDenied.goal` |
| Tests | `PLang.Tests/Modules/App/Modules/permission/`, `test/plan/identity/` |
