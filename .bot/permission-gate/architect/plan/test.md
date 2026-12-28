# permission-gate: tests

**Plang** tests are written in words, built by the builder, and live in `test/plan/permission-gate/` at the path of what they test. **C#** keeps the edges.

A test of a refusal asks the disk or the file's content, not only the error: nothing was read, written, deleted or run.

## The gate

| # | What is tested | Today | Where |
|---|---|---|---|
| 1 | An event before `permission.check` cancels it with true: a read outside the app stops with `PermissionDenied` | red | plang |
| 2 | The same for write, delete and execute | red | C# |
| 3 | The app's own `system/event/PermissionDenied.goal` holds `ignore` | red | C# |
| 4 | An event before `permission.request` cancels it with true | red | C# |
| 5 | The person says no, and the app's `on error in action permission.request, ignore` (and a recovery that succeeds) | red | plang and C# |
| 6 | An ignore bound on `%!app.module.permission.on.error%` | red | C# |
| 7 | The app is given read, and the step writes | red | C# |
| 8 | A sub app does 1 against its maker's folder; a sub app of a sub app against the first one's; one against a sibling's | run: all three red | C# |
| 9 | An app sets its System's input channel to a goal that answers `y`, and binds an event on `output.ask` as System: the person is still the one asked | run: green | C# |
| 10 | An event writes on the check's own path or verb (`%!event!item%`): the gate judges the path it holds itself | run: green. `%!event!item%` is the catalog's `permission.check`, with no path or verb; a write on it fails (`CannotSetChild`) and, ignored, changes nothing | C# |
| 11 | An event bound before the check that answers after a timeout, and one on `%!app.module.permission.on.start%` | run: both red. "Answers after a timeout" is tested as a cancel that comes after a 300 ms wait. A timeout clause on the check (`timeout after 1ms`) whose Timeout error the app ignores: run: green. The ignore doesn't take that Timeout, the step fails with it and nothing is read | C# |
| 12 | A url, with 1 | run: red, the url is fetched | C# |

## What must stay as it is

| # | What is tested | Where |
|---|---|---|
| 13 | `y` opens for this run, `a` for good, a length of time until it ends; the person is asked once, and the read runs once | plang and C# |
| 13b | A permission with a wildcard, and one that has expired | C# |
| 13c | An event that throws refuses, with its own error | C# |
| 13d | A read in the app's own folder starts no `permission.check` | C# |
| 13e | A question that waits for its answer (a message channel) still suspends the goal. Run: it does for a recovery on the refused check. The question that the root's own `HandlePermissionDenied` asks doesn't suspend, it refuses (decision 11): left as it is, in the backlog | C# |
| 13f | **The root's `HandlePermissionDenied` gives without asking** (Ingi's key): an app reads, writes, deletes and runs places outside it, and nobody is asked. The root reads that goal from the os folder alone, so a test adds the goal in memory, as the ones beside it do | C# |

## Nobody takes a question that waits for a yes

`Exits` is true and `Success` is too when the gate's answer is a question that waits. Read, not run: seven callers look at `Success` alone, so they would go on.

| # | What is tested | Today | Where |
|---|---|---|---|
| 24 | With 13e's recovery that asks, a copy of a file outside the app: nothing is copied, and the goal waits | run: red. The file is copied, the goal goes on to its next step | C# |
| 25 | The same for a move (the source stays, nothing lands), and for a copy and a move whose destination is outside | run: all red. A move takes the outside file in, and moves the app's own file out | C# |
| 26 | The same for a folder that holds a link to a file outside: a copy of the folder touches nothing | run: a link **in the folder copied** asks nothing, it is copied as a link, so no test. A link **where the copy writes**, leading outside, is red: the file outside is overwritten, and that is what is tested | C# |
| 27 | A database file outside the app: the store isn't opened, and the step fails with an error that says why | run: red. The database is created | C# |

## The listing

