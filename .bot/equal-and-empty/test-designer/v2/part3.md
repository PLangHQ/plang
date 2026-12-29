# Part 3: which actions can run in a plang test here

By reading the handlers and the C# tests. Nothing here was tried as a plang test.

| Action | Can it run? | With what, or why not |
|---|---|---|
| terminal.start | yes | a script beside the test (inside the app's root, so nothing is asked), or `//usr/bin/sh` after a `give permission` step |
| terminal.open | yes | the same, kept running |
| terminal.send | yes | to a script that reads a line |
| terminal.wait | yes | a script that exits with a code |
| terminal.stop | yes | a script that sleeps |
| timer.start, end, sleep | yes | nothing |
| code.list | yes | nothing: it lists what ships |
| code.load | yes | `TestProvider.dll` (`TestFixtures/TestProvider`), committed beside the test as `TypeProvider.dll` is in `test/app/type/` |
| code.setDefault, remove | yes | the provider that DLL brings (`test-signing`, a signing provider) |
| module.add | needs a fixture | a DLL with an `[Action]` in it; none of `TestFixtures/` has one |
| module.remove | yes | a module that ships, as `ModuleRemoveTests` does |
| http.request, download, upload | needs a server | see below |
| screen.open | yes | a view needs nothing; `to output` starts plang's own display, its socket in the app's `.run`; no window system, no Xvfb |
| screen.close | yes | either |
| screen.draw | yes, on a view | a frame's bytes in a file beside the test; a display refuses it |
| screen.send | yes, on a display | a view refuses it |
| screen.listen | no | it reads the plang process's own standard input, which a test can't write |
| window.open, navigate, call, post, screenshot, reload, close | no | they need a browser on a display, and there is no `/usr/lib/chromium/chromium` |
| browser.start, send, stop | no | the same program: `os/system/browser/*.goal` names that path |

A Chromium is in this container (`/usr/local/pw-browsers`), but not at the path the goals name. A link there would let the headless browser run; that changes the container, so it isn't done.

The C# tests of browser and screen start no Chromium: they read the shipped goals' `.pr`, lower inputs to DevTools requests, and build frames in code.

## What can answer http

Nothing in plang: there is no listener in the runtime, and `http` is only a client. A request asks no permission.

- A server script beside the test (`#!/usr/bin/env python3`), started with `terminal.open` and stopped with `terminal.stop`. It can answer GET, POST and an upload. It stands on python being in the container (it is here; `nc` and `socat` aren't), and the sandbox letting it listen is untried.
- Or the test runner offers one. That is new production code, so it is yours to decide.

## The two files in `test/module/http`

- `downloadfile/DownloadFile.test.goal2`: asks `httpbin.org`. It needs the local server, an `assert` that the file is there with its bytes (its `if` only writes out), the `.test.goal` name, and a build.
- `postbodypin/PostBodyPin.goal`: not a test, on purpose. It is built and never run, and `HttpBuildPinTests` reads its `.pr`. It needs nothing; it stays.
