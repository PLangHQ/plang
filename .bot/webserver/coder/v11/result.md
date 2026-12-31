# webserver stage 4, files (v11)

## What was built

1. **runtime2 merged in** (70c4f4741).
2. **What stage 2 left:**
   - **An event's pattern** (107, F16) is read by `segment/list`, as a route's address is. One that would cover nothing is refused, naming what is wrong in it.
   - **Templates in xml** (108, F17) escape their values: every xml mime, as html.
   - **A rendered svg** (109, F18). The web wasn't alone: `image.Encode` made an image of any text, reading it as a place, so `file.save` to an `.svg` failed too. A text of one of image's own formats is now its characters. The console writes text and never asked the image.
   - **`action.IsParallel(context)`**, asked by `webserver.start` and `event/call`.
3. **`route/static`** answers for itself. The list still only picks one.
4. **The file** is found from the request's one settled path, asked of the gate by the server's app, judged on the place the gate answered, and that place is what is opened.
5. **One place sends a file:** `type/file` says what goes back, `type/file/part` is the bytes, and `type/answer.Send` puts them out. A static route and `write out file` both go there.
6. **An event that names a file's address** makes the app, and nothing else does. The time stands still while the file is sent, and goes on for what the guard started.

## Small things I settled

- **`before request` with no address never makes an app for a file; `before request to /**` does,** and then all that is bound runs. So `LoadUser` alone doesn't load a user for each picture.
- **A link out of the app** is refused before the gate is asked, since the gate would have a person asked for it. The `error` channel says `PermissionDenied` with the place.
- **A dot name is judged on each part of where the file lies,** a goal and a `.pr` by the end of a name, as a disk opens it: whatever case, and with dots, spaces or a `:stream` after it. A folder whose name ends in `.goal` is never sent from either.
- **A plain missing file** says nothing on the `error` channel. What the gate refused does.
- **The tag** is the file's time and length, with `-gzip` or `-br` when it is packed. What the file is, is read before its bytes: one changed in between goes with the old tag, and is asked for again.
- **A part is never packed,** and `If-Range` takes the tag of the file as it is, or its exact time.
- **A file a goal writes out:** a part only when it is the first thing written, with status 200, and isn't text, since a text page may have more after it. It says no tag and gives no 304. After a part the answer has ended.
- **What a guard says of the head stands** (`Cache-Control`, `Content-Type`). `Vary` is added beside theirs.
- **A visitor who leaves** ends the reading, and is no error on the channel.
- **`*` in `add route` is refused,** and `{ }` in every address.

## Not built, and why

- **A named pipe or a device** can't be told from a file by `Stat` without a new member. A file with the size 0 is never opened, so a server doesn't wait on one: it goes out as empty.
- **Files with no mime** (`.ico`, `.mjs`, `.wasm`, `.vtt`) go as `application/octet-stream`. Formats are locked. In the backlog.
- **A file being written to while it is sent:** on Linux an `append` during a download goes through (run). Windows may refuse it, by reading `filesystem.Open`. I first changed that open to share the file, but my test was green without the change, so I took it out again (217ef28e4 has it, the next commit doesn't). In the backlog.
- **Windows** spellings (`Start.goal.`, `::$DATA`) are judged, but only a Windows disk would show them. The tests ran on Linux.

## Tests

- Every stub of rows 49 to 75 has its body, none removed or renamed. Mine beside them: patterns with a star, `/**` beside no address, a rendered svg, and xml templates.
- `AFileWithNoEventOnItsAddress_MakesNoApp` counts bytes against one and a half births, on all threads: a file takes about 31 KB, an app's birth about 30 KB, so the fixture's "more than half a birth" can't tell the two apart.
- **Broken to see them fail (rows 53 to 57, 69 to 72), all reverted:** the never-sent judge off (19 red), the guard off (15 red), the link's check off (2 red), every file guarded (1 red), a pattern that covers words only (6 red).

## OBP

Patterns: a type per kind, decided at birth (`route/static`, `segment/glob`, `segment/folder`); one door (`type/answer`); one question, one answer, on the element (`type/file`; `action.IsParallel`).

Smells checked against the diff: glued name, creative name, naked collection, middleman, stored twice, flat copy, stray helper, broken seal, late stamp, fork, second answer, verb+noun. One is mine to name: `request._time` is set after birth, when the app is made.

New names, all internal: `webserver/type/file`, `file/part`, `answer/content`, `route/static`, `segment/glob`, `segment/folder`, `request.IsNamed`, `request.Absent`, `answer.IsGone`, `action.IsParallel`.

**Locked core:** no public surface changed. `action.IsParallel` is internal and is the one the brief asked for. In `image.Encode` only the behaviour changed.
