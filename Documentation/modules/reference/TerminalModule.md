# TerminalModule

Hint: `[terminal]`  
Type: `PLang.Modules.TerminalModule.Program`

Terminal/Console access to run external applications on this machine, and to stop them (`stop process %terminal%`). A plang app started with `start terminal plang ...` and the app that started it call each other's goals over standard input and output: `call goal X in %terminal%` (also `in %!app.name%` and `in parent`), and `start listening on stdio, on incoming call Allow` in the app that was started (only a step that says stdio; a `start listening` without it is another module). Not`tell %x% to Goal`, also when it has a parameter such as command: that asks another app, usually on another machine, to run its goal (the iroh module), and runs nothing here

## Methods

### CallGoalInProcess

```
CallGoalInProcess(String goalName, Object process, Dictionary<String, Object> parameters = null, Int32 timeoutInSeconds = 60) : Object
```

Call a goal in another plang app over the standard input and output of the process, and return what the goal returns. Any `call goal X in <variable>` or `call goal X in parent` is this, never the call goal module: the goal X is not in this app. `in %terminal%` is a plang app this app started with `start terminal plang ...`; `in parent` is the app that started this one. The other app takes the call with `start listening on stdio` (a child) or `on incoming call X` on `start terminal` (the parent). Calls run at the same time. Fails with ProcessEnded when the other app has ended and ProcessTimeout when it does not answer in time; the other app's own error comes back with its key and status


Examples:

- call goal Update in %terminal%, version: "2", write to %result% => goalName="Update", process="%terminal%", parameters={"version":"2"}, ReturnValues = %result%
- call goal Status in %!app.desk%, timeout 20 seconds, write to %status% => goalName="Status", process="%!app.desk%", timeoutInSeconds=20, ReturnValues = %status%
- call goal Restart in parent, timeout 10 seconds => goalName="Restart", process="parent", timeoutInSeconds=10

### ListenOnStdio

```
ListenOnStdio(PLang.Models.GoalToCallInfo onIncoming = null, PLang.Models.GoalToCallInfo onMessage = null) : object
```

Take calls and messages from the app that started this one, over standard input and output. onIncoming: its `call goal X in %terminal%` runs goals of this app; the goal in onIncoming is called first with %request% (%request.goal% and %request.parameters%) and declines by throwing an error, otherwise the goal runs with the parameters and the answer is what it returns. onMessage: each line the other app writes with `write ... to %terminal%` calls that goal with %message%. This app can also call goals of the app that started it with `call goal X in parent`. Listening keeps the app running until the app that started it ends. One of onIncoming and onMessage is required

- `onIncoming` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `onMessage` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)

Examples:

- start listening on stdio, on incoming call Allow => onIncoming="Allow"
- start listening on stdio, on message call Told => onMessage="Told"

### Run

```
Run(String appExecutableName, List<String> parameters = null, String pathToWorkingDirInTerminal = null, String input = null, Dictionary<String, Object> environment = null, PLang.Models.GoalToCallInfo onOutputLine = null, PLang.Models.GoalToCallInfo onErrorLine = null, Boolean hideTerminal = False, String parseWith = null) : PLang.Modules.TerminalModule.PlangProcess
```