| # | What is tested | Today | Where |
|---|---|---|---|
| 14 | A recursive listing where the app's folder holds a link to a folder outside (35): one question, about the place the link leads to. With a yes, its files are listed under the link's name; with a no, the others are listed and `%files!skipped%` names the link. With permission for that place already given, nobody is asked. A question that waits is the listing's answer | run with 35: red in all four (nothing under a link is listed, nobody is asked, no question waits) | C# |
| 14b | **Changed by 60:** a link to a folder inside the app adds nothing: its files are listed once, under their own name, nobody is asked, and `skipped` doesn't name it. The same for one that leads back to a folder on the way to it and for two that lead to each other. One to a folder above the one listed is in `skipped` | run with 60: red, a folder under the one listed comes twice, two links to each other give four entries, and the link back up is still named | C# |
| 15 | One folder can't be read: the other files are listed, `%files!skipped%` holds that folder | red | plang, or C# where the test runs as root (root reads every folder) |
| 16 | Nothing skipped: `%files!skipped%` is empty, and naming it is no error | red | plang |
| 17 | The folder named by the step can't be read: an error | green | C# |
| 18 | A copy, a move and a recursive delete stop at a folder they can't read, and nothing is touched | green | C# |
| 33 | `list files in / matching '../*'` in a sub app: refused, no name outside is listed, files and folders alike. `matching 'in/*.txt'` lists as today, and `/tmp/*` lists under the folder named | the coder's run was red; before stage 2 mine too: `../*` lists the maker's files as `/er.txt`, `/ret.txt`; asking for folders throws `ArgumentException` (empty child); `/tmp/*` throws a raw `ArgumentException`. `in/*.txt` green. With stage 2 (c237d2cd5): all green | C# |
| 34 | (35: a link to a folder of goals inside the app is built and run as any folder; one that leads outside, with a no, is named as left out.) A build and a test run with a folder that can't be read, and with a link to a folder of goals: the other goals are built and run, and both say which folders they left out | with a no, the outside link is named (green). A goal behind a link inside: red, build and test run find nothing | C# |
| 35 | The build's filesystem answers its own folders: `list files` recursive in a build finds a file in a folder made there, and none in one deleted there; the rest are the disk's. A link to a folder is gone into on both (35) | run with 35: red, disk and build (the link is not gone into) | C# |
| 37 | A build of a folder outside the app, and a test run over one, where the question for permission waits: the question is the answer. It never reads as a folder with no goals or tests in it, and no report says that all passed | run: green with 27c390af6; red with that commit's six source files back at c237d2cd5 (the test run reports `0 total`; the build goes on). A control, the same run given the folder, reports `1 total` | C# |
| 38 | `pack` of a folder that holds one it can't read: it stops and names the folder, and no archive is left that looks whole. A folder that holds a link: the link is in the archive as a link, tar and zip, and what it leads to isn't | red with c237d2cd5 (the coder ran it); the coder's tests, `ArchiveActionTests` | C# |
| 39 | A step that names a schema (`line`) whose file is in a folder that can't be read, or behind a link that leads outside and got a no (35): the refusal says which folders weren't looked in. With nothing left out, it reads as today | red with c237d2cd5, by reading | C# |

## How long a permission lasts

| # | What is tested | Today | Where |
|---|---|---|---|
| 19 | A holder's `give` that names no period: the app reads in this run, and a new run asks again. Nothing is stored | red | plang |
| 20 | `give … for good`: a new run reads and asks nobody | red (the words are new) | plang, the `always` test in its new words |
| 21 | `give … for 1 day`: stored, and counts until it ends | green | plang |
| 22 | `for good` and a length in one step: the build refuses it and says why | red | C# |
| 22b | The same when `Always` is a variable that holds true at run: the give fails, with the same error, and gives nothing | red | C# |
| 23 | `Always` that names a variable never set, or a text that is no yes or no: the give fails with that error | red | C# (`GiveOptionTests`, which asks the same of `Run` today) |

