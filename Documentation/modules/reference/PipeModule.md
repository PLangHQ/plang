# PipeModule

Hint: `[pipe]`  
Type: `PLang.Modules.PipeModule.Program`

Let programs on the same machine, e.g. a bash script, call goals of this running app over a named pipe (also called a local socket): `start listening on named pipe "/ra.in", on incoming call Allow`. Not iroh: iroh is for other machines

## Methods

### Close

```
Close(String name) : object
```

Stop listening on a named pipe; on Linux and macOS its file is removed. Calls in progress still answer


Examples:

- stop listening on named pipe "/ra.in" => name="/ra.in"

### Listen

```
Listen(String name, PLang.Models.GoalToCallInfo onIncoming = null) : String
```

Start listening on a named pipe (a local socket), so programs of the same user on this machine can call goals of this app. On Linux and macOS the pipe is a file, made with mode 600 (only the user running the app); a pipe left from an app that stopped is made again, and it is removed when the app stops. A caller writes one line, {"goal": "TodoAdd", "params": {"text": "x"}, "reply": "<its own pipe>"}, and reads one line back from its own pipe, which it makes in the folder `<pipe>.reply` (made with mode 700). On Windows the caller connects to the pipe name and reads the answer on the same connection. The goal in onIncoming is called first with %goalName% and %parameters% and declines by throwing an error. When it does not fail the goal runs with the parameters, and the answer is what it returns, as json, or {"error": "...", "key": "...", "status": 403}. A call has no %Identity%. Calls run at the same time, in this running app, so its variables stay between calls. onIncoming is required

- `name` *String*
- `onIncoming` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)

Examples:

- start listening on named pipe "/ra.in", on incoming call Allow => name="/ra.in", onIncoming=Allow
- start listening on local socket "/ra.in", on incoming call Allow => name="/ra.in", onIncoming=Allow
- listen on pipe %pipePath%, on incoming call CheckCall => name=%pipePath%, onIncoming=CheckCall

