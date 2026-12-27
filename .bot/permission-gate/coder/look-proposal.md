# permission-gate, decisions 49 and 50: where the look lives (proposal, nothing built)

Patterns: *one door* (the disk is the one place a file path meets the OS), *a birth fact, not a search* (the place is
worked out once), *one question, one answer* ("does it still land there?" is asked of the disk only).

## 1. The place, worked out once

Each file verb takes its place first, asks about that place, and hands that place to the disk:

```csharp
if (Location(filesystem) is not @this place) return context.Error(Loop);
if (await Authorize(Verb.read, place, context) is { } early) return early;
await filesystem.Read(place);          // today: filesystem.Read(this)
```

`this` stays only in what the answer and the errors name. `Transfer` walks its tree from the judged source to the judged
target, not from `this` and `destination`. Delete, move and a made link take the `Spot`, as now.

**Visibility change to approve:** `Authorize(verb, place, context)` is `private protected`. The doors outside `path`
(program, sandbox, assembly, database, socket, browser, channel file) can only call `Authorize(verb, context)`, which
works the place out by itself and doesn't say which it was. Working it out again beside that is a second answer, and a
hole. The overload becomes `internal`, or section 5 replaces it.

## 2. The look: one member on the disk

```csharp
// filesystem/this.cs
internal void Look(file.@this path, file.@this place, bool last = true)
```

It asks where `path` lands now and throws when that is not `place`: an `AppException` with key `PlaceMoved`, 403. The
disk's methods have no result to return, the verbs' IO catches don't take an `AppException`, and the action's own catch
answers it whole.

- Every touching method of the disk calls it itself, so no verb has to remember. There `path` and `place` are the same.
- They differ only for what is opened by its written name: a program, and `/dev`, `/proc`, `/sys`.
- `last: false` for delete, rename and a made link: the folder is looked at, never the entry.
- The build's overlay reaches the disk through these methods, so it gets the look with them.

**How it is asked:**

| | Linux | Windows, macOS |
|---|---|---|
| opened for read or write | after the open: `/proc/self/fd/N` | the walk (`Landing`), right after the open |
| everything else | `realpath`, right before | the walk, right before |

`realpath` moves from `Sandbox`'s private class to the disk, and the sandbox asks the disk. What isn't there yet falls
back to the walk.

Windows has `GetFinalPathNameByHandle` and macOS `fcntl(F_GETPATH)`. I would not use them now: neither can be run here,
and on Windows a mapped or `subst` drive comes back under another name, which would refuse good files. With the walk after
the open, a link swapped in and swapped back between the two still gets through there.

**Three things about looking after the open:**
- A file replaced while it is being read shows as `(deleted)`: a stream's write renames over it, which is ordinary. So a
  file that no longer matches is opened once more before it is refused.
- A write opens without emptying, looks, then empties. For a **new** file the open itself makes it, so a link swapped in
  at that instant can leave an empty file in the wrong folder. Never content.
- A list has no handle in .NET. The folder is looked at before its names are read and again before they are handed on.

## 3. Door by door

| Door | The look |
|---|---|
| read, open, write, append | after the open |
| stream's write | at the start, and right before the side file moves in (72); its own `p.Landing` goes |
| copy, per file | both files opened and looked at, then the bytes. `File.Copy` keeps the mode and the modified time, so this must too. Windows and macOS keep `File.Copy`, both ends looked at right before |
| delete, move, make a link, mode, make a folder | right before, per entry (69) |
| list | before and after, per folder |
| unpack's entries | `Follow` hands on the place it worked out; the write is the disk's, so it looks |
| `/dev`, `/proc`, `/sys` | opened by the written name; the look is that it still lands at the judged place, right before |
| program | at the spawn, after the last ask and the arguments: `Look(written, judged)`; started by its written name (71). Its folder is handed over landed |
| folder a program is held to | in `Allow`, after its `open`: the descriptor asked where it is, whole (73). This is exact. The check at `Sandbox.cs:100` stays as the early, better-worded refusal |
| assembly | the judged place, looked at right before `LoadFrom` |
| database | each of its four files right before the first connection. Later connections open by name; security calls that theory, since an app can't replace a folder above its own `.data` |
| display's socket | `/.run` landed, looked at right before the bind (`Display.cs:111`) |
| browser's file url (codeanalyzer) | Chromium is handed the landed place, looked at right before each navigate. It opens after us, so a small window stays. A page reached through a link then finds its relative files beside the real file, not beside the link: a change in behaviour |

## 4. What it costs

Measured on Linux with a 7-part path. The looks were timed at load 42 and the verbs at load 11, so the shares are rough,
and if anything too high.

| | Time | Bytes |
|---|---|---|
| ask the open file where it is | 5 µs | 360 |
| `realpath` | 11 µs | 112 |
| our own walk (`Landing`) | 91 µs | 5,440 |

Worked out from those, not measured as built:

| | Today | The look adds |
|---|---|---|
| a plain read in the app | 710 µs | 5 µs, under 1 % |
| copy a folder, 5,000 files | 2.6 s | about 55 ms for the looks, 2 %. Copying through two handles instead of `File.Copy` is not measured |
| delete it | 1.1 s | about 55 ms, 5 % |
| list the whole repo (4,319 folders) | 0.5 s for `*.goal`, 1.8 to 3.1 s for `*` | about 95 ms: 19 %, and 3 to 5 % |

With our own walk in place of `realpath`, that listing would take about 0.8 s more. That is why Linux uses `realpath`,
and what Windows and macOS would pay.

## 5. If Ingi says yes: the gate hands back the place

An internal type that only the gate makes, `path.file.place`, and the disk's touching methods take only that.

- **Cost, small:** every call to the disk's methods through a filesystem is in two files, 56 lines in `file/this.Operations.cs` and 2 in
  `this.Validate.cs`. The disk's and the overlay's signatures change, and `Authorize` answers a place or a refusal
  instead of null or a refusal, which reaches the ten or so doors outside.
- **What stays on `path`:** `IsFile`, `IsFolder` and reading a link. The walk itself needs them before anything is judged.
  They tell that something is there, never what it holds.
- **An extra door to settle:** an entry under a judged folder is covered by the folder's answer, so a place must be able to make
  the place of an entry under it, and only that.
- **Removes:** the chance to write `filesystem.Read(this)` at all, which is this finding; the `Authorize` overload in
  section 1; and "null means yes".
- **Doesn't remove** the look. A place says where the gate said yes, not that the folder is still there.

I would take it, and build it first: done after 1 to 3, it changes the same lines twice.

## 6. To approve

1. `filesystem.Look(path, place, last)`, internal, new.
2. `Authorize(verb, place, context)` from `private protected` to `internal`, unless section 5 is a yes.
3. The error key `PlaceMoved`, 403.
4. Windows and macOS by the walk for now.
5. The browser's change for relative files beside a link.
