# Goals, Steps, and Actions

The three things a program is made of. A `.goal` file is one goal with its private sub-goals; a goal holds steps; a step holds the actions the builder wrote for it. How they run is in `execution-flow.md`.

## Goal

`app.goal.@this` (`app/goal/this.cs`).

| Member | What it is |
|---|---|
| `Name` | from the file's goal heading |
| `Comment` | the goal's description: the comment lines above its name |
| `Path` | its `.goal` file, relative; the file's first goal carries it |
| `Pr` | its `.pr` file; `goal.pr.path` |
| `Step` | its steps |
| `Child` | the private goals of the file |
| `Visibility` | `Public` for the file's first goal, `Private` for the others |
| `Hash` | of the source as written, comments included |

A comment line (`/ …`) belongs to the code line right under it. A goal's description goes above its name; a step's comment goes above the step:

```plang
/ Shows the greeting, then logs that it did.
Show
/ the user sees this
- write out "hello"
- log "greeted"
```

Lines written under the goal's name are the first step's comment, not the goal's description.

## Step

`app.goal.step.@this` (`app/goal/step/this.cs`).

| Member | What it is |
|---|---|
| `Index` | its place in the goal's numbering, from 0 |
| `Text` | the step as written |
| `Line` | its line in the file and its indent |
| `Comment` | the comment lines above it |
| `Code` | the chain of actions the builder wrote |
| `Warning` | what the build warned of |
| `Error` | why it has no code; a goal holding one does not start (`build-checks.md`) |

A step has no module or action of its own: each action in `Code` names its own. Error handling, caching and timeouts aren't step settings either: they are clauses in the chain (`architecture.md` "Clauses").

## Action

`app.goal.step.action.@this` (`app/goal/step/action/this.cs`).

| Member | What it is |
|---|---|
| `Module`, `Name` | which action of which module: `file.read` |
| `Property` | what the step set, each a name, a type and a value |
| `Child` | a branch's body, a list of steps |

The actions of a step are a chain. A successful action's result is `%!data%`; `write to %x%` is a `variable.set` of it. The result stays in `%!data%` until the next action succeeds, so the next step's first action can read it too. It is the last data returned to the goal you're in, and an event doesn't influence it:

```plang
- sort [3, 1, 2]
- write out %!data%
```

**Each goal has its own `%!data%`** (`call/goal/this.cs`, `Keeper`). Until its first answer it reads its caller's; its answers stay in its own frame; when it returns, its last answer is the call's answer in the caller. A call that fails leaves the caller's `%!data%` as it was. A goal that something other than a step starts is first handed what it is about, in `%!data%`: an event's (`events.md`), a channel's (`io-channels.md`), a recovery's (what the failed action found, so a retry finds it too), the permission handler's, a tool's and its validator's, a request's chunk and progress, a program's line.

`action.Start(context)` pushes a frame, runs the handler the module registry holds for the action, between its clauses and the actor's events, and sets `%!data%` when it succeeds.
