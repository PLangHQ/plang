# allow-list: coder

**Version:** v1. The plan is `../architect/plan/start.md`, its decisions 1 to 10 in `../architect/summary.md`.

## What this is

A step that calls a goal by a name in a variable says which goals it may call. Without it, any service whose answer a step reads can name one of our goals and have it run.

```plang
- call %answer.goal%, allow ShowPrice, ShowStock
- call %answer.goal%, allow /shop/*
```

## What was done

- **`goal.call` has `Allow`** (`PLang/app/module/goal/call.cs`), a `list<text>`: names, as the step wrote them. Not `list<goal>`: a list of goals makes each row a goal as it is written, so the `.pr` would hold "Goal 'X' not found" errors in place of the names.
- **The pick is on the action** (`PLang/app/goal/step/action/this.Callee.cs`, `Pick`): the name is read once, as a text or a goal, and looked for among the listed goals only. For `%!app.goal[%name%]%` the key is the name, so no other goal is looked up there either.
- **A plain `call X`** goes the way it did, after two checks in memory.
- **An event's call** (`PLang/app/event/call/this.cs`) found its goal itself, before `goal.call` ran. It asks the same `Pick`, from the app and the goal where it was bound.
- **`Unlisted`** says why a call has no list it can be held to: at run it stops the step, after a build it's a warning, and `goal.Unreached` is silent about a file while there is one. It took the place of `IsDynamic`.
- **A folder** is the goal pattern that was there; `Each` gives the goals it names: the app's own public ones.

| Error | When |
|---|---|
| `AllowMissing` | the goal's name isn't written out, and there's no list |
| `AllowNotWritten` | the list holds a variable |
| `ParentGoalNotWritten` | a parent's goal picked by a variable: a list can't name it |
| `GoalNotAllowed` | the name isn't on the list |

## Code example

```csharp
var name = __action != null && Name.Peek() is not global::app.goal.@this
    && (Allow is { IsInitialized: true } || Name.HasVariable)
    ? await __action.Pick(Context, Context.App.goal.list, __action.Step?.Goal) : Name;
```

## What's left

- The builder's teaching for `allow`, a list for `test/module/goal/dynamic` and `ASentGoal_IsNotRun`, and the plang tests in `test/plan/allow-list/`.
- The full gate: only the tests around the change have been run.

## Found, not changed

- `set %g% = "Target" as goal` answers `GoalNotFound` for a goal that is there: a type's `Create` never asks the goal to be selected by its name.
- `%!app.goal["/start#show"]%` (a private goal's address) as a call's name would be warned as not found after a build, since the warning looks for it as a call's name (read from the code, not run).

## After the tester's full run (decision 16)

- `%container.goal["Question"]%`, a goal of a plang this app started, runs with no list when its name is written in the step. The goal answers whether it is another plang's (`goal.IsRemote`, true on `app/parent/goal`), so json of the same shape still stops with `AllowMissing`. By a variable it stops with `ParentGoalNotWritten`; with a list it is held to the list. The build doesn't warn about a written key.
- `goal.pattern` holds no context: `Each(context)` is handed the context of the app the goal was found in, which the found `Data` carries.
- Code: `PLang/app/goal/step/action/this.Callee.cs` (`Keyed`, `Pick`, `Unlisted`), `goal/this.Callee.cs`, `goal/pattern/this.cs`, `parent/goal/this.cs`.