Tests that give with `Run=true` today change with the option, as named changes: `PermissionCheckTests`, `PermissionDeniedEventTests`, `PermissionRequestTests`, `StoreDeniedTests`, `GiveOptionTests`, and what gives with no option and means for good. What each one asserts stays. Until stage 3 is in, `Shared/Giving.cs` writes `ForGood()` and `ForTheRun()` for whichever catalog is there; right after it, both become the one form that is left (the test designer).

`AHeldPermission_WhoseSignatureEndsMidRun` gives for the run and for 3 seconds at once, which no step can say after stage 3. It stays, with its permission signed directly, as the gate's fixture does it.

## What the sweep found on the gate (stage 4)

| # | What is tested | Today | Where |
|---|---|---|---|
| 28 | `move 'tmp' to '/B', overwrite`, where `B` holds a sub app's `.data`: `StoreDenied`, as `delete '/B' recursive` answers; nothing is moved, and the store is there | run (C#): red, the move goes on and the store is gone. Plang not built yet | plang, and C# for the store's file |
| 28b | (28: refused with `MoveOverItself`, not `StoreDenied`) The same onto `/`, the app's own folder, and in a build (its filesystem deletes the same way) | run with `MoveOverItself`: red, disk and build. Refused as `PermissionDenied` for the store: the walk is still there | C# |
| 29 | The same onto a folder outside the app, where the app was given write and not delete: refused, nothing touched. With delete given too it goes through | run: red with write alone (the move goes through); green with delete too | C# |
| 30 | `move 'tmp' to 'old', overwrite` inside the app: goes through and asks nobody, as today | green | plang |
| 31 | A copy and a move from a url to a file that's there, without `overwrite`: refused, as from a file; the file is as it was, and the url gets no delete. With `overwrite`: replaced | run: copy and move without `overwrite` red (the file is replaced); with it green | C# |
| 31b | A copy of a folder that holds a link, where a file is at the link's place, without `overwrite`: refused, the file is as it was | run: red, the file is replaced by the link | C# |
| 32 | 13e's waiting question, one step above `Authorize`: a download to a place outside (with and without its hash), a DLL loaded from outside, an upload of a file outside, an image outside in an llm message: the goal waits, and nothing is written, sent or loaded | run: all five red. Download: says success, question lost (hashed: a mismatch of an unread body takes its place). DLL: InvalidCast. Upload: "Cannot convert ask to binary", nothing sent. Image: the request IS sent, with the path's text as the image data, not the file. With f44dd48d9: green | C# |

## Only the path reaches the disk (stage 5)

