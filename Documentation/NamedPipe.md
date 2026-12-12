# Named pipe: call a running app on the same machine

A running plang app can take calls from other plang apps and from programs such as a bash script on the same machine,
over a named pipe (also called a local socket). A call costs a few milliseconds, against about a second for starting
`plang <Goal>`, and the goal runs in the app that is already running: its `%!app.x%` variables, its open browser and its
database are there between calls.

As in [iroh](Iroh.md), a call is signed with the caller's identity, and the listening app decides who may run what.

## Listen

```plang
Start
- start listening on named pipe "/ra.in", on incoming call Allow

Allow
- select name from tools where name = %request.goal%, write to %tool%
- if %tool% is empty then
    - throw error "%request.goal% may not be called", 403

Add
- set %sum% = %a% + %b%
- return %sum%
```

`named pipe` and `local socket` mean the same. Listening keeps the app running. `on incoming` is required: the goal gets
`%Identity%` (who signed the call) and `%request%` (`%request.goal%` and `%request.parameters%`) and declines by throwing an error; otherwise the
goal runs with the parameters and `%Identity%`. Calls run at the same time.

A caller sets only variables of the call, never a setting or a system variable: a parameter named `Settings.…` or `!…` is
not set (it is still in `%request.parameters%`). A call that sends the same name twice, e.g. `seq` and `SEQ`, is declined.
The same holds for calls over iroh and from an app started with `start process`.

A call must be signed. An unsigned call is declined (401), and so is a signed one that was made for another pipe or that
was sent before (its nonce is used once).

A goal run for a call cannot ask the user for file access (no one is there): a step that needs a path the app has no
access to fails with `FileAccessNotGranted` (403), which the caller gets back. Give the access in the Start goal
(`- give access to "//srv/data"`) before `start listening`.

`without identity` also takes unsigned calls, e.g. from a bash script. Those have no `%Identity%`; a signed call still
has it.

```plang
- start listening on named pipe "/ra.in", without identity, on incoming call Allow
```

`stop listening on named pipe "/ra.in"` stops it.

## Call from another plang app

```plang
- tell named pipe "/ra.in" to Add, a: 2, b: 3, write to %sum%
```

The call is signed with the app's identity and waits for the answer (60 seconds, `timeout 5 seconds` to change it). An
error of the other app comes back with its key and status. When nobody listens the key is `PipeNotListening`.
`without identity` sends it unsigned, which only a pipe listening `without identity` takes.

A pipe outside the app needs access like any other path: `give access to "//srv/other"` or the access question.

## Linux and macOS

The pipe is a file, a path like any other (`/ra.in` is in the app, `//run/myapp/ra.in` on the machine, with the same
access check). It is made with mode 600, so only the user running the app can write to it. A pipe left by an app that
was killed is made again when the app starts; it is removed when the app stops.

A caller writes one line of json to the pipe and reads the answer, one line, from a pipe of its own. It makes that pipe in
the folder `<pipe>.reply` (`/ra.in` answers in `ra.in.reply/`), which the app makes with mode 700. The app writes only
to a pipe directly in that folder: not to a link, a file, or a path outside it. `reply` is a full path: a relative one
(`./ra.in.reply/4711`) is refused, and the caller gets no answer. When nobody reads the answer within 10 seconds it is
dropped.

A caller that runs as root and calls a pipe that belongs to another user gives its reply pipe to that user (still mode
600), so the app can answer. Another caller cannot give a file away and makes the reply pipe as before. To call an
app of another user without sharing a pipe at all, start it from the caller and use standard input and output
([Process.md](Process.md#two-plang-apps-that-call-each-other-s-goals)).

A signed call (what `tell named pipe` writes); the payload holds the call and the pipe it is for, the signature signs it:

```json
{"signature": "{...}", "payload": "{\"goal\":\"Add\",\"params\":{\"a\":2,\"b\":3},\"to\":\"/srv/app/ra.in\"}", "reply": "/srv/app/ra.in.reply/4711"}
```

An unsigned call, taken only `without identity`:

```json
{"goal": "Add", "params": {"a": 2, "b": 3}, "reply": "/srv/app/ra.in.reply/4711"}
```

The answer is what the goal returns, as json (`5`, `"text"`, `{...}`, or `null` when it returns nothing), or an error:

```json
{"error": "Declined: Secret may not be called", "key": "UserDefinedError", "status": 403}
```

A client in bash for a pipe `without identity`, with no program but `mkfifo` and `rm`:

```bash
#!/bin/bash
# ra <Goal> [json params]
p=/srv/app/ra.in; params=${2:-'{}'}; r=$p.reply/$$.$RANDOM; mkfifo -m 600 "$r"
printf '{"goal":"%s","params":%s,"reply":"%s"}\n' "$1" "$params" "$r" 1<> "$p"
IFS= read -r -t 60 answer <> "$r"; rm -f "$r"
printf '%s\n' "${answer:-{\"error\":\"no answer\"\}}"
[[ -n $answer && $answer != '{"error"'* ]]
```

```bash
ra Add '{"a":2,"b":3}'     # 5
```

Both pipes are opened with `<>`, so neither open waits. With `> "$p"` a call waits forever when the app was killed and
its pipe is still there, because nobody reads it; with `1<> "$p"` it gets `{"error":"no answer"}` after the timeout.

A request that is not json is ignored and gets no answer, so a client reads with a timeout (`read -t`). Keep a request
line under 4 KB: such a line is written whole even when many callers write at once.

## Windows

The pipe is a Windows named pipe, named by what the step says (`"/ra.in"` is the pipe `ra.in`). Only the user running
the app can connect. A caller connects, writes the same json line without `reply`, and reads the answer on the same
connection.