Run a program, wait until it has ended, and return it, so the step writes it to a %variable%: %t.output% is what it wrote to standard output, %t.error% to standard error, %t.exitcode% its exit code.
The step fails when the exit code is not 0 (or one of the parse template's ok codes); output on standard error with exit code 0 is not a failure.
Arguments are handed to the program as they are; no shell reads them. For a step that starts a program and goes on while it runs (`start terminal ...`) use Start.

- `appExecutableName` *String* — The program to run, e.g. git in `terminal git status`, or a full path such as /usr/bin/ffmpeg
- `parameters` *List<String>*, default `null`
- `pathToWorkingDirInTerminal` *String*, default `null` — The directory the program runs in, stated by the step as e.g. `working dir: "/srv/app"`
- `input` *String*, default `null` — Text written to the program's standard input, which is then closed, e.g. `input %password%`. It is not on the command line, so it is not seen in the list of processes
- `environment` *Dictionary<String, Object>*, default `null`
- `onOutputLine` *PLang.Models.GoalToCallInfo*, default `null` — The goal called for each line on standard output while it runs, `on output line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.output% (see Type information in SupportingObjects)
- `onErrorLine` *PLang.Models.GoalToCallInfo*, default `null` — The goal called for each line on standard error while it runs, `on error line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.error% (see Type information in SupportingObjects)
- `hideTerminal` *Boolean*, default `False` — true when the step says the terminal window should not be shown, e.g. `hide terminal`. false otherwise
- `parseWith` *String*, default `null` — Path to a JSON template file that turns the program's text output into objects, stated by the step as e.g. `parse with "/parsers/df.json"`; %t.output% is then the parsed value. Null when the step does not say parse with

Examples:

- terminal git status, write to %git% => appExecutableName="git", parameters=["status"], ReturnValues = %git%
- terminal /usr/bin/du, parameters: [%dir%] working dir: "/srv", write to %usage% => appExecutableName="/usr/bin/du", parameters=["%dir%"], pathToWorkingDirInTerminal="/srv", ReturnValues = %usage%
- terminal sudo -S apt update, input %password%, environment {"DEBIAN_FRONTEND": "noninteractive"}, write to %apt% => appExecutableName="sudo", parameters=["-S","apt","update"], input="%password%", environment={"DEBIAN_FRONTEND":"noninteractive"}, ReturnValues = %apt%
- terminal df, parameters: ["-P"], parse with "/parsers/df.json", write to %disks% => appExecutableName="df", parameters=["-P"], parseWith="/parsers/df.json", ReturnValues = %disks%

### Start

```
Start(String appExecutableName, List<String> parameters = null, String pathToWorkingDirInTerminal = null, String input = null, Dictionary<String, Object> environment = null, PLang.Models.GoalToCallInfo onOutputLine = null, PLang.Models.GoalToCallInfo onErrorLine = null, PLang.Models.GoalToCallInfo onExit = null, Boolean hideTerminal = False, String name = null, PLang.Models.GoalToCallInfo onIncoming = null) : PLang.Modules.TerminalModule.PlangProcess
```

Start a program and go on while it runs, e.g. `start terminal claude -p, write to %bot%`. It returns the process at once: write to its standard input with `write out %text% to %bot%`, end it with `stop process %bot%`, read %bot.output%, %bot.error% and, once it has ended, %bot.exitcode%.
It is stopped when the goal that started it ends, unless that goal returns it (`return %bot%`): then the goal it is returned to owns it, and so on.
For a step that waits for the program and uses what it wrote (`terminal ...`) use Run.

- `appExecutableName` *String* — The program to run, e.g. claude, or a full path such as /usr/bin/node
- `parameters` *List<String>*, default `null`
- `pathToWorkingDirInTerminal` *String*, default `null` — The directory the program runs in, stated by the step as e.g. `working dir: "/srv/app"`
- `input` *String*, default `null` — Text written to the program's standard input, which is then closed, e.g. `input %data%`. Without it standard input stays open for `write out ... to %t%`
- `environment` *Dictionary<String, Object>*, default `null`
- `onOutputLine` *PLang.Models.GoalToCallInfo*, default `null` — The goal called for each line on standard output, `on output line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.output% (see Type information in SupportingObjects)
- `onErrorLine` *PLang.Models.GoalToCallInfo*, default `null` — The goal called for each line on standard error, `on error line call X`, with %line% and %process%. A line handed to a goal is not kept in %t.error% (see Type information in SupportingObjects)
- `onExit` *PLang.Models.GoalToCallInfo*, default `null` — The goal called when the program has ended, `on exit call X`, with %exitCode% and %process% (see Type information in SupportingObjects)
- `hideTerminal` *Boolean*, default `False` — true when the step says the terminal window should not be shown, e.g. `hide terminal`. false otherwise
- `name` *String*, default `null` — A name for the process, shown in runtime stats; the program name when the step gives none
- `onIncoming` *PLang.Models.GoalToCallInfo*, default `null` — When the program is a plang app that calls goals of this app (`call goal X in parent`): the goal that decides which goals it may call, `on incoming call Allow`. It gets %request% (%request.goal% and %request.parameters%) and throws an error to decline. Without it every call from the program is declined (see Type information in SupportingObjects)

Examples:

- start terminal /bin/cat, write to %cat% => appExecutableName="/bin/cat", ReturnValues = %cat%
- start terminal "claude", parameters ["-p"], on output line call OnLine, on exit call OnExit, write to %bot% => appExecutableName="claude", parameters=["-p"], onOutputLine={Name="OnLine"}, onExit={Name="OnExit"}, ReturnValues = %bot%

### StopProcess

```
StopProcess(Object process) : object
```

End a program started with `start terminal`, e.g. `stop process %bot%`. Its onExit goal is called.


Examples:

- stop process %bot% => process="%bot%"