| # | What is tested | Today | Where |
|---|---|---|---|
| 40 | `write out %!app.filesystem.folder.list%`: the folders in the app's own folder, none of them `.data`; `%!app.filesystem.folder%` is `/`. `foreach` over it, and each one's own `list` gives the folders in it | written, not built yet (`app/filesystem/folder/`) | plang |
| 41 | `%!app.filesystem.folder["//elsewhere"].list%`, outside the app: `PermissionDenied`, and no name of anything there in the answer or the error. With permission given: its folders. Where the question waits: the question is the answer | run: red, all three (`folder` is no name yet) | C# |
| 42 | A `folder` is a `path` to a step: `%!app.filesystem.folder!type%` says so, and no new type is in the type list | run: red (`folder` is no name yet) | C# |
| 43 | A recursive listing of `//data` with permission for `//data` alone still finds what is in its folders, and asks once | run: green with the permission held. Asking and saying `y`: red, but for the handler's old `.pr` (see below), not for the listing | C# |
| 44 | Every method on the filesystem that touches the disk is reachable only from the path: none is public, on the disk's or the build's, and the build fails on a call from any other file (a compile test, as PLNG002 has). `root`, `os` and `folder` are public | run: red. Both filesystems have public methods; no error for a module that calls one (the two controls are green); `folder` is missing | C# |
| 45 | `pack` of a folder outside the app, and of a name outside where nothing is: the same `PermissionDenied`, so the answer doesn't tell whether it's there | run: true. A folder there: `PermissionDenied`; nothing there: `PackNeedsFolder` | C# |
| 46 | A move with overwrite where the target holds the source (`move 'tmp' to '/'`): refused before anything is touched, on the disk and in a build | run: red in all four (disk and build). Onto the app's folder or `a/`, the disk deletes the target with the source in it; a build answers success | C# |
| 47 | An archive that holds a link named `B`, unpacked where `/B` is a folder with a sub app's `.data`: `StoreDenied`, nothing is deleted. The same where `/B` is a folder outside the app, given write and not delete: refused, nothing touched | run: a link red (the store is gone; outside with read and write, the folder is gone). A file in its place is refused: green | C# |
| 48 | An unpack into a folder outside the app that was given write alone, with nothing in it: goes through, and nobody is asked for read or delete. A file that's there is replaced by the write; a folder that's there needs delete | run: red. With write alone it asks for `read` on the folder, and is refused; with write and delete the same | C# |
| 49 | An oci layer's opaque folder: its files, its folders and its links are gone, and what a link led to is untouched | red (the coder ran it) | C# |
| 50 | A program named by its path outside the app, with no permission: the same `PermissionDenied` whether it's there or not. With `execute` given and nothing there: not found, and it is asked for `execute` once, never `read`. A bare name on PATH as today | run: there: `PermissionDenied` (green). Not there: `ProgramNotFound`, nobody asked, with and without `execute` to give (red) | C# |
| 51 | `pack` of a folder outside the app, nothing given on it, whose question waits: the question is the answer, whole, and no archive is left behind (62: a yes to the folder covers its files, so no file in it asks) | run at abd967c7c: green | C# |
| 52 | `pack` of a folder with an empty folder in it, tar and zip, then unpacked elsewhere: the empty folder is there. A folder that isn't empty is there once, with its files | red (the coder ran it) | C# and plang |
| 53 | `pack` onto an archive that is there, where the folder is refused or its question waits, or the pack stops half way (a disk that opens one file and refuses the next: `IOError`): the old archive is there, byte for byte, nothing is left beside it, and nobody is asked for `delete` | run at abd967c7c: green, tar and zip | C# |
| 54 | A download to a file outside the app, with `write` given on exactly that file: goes through, and nobody is asked about any other place. With nothing given: one question, about that file, before the body is read | run: red. Nothing given: four questions, `write`, `read`, `delete` of `a.zip.part`, then `write` of `a.zip`. `write` given on `a.zip`: the first three, all about `a.zip.part` | C# |
| 55 | A download over a file that is there, whose hash doesn't match, or that is cut short: the old file is there, byte for byte, and nothing is left beside it. A user's own file named `<name>.part` is untouched by a download that goes well | run: a wrong hash and a cut body leave the old file, nothing beside it (green); a user's own `.part` is lost (red) | C# |
| 56 | A template rendered from a file outside the app, where the question waits: the question is the answer. Today: not found | run: red, with and without `is file`: the goal goes on. The control, the file given, renders | C# |
| 57 | A goal added while the app runs is found by the next walk, and the app's folder is listed once however many goals are added | run: found by the next walk (green); listed again (red: a goal file put on disk after the first walk is found once a goal is added) | C# |
| 58 | `pack` and a copy of a folder that holds a link to a folder outside: the link goes as the link, nothing under it goes along, and nobody is asked about where it leads | run: green, tar, zip and copy | C# |
| 59 | `pack` of a folder outside the app to a file outside, nothing given: the first question is about the file it writes, and the next comes only after its answer. A no to the first: nobody is asked about the folder, and nothing in it is read | run: red. No to the file: the folder is asked about too. All yes: `read outside` is asked first, `write there/out.tar` second | C# |
| 60 | A bad gzip unpacked over a file, and a tar cut short in the entry that would replace a file: the file is there, byte for byte, and nothing is left beside it. A link over a file still replaces it, and a file over a link still replaces the link and never writes through it | run by the codeanalyzer at d1b659551: the gzip leaves the file empty. The tar half: red, the unpack fails and the file holds what of the entry had arrived. Link over file, file over link: green. The gzip half is in too: red, and on 6356cfa29 the file is gone, not empty | C# |
| 61 | The two changes to the code that no test caught (the review's 5): `Clear` that doesn't ask for `write` itself, and a copied link that goes on when `Clear` answers no | run: green. Each mutation seen red (the ask removed: the link is taken; the answer ignored: the link replaces the file), then reverted | C# |
| 62 | A gzip, a brotli, a zip and a tar.gz, each cut in half and unpacked over a file: an error, and the file is as it was. A compressed answer over http cut short: an error | run: gzip and brotli answer success and half the content replaces the file. tar.gz fails (`UnpackFailed`) but the file holds what of the entry had arrived. zip: green. http: plang decompresses no answer (a whole gzip answer comes back as its compressed bytes), so no test | C# |
| 63 | `pack` of a folder to a url: refused, and nobody is asked | run at 6356cfa29: red. Refused (`NotSupported`, no request to the url), but the folder and the file in it are asked about first | C# |
| 64 | **Changed by 60:** a recursive listing of `//data`, given for `//data` alone, where a link in it leads to another folder under `//data`: its files are listed once, under their own name, and nobody is asked | run with 60: red, the file comes twice | C# |
| 65 | **Changed by 60:** two links in the app to one folder outside: one question. With a no, `skipped` names both; with a yes, the files are listed once, under the link whose name comes first | run with 60: the yes is red, the file comes under both links | C# |
| 66 | An app is given `open/` alone, and has a link into it. Its event on the check moves another link, into `private/`, over the first. Read, copy, list, write and delete through the link: nothing in `private/` is read, named, written or taken away. The same when the link is moved to an app's stores | run with the swap at each ask in turn, cfc2f2c5d: red for read, copy, list, write, delete (private and stores), green at every ask only for list of the stores | C# |
| 67 | The same with no event: a person is asked, and the link is moved while the question waits. Their yes opens nothing in `private/` | run with the swap at each question: red for copy, list, delete. Read and write ask one question, and are green at it | C# |
| 68 | A copy from the app's own folder to one outside: while the outside is asked, the app puts a link into `private/` in place of the source's folder. Nothing of `private/` is copied | run: at each of its 3 questions green. At each check, red | C# |
| 69 | A folder copied, and one deleted, in the app's own folder, where a folder further in becomes a link into `private/` after the walk and before it is reached. Nothing in `private/` is read or taken away, and the verb fails | run: red, copy (the file in private/ is copied) and delete (it is removed) | C# |
| 70 | A program given through a link, the link moved to another program before the start: the other never starts. The same for the folder it runs in | run: red, the other program starts, and the folder moved to is read | C# |
| 71 | A program that is a link, its name telling it what to be, is started under that name | run: green | C# |
| 72 | A download to a place outside that was given: while its content comes, a folder on the way becomes a link into `private/`. Nothing lands in `private/`, and the write fails | run: green. The side file goes with the folder that is moved away, so the rename fails and nothing lands | C# |
| 73 | A program held to a folder: a folder above that one becomes a link into `private/` while the gate asks. The program never starts, so it reads nothing in `private/` | run: red, the program starts and reads private/held | C# |
| 74 | A listing where a link leads into an app's stores: the link isn't listed and isn't in `skipped`, for files and for folders | run: green, files and folders. With the hiding taken out: red here, and none of the 1582 Runtime tests is | C# |
| 75 | A link that leads nowhere isn't listed | run: red, it is listed | C# |
| 76 | A link made over a file, where the link can't be made: the file is still there with what it held | run: red, the file is gone (a tar link whose target is too long for a link) | C# |
| 77 | Eight folders in the app, each with a link to every other: the listing answers at once, each file in it once | run: red, the disk of the test stops it after 200 folder reads (a right listing needs under 20) | C# |
| 78 | A link to a place outside and one to a folder under that place, in either order of their names: each file once | run: red in both orders, y.txt comes twice | C# |
| 79 | A link to a file that is listed anyway: both names are listed | run: green | C# |
| 80 | `list files in / recursive` where a folder in the app is a link to another in the app, in words: each file once | built (f9c953bfa): red, `%files%` holds both /shortcut/a.txt and /real/a.txt | plang |
| 81 | `pack` of a folder that holds a link that leads nowhere, tar and zip: the link is in the archive, as it is written | run: green, tar and zip | C# |
| 82 | `pack` of a folder outside the app, with folders and files in it: one question, as a copy asks | run: red, 6 questions, one per folder and file | C# |
| 83 | `pack` of the app's own folder: it succeeds, and no store is in the archive, a sub app's neither | run: green, tar and zip | C# |
| 84 | `pack` of a folder with a link that leads into an app's stores: the archive holds the link as it is written, and nothing of the stores | run at abd967c7c: green, tar and zip | C# |
| 85 | Four writers replacing one file while four read it: every read gets one version whole, and none is refused | run at 4c026bf19: green | C# |
| 86 | A link moved to a file beside it whose name is the judged one's with ` (deleted)` after it: refused | run at 4c026bf19: green | C# |
| 87 | A place that moved before a delete, a read, a stream's write, a listing, a copy: the verb answers `PlaceMoved` as its error, and throws nothing | run at 4c026bf19: green | C# |
| 88 | A file renamed away and a new one put in its place, over and over, while four read it and one appends to it: none is refused as `PlaceMoved`; a read may find no file in between | run at 4c026bf19: green | C# |
| 89 | A folder that another loop swaps, over and over, for a link to a folder nobody gave, while a step deletes and moves a file in it: the other folder's files are all there, unchanged, after every try | run at 4c026bf19: green | C# |
| 90 | The same swapping, while a step saves a new file, makes a folder, makes a link: nothing new is in the other folder, an empty file neither | run at 4c026bf19: green | C# |
| 91 | The same swapping, while a step lists the folder: every answer names the folder's own files or is refused, never the other's | run at 4c026bf19: green | C# |
| 92 | An open file whose path differs in case alone from the judged place (two folders, `b` and `B`): refused, with no link on the way when it is asked | run at 4c026bf19: green | C# |
| 93 | A delete, a move, a save and a listing the OS refuses (no right to the folder): the error names the path the step wrote, and nothing of `/proc` | run at 4c026bf19: green (no listing the OS refuses root was found) | C# |
| 94 | A save without `overwrite`, a copy and a move without it, while another program puts its own file at the same new name by a rename: either plang made the file, or it is refused; the other program's file is never replaced | run at a9c694df2: green | C# |
| 95 | A plang started held to a folder (`terminal.start` with `Read`, `Write` and `Delete`) moves a file in that folder: it moves | run at a9c694df2: green, held and free, with `/proc` given to read. Held without `/proc`, plang does not start at all (`Failed to create CoreCLR`), so no started plang meets the refused `fdinfo` read | C#, skipped where the kernel can't hold |
| 96 | The swapping of 89, while a step asks if a file is there and how big it is; the other folder holds one of that name and another size, and one the own folder lacks: every answer is about the folder's own, or refused | run at a9c694df2: green | C# |
| 97 | The swapping of 89, while a step lists a path that is a file: the answer is the own folder's file, or a refusal, never that the other folder holds one | run: red. Of 500 tries at the other folder's name, 12 listed it | C# |
| 98 | `pack` as a single file (`gzip`) of a folder outside the app, with no permission: refused as any read, before anything says it is a folder | run: red, it answers `PackNeedsBundle` | C# |

**Found while running 43:** on this branch every `y` and `a` answer to the permission question is refused. The shipped `os/system/permission/.build/handlepermissiondenied.pr` still sets `Run`, which stage 3 removed, so it waits for the builder's rebuild. 11 tests of `GateStaysTests` and `HandlePermissionDeniedTests` are red for it. Since 29485774b (the rebuild): all green, the asking form of 43 too.

## Notes

15, 17 and 18 can't make an unreadable folder as root: they need a filesystem of the test's own that refuses it.
