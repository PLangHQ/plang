# webserver, coder

**Version:** v11, stage 4: files. The details are in `v11/result.md`; stage 2 is v3 to v10.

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

- `route/static/this.cs`: a route the app's files answer. It finds the file, asks the gate, and judges what is never sent on the file it lands on, in one method (`IsSent`).
- `file/this.cs` says what goes back: all of it, a part, a 304, packed or not. `file/part/this.cs` is the bytes, 64 KB at a time.
- `answer/this.cs` is still the one place a head and bytes go through. A static route and `write out file` both use its `Send`.
- `request/this.cs`: `IsNamed` says whether an event names the address, and only then is an app made. The time stands still while a file is sent.
- `module/route/type/address/segment/`: `*` (`glob`) and `**` (`folder`) are segments. A route's address and an event's pattern have one reader.

**What stage 2 left, done first:** a pattern with `%id%` in it covers what its route does (F16); values are escaped in every xml template (F17); a rendered svg is its characters, sent or saved (F18); `action.IsParallel` answers for `webserver.start` and `event/call`.

**What to know before going on:**

- `before request` with no address runs nothing for a file. `before request to /**` runs for every one.
- A file a goal writes out has no tag and gives no 304, and a part only when it is the first thing written.
- `.ico`, `.mjs`, `.wasm` and `.vtt` go as `application/octet-stream`: formats are locked (backlog).
- A pipe or a device can't be told from a file; one is never opened, and goes out as empty.

**The gate:** `./dev.sh full` on `a9db37463` (what follows it is only reports).

| Suite | Total | Red |
|---|---|---|
| Modules | 8314 | 1: `ATeachingFileThatCantBeRead_FailsTheRender_AnAbsentOneIsNil` (red in the baseline too) |
| Types, Wire, Data, Generator, Runtime | 1452, 721, 987, 207, 1691 | 0 |
| plang --test | 640 | 0 (632 pass, 1 skipped, 7 stale: stage 4's, not built yet) |

`AListOfAddresses_TakesOneFromAVariable` is green.

**What's left:**

- The builder builds the seven plang tests of stage 4 (`builder-handoff.md`).
- Nothing is run on Windows or on a disk that ignores case.
- F14 waits for stage 6, F15 for Ingi. This isn't merged into runtime2.
