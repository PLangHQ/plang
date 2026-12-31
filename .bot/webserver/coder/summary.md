# webserver, coder

**Version:** v14, stage 4: files, after three reviews. The details are in the `result.md` of v11 to v14; stage 2 is v3 to v10.

**What this is.** Plang answers on the web. Until now only a goal could answer an address. Now the app's own files can, and a goal can guard them:

```plang
Configure
- add static route "/css/**", "/img/**", cache 30 days
- add static route "/video/**"
- before request to /video/**, call Guard

Guard
- if %user% is empty, redirect to "/login"
```

A picture is sent with no app made for it. A film runs `Guard` first, each time, also for a part of it or when the browser has it already.

**How it is built** (`PLang/app/module/webserver/type/`):

- `route/static/this.cs`: a route the app's files answer.
- `file/this.cs`: a file as it is sent, and the one a goal writes out. `Found` asks the gate and the disk once; `Part` says what goes back: all of it, a part, packed or not. `file/part/this.cs` is the bytes, 64 KB at a time.
- `route/static/file/this.cs`: the static route's kind of it. It judges what is never sent on the file it lands on, in one method (`IsSent`), and has the tag, the 304 and what a browser is told of keeping it.
- `answer/this.cs` is still the one place a head and bytes go through. A static route and `write out file` both send through `request.Send`.
- `request/this.cs`: `IsNamed` says whether an event names the address, and only then is an app made.
- `request/time/this.cs`: a request's time. It stands still while a static file is sent, and goes on with what was left.
- `header/list/this.cs`: the headers of a message or an answer, asked by name.
- `module/route/type/address/segment/`: `*` (`glob`) and `**` (`folder`) are segments. A route's address and an event's pattern have one reader.

**What stage 2 left, done first:** a pattern with `%id%` in it covers what its route does (F16); values are escaped in every xml template (F17); a rendered svg is its characters, sent or saved (F18); `action.IsParallel` answers for `webserver.start` and `event/call`.

**What security found in v12, and what changed (F19):** some disks open a file by other letters than its name's (`/video./film.mp4` on Windows, `ss` for `ß` on macOS), and the guard on `/video/**` doesn't know it by those. A static file is now sent only when the address spells each name as the disk does, in any case; any other is a 404.

**What the codeanalyzer found in that, and what changed (v14):** on a Windows disk mounted on Linux another case was a 404 too, and an address that is nothing (`/é`) made the server list a whole folder. The spelling is now asked last, of a file that is there, and in any case on every disk:

```csharp
// type/file, once the disk said it is a file: a static route's kind refuses another spelling
return await Refused() ?? Context.Ok<path>(place);
```

It is tested on a made-up disk that takes such spellings. Nobody has run it on Windows or macOS.

**What the review of v11 found, and what changed:** `/a:b.goal` was served, and is a 404 now. The request's time was lost when a send threw and started over when it didn't; it is a type of its own. The file was two kinds told apart by a null; it is two types. A file was made ready in two places; it is one.

```csharp
// before: a throw skips the last line, and the whole time is given again
if (!isTimed) _time?.CancelAfter(Timeout.InfiniteTimeSpan);
var sent = await _answer.Send(make(_message), context, context.CancellationToken);
if (!isTimed) _time?.CancelAfter(_timeout);

// after: what was left goes on, however the send ends
using var still = file.IsTimed ? null : _time?.Stand();
return await _answer.Send(file, context, context.CancellationToken);
```

**What to know before going on:**

- `before request` with no address runs nothing for a file. `before request to /**` runs for every one.
- A file a goal writes out has no tag and gives no 304, and a part only when it is the first thing written.
- `.ico`, `.mjs`, `.wasm` and `.vtt` go as `application/octet-stream`: formats are locked (backlog).
- A pipe or a device can't be told from a file; one is never opened, and goes out as empty.

**The gate:** `./dev.sh full` on `0e0b9a8b1` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 8342 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1452, 721, 987, 207, 1691 | 0 |
| plang --test | 640 | 0 (639 pass, 1 skipped, 0 stale) |

`AListOfAddresses_TakesOneFromAVariable` is green.

**What's left:**

- The reviews read v14. The builder has nothing to do.
- Nothing is run on Windows or macOS. There each static file asks for a list of its folders, whose cost isn't measured. On Linux only a name with no letter a to z in it does: 52 ms and 25 MB for `é` among 20,000 files, at each request. The way out is a member on the disk, the architect's to say.
- F20 (a guard that only sets 403 sends the film) is the architect's, F14 waits for stage 6, F15 for Ingi. The codeanalyzer's two small ones (its v11) are the next stage's. This isn't merged into runtime2.
