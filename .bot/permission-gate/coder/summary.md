# permission-gate — coder

**Version:** v1

## What this is

An app can't open the permission gate for itself. An event may see the question, ask for a permission, have the check tried
again, and refuse; it never turns a no into a yes. Around that: a listing names what it left out, a permission lasts for the
run unless the step says longer, a question that waits is never read as a yes, and only a path reaches the disk.

## What was done

All five stages of `architect/plan/start.md`; decisions in `architect/summary.md`.

| Stage | Commits |
|---|---|
| 1, the gate | 7d593e80c, c7948d280 |
| 2, the listing | c237d2cd5, 27c390af6, 795ec871e |
| 3, how long a permission lasts | 744bda5b8 |
| 4, waiting questions, links | f44dd48d9, c91657530 |
| 4 and 5, making room, `WriteBytes(overwrite)` | c8681f235, ca77dae69 |
| 5, the goal list and the schema's refusal | fb84f4ef8 |
| 5, only the path reaches the disk | f747b55e8 |
| a stream's write whole or nothing, the goal list once (30-34) | 6356cfa29 |
| after the review: an unpack leaves the old file (37, 39, 42, 43), `pack` asks its file first and refuses a url unasked (36, 44) | 15fb78bb6, afd7c9558, dfff764b1, e36485bfe |
| a listing goes through links (35, 45) | eaa107d01 |
| the review's 11, 15, 16 and older smells; its 17 is in eaa107d01 | f0d79a32f |
| a listing asks once about a place (46) | cfc2f2c5d |
| `give` opens `Expires` and `Always` once (59) | the commit before this line's |
| the place the gate answers is the place touched; a folder listed once; `pack` walks a folder as a copy (49 to 62) | abd967c7c |
| a file replaced while it's open is the one judged; a moved place is answered, never thrown (`Touch`, one member for every verb of the file path); a name in another case; `Use` in http, browser and window (63, 64) | 313a6ba10 |
| a file renamed away as it is opened is opened again (66) | 7d621841d |
| what the disk does by name is done in the folder held open; a new file is made as new; a name is compared exactly (67) | 4c026bf19 |
| the folder held open is a class of its own; a new file is written through the handle that made it; the rename says when it is another disk; what is there is asked in the held folder (68 to 70) | a9c694df2 |
| a move on a libc without `renameat2` (73) | 148dd7f7a |
| what an ask of the gate costs, cut (74): `exists` 8,864 B to 6,360, a read 9,968 to 7,177 | 115db7de7 |
| the audit's small ones (76): a listing's own path asked by `Stat`, a single-file `pack` asks the gate first, the messages on skipped folders say one may not be allowed | the commit this line came with |

**The place (49 to 57).** `Authorize` answers a `path.file.place`, which only the gate makes (PLNG008 fails the build on
another). The filesystem's touching methods take a place, never a path. What is opened is looked at once it is open. A
delete, a rename, a new file, folder or link and a listing are done in the folder, held open and asked where it is
(`Folder`, private in the filesystem: the OS is handed `/proc/self/fd/N/<name>`), and so is whether it is there and how big. A program's start, a socket and the database are looked at right before. A link moved on the way since the answer
gives `PlaceMoved` (403).

**Known limits.** The look is on Linux only (57). A read asks again when its file is opened. Between the look and the
touch a small window is left only where something else opens by name: a loaded assembly, a started program, the database, a
socket, Chromium (67). A move without `overwrite` is `renameat2`, which refuses in one step; a disk or a libc that
can't gets a copy and a delete (73: run with the call taken away, not on Alpine). A disk that takes a name in any case refuses a file it holds in another case (67). A move of a file
or a link to another disk is a copy and a delete, so a stop between them leaves both; a folder isn't moved to another disk,
as before. `/dev/shm` is an ordinary disk, no device.

**Tests changed, for the test designer.**
Only the signature, or how the gate's answer is read: `DataAssertions` (`IsYes`), `SameRootSubAppProbeTests`,
`SubAppStoresShapesProbeTests`, `SubAppContainmentProbeTests`, `StoreDeniedTests`, `GatePlaceTests`, `GateListingTests`,
`ArchiveActionTests`, `DeleteMoveWindowTests`, `RealPathGateTests`, `ReadableTests`, `ShippedIdentityStoreTests`.
What they expect (62): `GateArchiveTests.APackWhoseFoldersQuestionWaits…` (was `APackWhereAFilesQuestionWaits…`) gives
nothing on the folder; `GateStreamTests.APackWhoseQuestionWaits…` the same; `GateStreamTests.APackStoppedHalfWay…` (was
`ARefusedPack…`) is stopped by a disk that can't open the second file; `GateListingOnceTests` lists the folder once, under
its own name. New: `PlaceTests`, `PlaceBanTests`, `MoveToAnotherDiskTests`. Mutations seen red in `PlaceTests`: no look, and an opened file always
taken as the place.

The shape of stage 5: the filesystem's methods are `protected internal`, and PLNG007 (`PLang.Generators/Diagnostics/Plng007.cs`)
fails the build on a use of one outside `PLang/app/type/item/path/`. `%!app.filesystem.folder%` is a path
(`path/file/folder/this.cs`) whose `list` is the path's own listing, asked for folders.

## Code example

```csharp
// before: a module asked the disk, which asks nobody
if (!context.Filesystem.IsFolder(folder)) return …;

// now: it asks the path, and hands back a refusal or a waiting question whole
var stat = await folder.Stat(context);
if (!stat.Success || stat.Exits) return stat;
if ((await stat.Value())!.IsFile != false) return …;
```

## What is left

- The tester's whole gate on the head, then the merge. The audit passed (v1), the bench holds (74).
- `give`'s text says a path with no wildcard is that path alone; for a step that takes a folder whole, its yes covers what
  it holds (62): the builder and docs.
- **For the tester: no test runs the error of 34.** A file in a folder that can't be written is refused for a stream, with
  the folder named (`filesystem/this.cs`, `Write(stream)`), but the tests run as root, which may write in every folder.
- `LoadAssemblyAsync` on path keeps its `Async` (47): its rename goes to Ingi with the other names.
- Docs: `filesystem-permission.md`,
  `docs/modules/permission.md`, PLNG007 in `Documentation/v0.2/bans.md`, and what a whole write loses (34, 38).

For `two-answers`: the places that take a waiting question for a yes (40).
