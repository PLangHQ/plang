# Named pipe: call a running app from bash

A running plang app can take calls from programs on the same machine, such as a bash script, over a named pipe (also
called a local socket). A call costs a few milliseconds, against about a second for starting `plang <Goal>`, and the goal
runs in the app that is already running: its `%!app.x%` variables, its open browser and its database are there between
calls.

## Listen

```plang
Start
- start listening on named pipe "/ra.in", on incoming call Allow

Allow
- select name from tools where name = %goalName%, write to %tool%
- if %tool% is empty then
    - throw error "%goalName% may not be called", 403

Add
- set %sum% = %a% + %b%
- return %sum%
```

`named pipe` and `local socket` mean the same. Listening keeps the app running. `on incoming` is required: the goal gets
`%goalName%` and `%parameters%` and declines by throwing an error; otherwise the goal runs with the parameters. A call
has no `%Identity%`. Calls run at the same time.

`stop listening on named pipe "/ra.in"` stops it.

## Linux and macOS

The pipe is a file, a path like any other (`/ra.in` is in the app, `//run/myapp/ra.in` on the machine, with the same
access check). It is made with mode 600, so only the user running the app can write to it. A pipe left by an app that
was killed is made again when the app starts; it is removed when the app stops.

A caller writes one line of json to the pipe and reads the answer, one line, from a pipe of its own. It makes that pipe in
the folder `<pipe>.reply` (`/ra.in` answers in `ra.in.reply/`), which the app makes with mode 700. The app writes only
to a pipe directly in that folder: not to a link, a file, or a path outside it. When nobody reads the answer within 10
seconds it is dropped.

```json
{"goal": "Add", "params": {"a": 2, "b": 3}, "reply": "/srv/app/ra.in.reply/4711"}
```

The answer is what the goal returns, as json (`5`, `"text"`, `{...}`, or `null` when it returns nothing), or an error:

```json
{"error": "Declined: Secret may not be called", "key": "UserDefinedError", "status": 403}
```

A client in bash, with no program but `mkfifo` and `rm`:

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
