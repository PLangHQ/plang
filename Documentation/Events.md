# Events in Plang

Events in Plang provide a powerful mechanism to handle various application lifecycle stages, error handling, and conditional execution. This documentation will guide you through setting up and using events in your Plang applications.

## Setting Up Events

To bind events in your application, create a folder named `events` and a file called `Events.goal`. This file will contain the event definitions for your application.

### Application Lifecycle Events

You can define events that trigger at specific points in the application's lifecycle. Here's how you can set up events to trigger before the application starts and ends:

```plang
Events
- before app starts, call AppStarting
- before app ends, call AppEnding
```

In this example, the `AppStarting` event is called before the application starts, and the `AppEnding` event is called before the application ends.

### Events with Goals and Steps

Events can also be associated with specific goals and steps within your application. For example:

```plang
Events
- before each goal in 'api/*', call AuthenticateUser
- after each goal, call Analyze.LogInfoAboutGoal
```

This setup ensures that the `AuthenticateUser` event is called before each goal in the 'api/*' path, and the `Analyze.LogInfoAboutGoal` event is called after each goal.

The path is a regular expression on the path of the goal file, so a binding can leave a folder out:

```plang
Events
- after each goal in "^/(?!events/).*", call LogGoal
```

A goal that an event calls gets no goal events of its own: `LogGoal` above is not logged, and a gate bound to its own folder
does not run before itself. In the goal the event calls, `%!Event.SourceGoal%` is the goal the event is for (`.GoalName`,
`.RelativeGoalPath`, `.IsSystem`).

`after each goal` runs after the first goal of each file (the public goals). Add `include private goals` to also run it after the
other goals in a file, which is every goal a page calls. Recording the goals that are slow: [Finding slow goals](./patterns/SlowGoals.md).

### Error Handling Events

Error handling is crucial in any application. Plang allows you to define events that trigger on errors:

```plang
Events
- on error in step, call LoggerStepError
- on error on goal, call LoggerGoalError
```

These events will call `LoggerStepError` when an error occurs in a step and `LoggerGoalError` when an error occurs in a goal. For more details on handling errors, refer to [Error Handling Documentation](./modules/handlers/ErrorHandler.md).

Like other events they cover the public goals: an error in another goal of a file goes up to the goal that called it, and
the event runs there. When no goal is waiting (a goal called with `dont wait`, a scheduled job, a goal run for a call
from iroh, a named pipe or stdio), the event also covers the first goal of that run, public or not (since 0.1.19.203).
The `on incoming` goal is not included: an error in it declines the call. Add `include private goals` to cover every
goal.

## Builder Events

To bind events to the Plang builder, create a file named `BuilderEvents.goal`:

```plang
BuilderEvents
- before each step, call AnalyzeCode
- after each step, call AnalyzeCode
```

This configuration will call the `AnalyzeCode` event before and after each step during the build process.

## Several event files

Besides `events/Events.goal` and `events/BuilderEvents.goal`, every `.goal` file in the folders `events/Events/` and
`events/BuilderEvents/` binds events the same way (since 0.1.19.188). Something can then be added without editing the file
that is there:

```
events/BuilderEvents.goal          builder events
events/BuilderEvents/Vault.goal    more builder events
events/Events/Audit.goal           more runtime events
```

```plang
Vault
- on step error, key: "MissingSetting", call /events/Builder/ReadKey
```

The file `<name>.goal` is read first, then the folder's files in name order. Sub folders are not read, so the goals an event
calls can live in e.g. `events/Builder/`.

The same holds in the runtime's `system/events/`, which applies to every app. An addition can be copied in already built:
the `.goal` files to `system/events/...` and their folders from `.build/events/...` to `system/.build/events/...`. Nothing
in `system` needs to be built again. A system binding that apps' steps should trigger says `include os`.

## System folders: the app, its parents, the runtime

Since 0.1.19.271. Goals and events under `system/` come in layers:

1. the app's own `system/` folder
2. the `system/` folder of the app that started it, then of the one that started that one
3. the `system/` folder of the runtime, next to `plang.dll`

A system goal is taken from the first layer that has it: `system/events/AskSystem.goal` in an app replaces the
runtime's, for the app and for the apps it starts. They are built where they lie, with the app (`plang build`), into
`.build/system/`.

