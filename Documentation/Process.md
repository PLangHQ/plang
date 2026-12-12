# Running a program: `terminal` and `start terminal`

A program is one value, the process. `terminal X` runs it and waits until it has ended; `start terminal X` starts it and
goes on while it runs. Either way the step writes the process to a variable:

| | |
|---|---|
| `%t.output%` | What it wrote to standard output, without the line break after the last line (as `$(...)` in a shell). With `parse with`, the parsed value. While it runs, what it has written so far. |
| `%t.error%` | What it wrote to standard error. |
| `%t.exitcode%` | The exit code; empty while it runs. 137 after `stop process`. |

```plang
- terminal git status, write to %git%
- write out %git.output%

- terminal /bin/sh, parameters ["-c", "make"], write to %make%
    on error ignore
- if %make.exitcode% is not 0 then
    - write out "make failed: %make.error%"
```

- **A step that waits fails when the exit code is not 0** (or one of a parse template's `okExitCodes`). The message has
  the last 5 lines of standard error. Output on standard error with exit code 0 is not a failure. The variable is set
  either way, so with `on error ignore` the step after it can read `%t.exitcode%`.
- **Arguments go to the program as they are.** No shell reads them, so a value cannot run as a command. For a pipe or
  `&&`, run a shell on purpose: `terminal /bin/sh, parameters ["-c", "a | b"]`.
- **`input %text%`** is written to standard input, which is then closed, so a program that reads to the end
  (`sha256sum -`, `tar -x`, `sudo -S`) gets it and ends. It is not on the command line, so it is not seen in `ps`.
- **`environment {"LANG": "C"}`** adds environment variables to the app's own; `null` removes one.
- **`working dir: "/srv"`** is the directory it runs in; the goal's folder when the step gives none.

## A program that keeps running

```plang
Chat
- call goal StartBot
- write out %question% to %bot%
- wait 10 seconds
- stop process %bot%

StartBot
- start terminal "claude", parameters ["-p", "--input-format", "stream-json", "--output-format", "stream-json"],
    on output line call OnLine, on error line call OnErrLine, on exit call OnExit,
    write to %bot%
- return %bot%

OnLine
/ %line% is one line of standard output, %process% the process
- append "%line%\n" to file "/bot.log"

OnExit
- write out "bot ended with %exitCode%"
```

- **How long it lives.** As long as its variable: the goal that started it owns it, and it is stopped when that goal
  ends. `return %bot%` hands it to the goal that called, which then owns it, and so on up. A program started with no
  `write to` is stopped when its goal ends too. [VariableLifetime.md](VariableLifetime.md).
- **It cannot go in the cache.** A running program is not data: an out-of-process cache cannot hold it, so it lives in
  the goals that own it.
- While it runs it keeps the app alive (`Process` in "Keeping app alive, reasons"). `drain app` and the end of the app
  stop it.
- **Each line, in order.** OnLine is called once for every line of standard output, one at a time and in the order
  they were written: the next line waits until the goal for the last one has ended. Standard error goes to OnErrLine
  the same way. The goals get `%line%` and `%process%`. A line handed to a goal is not kept in `%t.output%` /
  `%t.error%`. `terminal X` (which waits) takes `on output line` and `on error line` too.
- **OnExit** is called once, after both streams have ended, with `%exitCode%` (-1 when reading the output failed;
  `%process.error%` then says why). It is called when the program ends by itself or by `stop process`, not when plang
  closes it: when the goal that owns it ends, when a new value replaces it in `%!app.name%` (VariableLifetime.md),
  on `drain app`, or when the app ends. Once the app drains or ends (also on a stop signal, which can reach the program
  itself first), no OnExit goal is called and `start terminal` starts nothing.
- **`write out %x% to %bot%`** writes one line to the program's standard input and flushes it. Text is written as it
  is, any other value as one line of json. Writing to a process that has ended is an error. With `input`, standard
  input is written and closed at the start instead.
- **`stop process %bot%`** ends the program and every process it started, then waits (at most 5 s) for OnExit.
- The goals run as the app's own (`%Identity%` is `%MyIdentity%`), not as the request that started the process.
- **A name picked at run time**, since 0.1.19.220: `write to %!app.%name%%` keeps the process under the value of %name%
  (letters, digits, `_` and `-`), and `call goal X in %!app.%name%%` and `stop process %!app.%name%%` reach it. So one
  goal can open any app:

  ```plang
  OpenApp
  - start terminal plang, working dir "app/%name%", write to %!app.%name%%
  - call goal Open in %!app.%name%%, write to %html%
  ```

## Two plang apps that call each other's goals

A plang app started with `start terminal` and the app that started it call each other's goals over the standard input
and output of the child. No file, no pipe mode, so it does not matter which user the child runs as
(`runuser -u pt -- ...`, `setpriv ...`).

```plang
Parent
- start terminal plang, working dir "/desk", on incoming call AllowChild, write to %!app.desk%
- call goal Status in %!app.desk%, version: "2", timeout 10 seconds, write to %status%

AllowChild
- if %request.goal% != "Restart" then
    - throw error "Not allowed", 403

Restart
- write out "restarting"

Child (the app in /desk)
Start
- start listening on stdio, on incoming call Allow
- call goal Restart in parent

Allow
- if %request.goal% != "Status" then
    - throw error "Not allowed", 403

Status
- return "up"
```

- `call goal X in %t%` runs the goal X in the child and returns what it returns, `call goal X in parent` runs it in the
  app that started this one. Parameters are given as in `call goal`; `timeout 10 seconds` changes the 60 seconds.
- The called app decides who may call what: `start listening on stdio, on incoming call Allow` in the child,
  `on incoming call AllowChild` on `start terminal` in the parent. The goal gets `%request%` (`%request.goal%` and
  `%request.parameters%`) and throws an error to decline. A parent that gives no `on incoming` declines every call
  from the child. Every call is signed with the identity of the app that makes it and verified by the app that takes
  it, as in iroh and on a named pipe: the gate and the goal that runs get the caller's identity as `%Identity%`
  (the parent's identity in the child, the child's in the parent). An unsigned or wrongly signed line is declined
  (401) and no goal runs.
- When a goal fails in the child, the parent's error has the child's message and key, and where it happened:
  `%!error.Properties.FailedGoal%`, `FailedFile`, `FailedLine` and `FailedStep`. `%!error.Step%` is the parent's own step.
  A child that calls the parent is not told where the parent failed.
- A goal run for a call cannot ask the user for file access: a step that needs a path the app has no access to fails
  with `FileAccessNotGranted` (403), which the caller gets back. Give the access in the Start goal.
- The goal runs in the app that is running, so its variables stay between calls. Calls run at the same time.
- A call fails with `ProcessEnded` (503) when the other app has ended, `ProcessTimeout` (504) when it does not answer
  in time, and with the other app's own error key and status when its goal fails.
- On the wire a call is one line `0x1E{"signature","payload"}`, the payload being `{"id","goal","parameters"}`, and the answer `0x1E{"id","result"}` or
  `0x1E{"id","error","key","status"}` (0x1E is the record separator character). Every other line is ordinary output
  and input, so `write out` in the child still reaches `%t.output%` or `on output line`.
- Listening on stdio keeps the child running until the parent ends or closes its input. Keep the process in
  `%!app.name%` as for any process that outlives its goal, or it is stopped when the goal that started it ends.

## `run app`: an app that is given its access by the app that started it

Since 0.1.19.228. `run app` starts the app in a folder with that folder as its root and its own `.db`. From 0.1.19.239
it runs inside the process of the app that started it: it loads the `.pr` files of the folder and runs its Start goal, with
no new process to start, so it is ready in a fraction of a second. It has its own variables, settings, database and
access; only what the app that started it answers or gives is shared. A program in the app that hangs or crashes the
process takes the app that started it with it. `%bot.output%`, `call goal X in %bot%`, `write ... to %bot%` and
`stop process %bot%` work as for a program.

```plang
Parent
- run app "bot", on input call BotAsks, write to %!app.bot%
- write "hello" to %!app.bot%
- call goal Status in %!app.bot%, write to %data%

BotAsks
/ everything the app asks lands here: its own questions, and access to a file outside its folder
- ask user %question%, write to %answer%
- return %answer%

The app in the folder bot
Start
- ask user "What is your name?", write to %name%
- start listening on stdio, on message call Told

Told
- write %message% to file "told.txt"

Status
- return "up"
```

- **Its goals.** `call goal X in %!app.bot%` runs any goal of the app, once its Setup and Start have run. No
  `start listening` is needed for that.
- **Messages.** `write ... to %!app.bot%` reaches the app when it has `start listening on stdio, on message call X`;
  X gets `%message%`.
- **Questions.** `ask user` in the app calls the parent's `on input call` goal with `%question%` (and `%app%`), and
  what that goal returns is the answer. Without `on input call` the app's step fails with `CannotAsk`.
- **Access.** The app reaches its own folder. Anything else is asked about, also by `give access to`, and the answer
  holds for as long as the app runs. Grants stored in the app's `.db` count for nothing. Answering "yes" gives that
  path to the app.
- Access is plang's check on files. An app that runs `terminal` or code is not held by it.
- Output (`write out`) is in `%!app.bot.output%`, as for any process, and it is stopped with `stop process`.
- An app whose Setup or Start fails ends.

## Steps built before 0.1.19.164

A step keeps what it was built as, also on a newer runtime, and runs as before: `terminal ..., write to %out%` writes
the output itself to `%out%`, `terminal ..., %line%` puts each line in `%line%`, and `start process` keeps the program
running until it is stopped or the app ends. A step built (or changed) on 0.1.19.164 or later is `terminal` /
`start terminal` as above: `%out%` is the process (write `%out.output%` where the output is used), and a started
program lives as long as its goal, unless returned.
