# TerminalModule

Hint: `[terminal]`  
Type: `PLang.Modules.TerminalModule.Program`

Terminal/Console access to run external applications

## Methods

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
Start(String appExecutableName, List<String> parameters = null, String pathToWorkingDirInTerminal = null, String input = null, Dictionary<String, Object> environment = null, PLang.Models.GoalToCallInfo onOutputLine = null, PLang.Models.GoalToCallInfo onErrorLine = null, PLang.Models.GoalToCallInfo onExit = null, Boolean hideTerminal = False, String name = null) : PLang.Modules.TerminalModule.PlangProcess
```

Start a program and go on while it runs, e.g. `start terminal claude -p, write to %bot%`. It returns the process at once: write to its standard input with `write out %text% to %bot%`, end it with `stop process %bot%`, read %bot.output%, %bot.error% and, once it has ended, %bot.exitcode%.
It is stopped when the goal that started it ends, unless the step hands its lines to goals (on output line, on error line, on exit): then it runs beside the app until it is stopped or the app ends.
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

