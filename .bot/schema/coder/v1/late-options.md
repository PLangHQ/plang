# Options an action reads late, or whose failed read it ignores

Found by reading the code at stage 4 (1885bad67). Only the seven marked **run** were run: each step succeeded, with no error. The rest is from reading alone. All of it was so before stage 4.

Why nobody catches it: `goal/step/action/this.cs` looks at the options' errors only when a C# exception was thrown. `if (await X.Value() is …)` and `await X.ToBooleanAsync()` with no look at `X.Success` go on as if the option wasn't given.

## Ignored

| Action | Option | What happens |
|---|---|---|
| `terminal.start`, `terminal.open` | Clean (**run**) | the program gets plang's whole environment, keys included |
| `terminal.start`, `terminal.open` | WorkingDirectory (**run**) | runs in the app's root |
| `terminal.start`, `terminal.open` | OnOutput, OnError | the goals are never called |
| `variable.set` | Default (**run**) | overwrites the value it should keep |
| `goal.call` | Parameter (**run**), Parallel (**run**) | runs without parameters; in sequence |
| `timer.start` | Name (**run**) | started as "default" |
| `timer.end` | Name | asked with `Peek`, so any variable ends the last timer |
| `on.error` | Ignore (**run**, only with nothing failing), Status, Key, Message, Order, Recovery, RetryCount, RetryOver | the clause is skipped, or its default is used |
| `on.cancel` | Value | cancels with null |
| `llm.query` | Model, Schema, Format, Tool, Temperature, TopP, Cache, OnStream | the call is made and charged without them |
| `llm.decider` | State, Question | a null state is sent; or nothing is asked |
| `output.ask` | Question | waits with no prompt shown |
| `http.upload` / `http.request` | As, OnProgress / OnStream | sent in a guessed form; never called |
| `terminal.stop`, `browser.stop`, `screen.close` | Process, Browser, Screen | says it is done, and nothing is closed |
| `screen.draw`, `screen.send` | Screen, Data | nothing is drawn; an empty line is sent |
| `browser.start`, `screen.open` | Screen, OnMessage, OnFrame / OnInput, OnClose, Title | starts without them |
| `window.call` | Parameter | the page's goal gets `{}` |
| `ui.render` | IsFile, Parameter | a path is rendered as text; values come out blank |
| `loop.foreach` | Parallel | in sequence |
| `build` | Path, Confirmed | the whole app; not confirmed |
| `crypto.verify` | Hash | answers false |
| `file.read` | Type | read with no type |
| `error.throw` | Data, FixSuggestion, Message, Cause | throws, but says less |
| `math.*` | Overflow, Precision, Decimals | not traced |

## Read after something was started

| Action | Option | What is left done |
|---|---|---|
| `terminal.open` | Binary, OutputTo (ignored too) | the program runs, and the step has no handle to it |
| `llm.query` | OnValidateResponse, OnToolCall (ignored too) | charged; an answer nobody validated is returned, and may be cached |
| `output.ask` | Sensitive (ignored too) | the person has answered, and the secret comes back as plain text |
| `http.request` | MaxSSEBufferSize, MaxResponseSize, StreamAs | sent, and its answer is lost |
| `http.upload` | MaxResponseSize | uploaded, and its answer is lost |
| `http.download` | MaxDownloadSize, Hash, Path, OnProgress | asked for, nothing on disk |
| `on.error` | RetryCount, RetryOver, Ignore | read after the action ran; with GoalFirst, after the recovery goal too |
| `on.cache` | Sliding (ignored too) | the action ran; kept with a fixed end |
| `module.add` | Namespace (ignored too) | the dll is loaded, and every action in it added |
| `snapshot.resume` | Parallel (ignored too) | resumed in sequence |
| `loop.foreach`, parallel | Collection | the step has succeeded with a task; the task fails |
| `list.add` | At | a variable that wasn't there is left as an empty list |
