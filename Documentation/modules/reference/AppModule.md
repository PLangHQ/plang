# AppModule

Hint: `[app] (ambiguous, matches AppModule, WindowAppModule)`  
Type: `PLang.Modules.AppModule.Program`

Start another plang app that is in a folder, e.g. `run app "/app/bot", on input call BotAsks, write to %bot%`. The app runs with that folder as its root and its own .db, and stays alive in the variable: `call goal Status in %bot%` runs its goals (that is the terminal module's CallGoalInProcess), `write "hello" to %bot%` sends it a message, `stop process %bot%` ends it. Not `drain app`, which stops the running process itself (EnvironmentModule).

## Methods

### RunApp

```
RunApp(String appFolder, PLang.Models.GoalToCallInfo onInput = null) : Object
```

Start the app in appFolder and go on while it runs. Return it, so the step writes it to a variable. What the app asks (`ask user`, and access to a file it has not been given) calls the goal in onInput with %question%, and what that goal returns is the answer

- `appFolder` *String* — The folder of the app, e.g. "/app/bot" or "bot"
- `onInput` *PLang.Models.GoalToCallInfo*, default `null` — The goal that answers what the app asks, `on input call X` (see Type information in SupportingObjects)

Examples:

- run app "/app/bot", on input call BotAsks, write to %bot% => appFolder="/app/bot", onInput="BotAsks", ReturnValues = %bot%

