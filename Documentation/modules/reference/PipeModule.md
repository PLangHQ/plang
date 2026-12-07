# PipeModule

Hint: `[pipe]`  
Type: `PLang.Modules.PipeModule.Program`

Apps on the same machine call each other's goals over a named pipe (also called a local socket): listen with `start listening on named pipe "/ra.in", on incoming call Allow`, call with `tell named pipe "/ra.in" to Add, a: 1`. Calls are signed with the caller's identity, as in iroh. Only for a step that says named pipe or local socket. Not iroh: iroh is for other machines, and a `start listening, on incoming call Allow` that names no pipe or socket is iroh. Not stdio: `start listening on stdio` is for an app started by another app, the terminal module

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
Listen(String name, PLang.Models.GoalToCallInfo onIncoming = null, Boolean withoutIdentity = False) : String
```

Start listening on a named pipe (a local socket), so apps and programs of the same user on this machine can call goals of this app. A call must be signed with the caller's identity, as in iroh (`tell named pipe ... to X` does that); an unsigned call is declined. withoutIdentity also takes unsigned calls, e.g. from a bash script; those have no %Identity%. The goal in onIncoming is called first with %Identity% and %request% (%request.goal% and %request.parameters%) and declines by throwing an error. When it does not fail the goal runs with the parameters and %Identity%, and the answer is what it returns, as json, or {"error": "...", "key": "...", "status": 403}. On Linux and macOS the pipe is a file made with mode 600; a caller writes one json line to it and reads the answer from a pipe of its own in the folder `<pipe>.reply` (mode 700). A pipe left from an app that stopped is made again, and it is removed when the app stops. On Windows it is a named pipe answered on the same connection. Calls run at the same time, in this running app, so its variables stay between calls. onIncoming is required

- `name` *String*
- `onIncoming` *PLang.Models.GoalToCallInfo*, default `null` — (see Type information in SupportingObjects)
- `withoutIdentity` *Boolean*, default `False`

Examples:

- start listening on named pipe "/ra.in", on incoming call Allow => name="/ra.in", onIncoming=Allow
- start listening on local socket "/ra.in", on incoming call Allow => name="/ra.in", onIncoming=Allow
- start listening on named pipe "/ra.in", without identity, on incoming call Allow => name="/ra.in", withoutIdentity=true, onIncoming=Allow

### Tell

```
Tell(String name, String goalName, Dictionary<String, Object> parameters = null, Boolean withoutIdentity = False, Int32 timeoutInSeconds = 60) : Object
```

Tell an app on this machine that listens on a named pipe (a local socket) to run a goal, and return what the goal returns. The call is signed with this app's identity, so the other app has %Identity%; withoutIdentity sends it unsigned, which only an app listening `without identity` takes. When nobody listens the error key is PipeNotListening; the other app's error comes back with its key and status


Examples:

- tell named pipe "/ra.in" to Add, a: 1, b: 2, write to %sum% => name="/ra.in", goalName="Add", parameters={"a":1,"b":2}
- tell local socket %pipe% to TodoAdd, text: %text%, write to %id% => name=%pipe%, goalName="TodoAdd", parameters={"text":"%text%"}
- tell named pipe "/ra.in" to Count, without identity, timeout 5 seconds, write to %count% => name="/ra.in", goalName="Count", withoutIdentity=true, timeoutInSeconds=5