The events of `system/events/Events.goal` (and `system/events/Events/`, and the builder's) of all layers apply
together. The same event in two layers, meaning the same time, target and conditions (`before step`,
`on step error key "X"`, ...), whatever goal it calls, is taken from the nearer layer only. On an error the app's
events come first. `events/` of the app works as before and replaces nothing.

An app gets its parents' folders when the parent starts it, with `run app` or as a process (the environment variable
`PLANG_PARENT_SYSTEM`). An app started by itself has its own folder and the runtime's. A goal from a parent's folder
runs as part of the started app, on its files and settings, without the rights of a runtime goal. The app's steps get no
access to the parent's folder, so a parent's system goal cannot use files that lie beside it (e.g. `run X.cs`).

A missing setting that cannot be asked for goes to the step's `on error` and the events, so one event can fetch any key:

```plang
Events
- on step error, key: "MissingSetting", call /system/events/FetchKey
```

```plang
FetchKey
- ...get the value named %!error.Properties.SettingName%, write to %value%
- set %Settings.%!error.Properties.SettingName%% = %value%
- retry step
```

## After each llm call

Since 0.1.19.267. An event can run after every call an llm answered, to keep count of what it cost:

```plang
Events
- after each llm call, call /events/Costs/Keep
```

In `Events.goal` it covers the running app (`[llm]` steps and `run agent`, one event per round). In
`BuilderEvents.goal` it covers `plang build`: the builder's own calls, retries and the decider. To cover every app on a
machine, put both bindings in the runtime's `system/events/` (see above).

The event's goal gets `%llmUsage%`:

| property | what |
|---|---|
| `Module` | who asked: `llm`, `build` or `decider` |
| `Model` | the model asked |
| `InputTokens` | tokens sent, the cached ones included |
| `CachedTokens` | the part of them the service read from its cache |
| `OutputTokens` | tokens answered |
| `Cost` | USD, empty when the service does not tell the price |
| `App` | the folder of the app that made the call, or that is being built |

The plang llm service (llm.plang.io) tells the price but not the tokens; OpenAI, the other services and the decider tell
the tokens but not the price. An answer read from the llm cache is no call, and neither is a request that got no answer.
An llm call made by the event's own goals does not run the event again. An error in the event is logged and the call
goes on.

`%llmUsage%` is also set after an `[llm]` step, and during `run agent` with the run's totals so far.

## Conditional Events

You can define events to run only when a specific parameter is provided at the startup of the app:

```plang
Events
- before each step, call SendDebug, only when start parameter is '--debug'
```

This event will only be bound if you start the app with the `--debug` parameter:

```bash
plang --debug
```

You can define your own parameters to control event execution.

## Available Variables

Within events, you can access information about the goal, step, and event using the following variables:
- `%!goal%`
- `%!step%`
- `%!event%`

## External Events

External events installed from an outside source should be placed in the `events/external/{appName}/` folder. For example, `events/external/plang/` is created when you build or run a debugger.

## Bind Events to Variables

In any goal file, you can bind events to variable actions such as creation, update, or deletion:

```plang
- when %name% is created, call VariableNameIsCreated
- when %email% is changed, call VariableEmailIsChanged
- when %zip% is changed or created, call VariableZipIsChanged
- when %name% is deleted, call VariableNameIsDeleted
```

## Types of Events in Plang

- **Before and After Events**: Trigger actions before or after a specific goal or step.
- **Error Events**: Trigger actions when an error occurs in a step or goal.
- **Conditional Events**: Execute actions under specific conditions, like in debug mode.
- **Build Events**: Events related to the build process.
- **Variable Events**: Bind events to variable actions such as creation, update, or deletion.

## Source Code

The source code for events in Plang can be found in the [Plang GitHub repository](https://github.com/PLangHQ/plang/tree/main/PLang/Events). Key files include:
- `EventBuilder.cs`: Contains the code for building event files.
- `EventRuntime.cs`: Contains the code for the runtime.
- `EventBinding`: Objects used in the builder and runtime.

This documentation should provide a comprehensive understanding of how to use events in Plang, enabling you to effectively manage application lifecycle, error handling, and more.