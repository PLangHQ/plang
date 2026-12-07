# A service running as root that starts an app for a user

A machine service (started by systemd, running as root) that needs to do work as an ordinary user, or talk to an app that runs as
that user, such as a desktop program. The service starts the user's app, calls goals in it, takes calls from it, and runs timed
jobs. Every step here was built and run on 0.1.19.198, with the app running as another user.

## Start the app as the user, and call each other over its standard input and output

`terminal` has no "as user" parameter: the user is part of the command. Use `runuser` (or `sudo -u`). The two apps call each
other's goals over the child's standard input and output, so no file or pipe mode is involved and the user does not matter
([Process](../Process.md)).

The service (root):

```plang
Start
- start terminal "runuser", parameters ["-u", "alice", "--", "/opt/plang/plang"], working dir "//opt/desktop", on incoming call AllowChild, on output line call DeskLine, write to %!app.desk%
- call goal Status in %!app.desk%, timeout 20 seconds, write to %status%
- start scheduler

AllowChild
- if %request.goal% != "Restart" then
    - throw error "Not allowed", 403

Restart
- write out "restart asked: %request.parameters.reason%"
- set %restartAnswer% = "queued"
- return %restartAnswer%

DeskLine
- write out "desk: %line%"
```

The app that runs as the user (`/opt/desktop`):

```plang
Start
- start listening on stdio, on incoming call Allow
- call goal Restart, reason: "update now", write to %answer%, in parent

Allow
- if %request.goal% != "Status" then
    - throw error "Not allowed", 403

Status
- get environment variable "USER", write to %who%
- return %who%
```

- **Write the process to `%!app.desk%`, not `%desk%`.** A step that starts a program and writes it to a plain variable stops
  the program when the goal ends, without an error: the app seems to do nothing. `%!app.x%` lives as long as the app.
- Each side decides what the other may call: `Allow` in the app that runs as the user, `AllowChild` on `start terminal` in
  the service. A call from the other side is declined (403) when the goal throws. The calls are signed, so `%Identity%` in
  those goals is the caller's identity. Update the service and the app together: an app that does not sign is declined (401).
- The app is built and its folder owned by the user (`chown -R alice /opt/desktop`); the service only starts it.
- `//opt/desktop` is the folder on the machine; a path with one `/` is inside the service's own app.
- Requests from the user's app to the service (update now, restart) are calls in `parent`: the service does not have to ask.

## Timed jobs

```plang
- every day at 3am, call goal RunUpdate
- every 1 minute call goal Poll
- start scheduler
```

Cron times are UTC. There is no "when idle" trigger: use an interval and check in the goal.

## A named pipe between the two

When the user's app has to be reached by more than the service, or by apps that did not start it, it listens on a named pipe in a
folder it owns and the service calls it ([Named pipe](../NamedPipe.md)):

```plang
Start
- set %pipeDir% = "//run/desk"
- give access to %pipeDir%
- start listening on named pipe "//run/desk/desk.in", on incoming call Allow
```

```plang
Poll
- set %pipeDir% = "//run/desk"
- give access to %pipeDir%
- tell named pipe "//run/desk/desk.in" to Status, timeout 5 seconds, write to %status%
```

- **`give access` goes in the goal that makes the call.** Granted in `Start`, a goal run by the scheduler still asks
  "is trying to access /run/desk/desk.in" and fails at once, because nobody is at a terminal.
- The pipe is made with mode 600 for the user running the app. The service (root) can write to it and gets the answer; the
  user's app cannot write to a pipe of root, so requests from it to the service go through the standard input and output
  above, or the service reads them with a call such as `Requests` on its timer.

## See also

- [Process](../Process.md), [Named pipe](../NamedPipe.md), [Schedule module](../modules/reference/ScheduleModule.md),
  [Terminal module](../modules/reference/TerminalModule.md)
