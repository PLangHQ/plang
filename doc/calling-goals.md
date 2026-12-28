# Calling goals

For someone writing a program. The question this page answers: how do I run another goal, give it values and get one back?

## Call

```plang
Start
- call Greet

Greet
- write out "Greet ran"
```

## Call a goal by a name in a variable

A step that calls a goal by a name in a variable says which goals it may call:

```plang
- call %answer.goal%, allow ShowPrice, ShowStock
- call %answer.goal%, allow /shop/*
```

Without the list the step stops, whatever the variable holds. The name may come from anywhere (a service's answer, a file, a user), and the list is what keeps it from running a goal you did not mean to offer.

So a step written `- call %name%` stops with `AllowMissing` until you add what it may call and build again:

```plang
/ stops
- call %name%

/ runs
- call %name%, allow ShowPrice, ShowStock
```

- The same holds wherever a goal is called: in a loop (`foreach %names%, call %item%, allow …`), in an event, under `on error` and in `on stream` or `on progress`.
- A goal written out, `call ShowPrice`, needs no list. A step that has a list is held to it, whether the name comes from a variable or not.
- The list is written in the step. A variable in it stops the step (`AllowNotWritten`), since whoever fills the variable would choose what may run.
- The name picks from the list and no other goal is looked for, so whoever sends it needs to know nothing of your folders.
- A folder lists the app's own public goals in it, also one added later: `/shop/*` is that folder, `/shop/**` the folders under it too. Without the leading `/` it is read from the calling goal's folder. A private goal and plang's own goals are in no folder.
- A goal of the app that started this one is always written by its name (`%!app.parent.goal["Claude"]%`); picked by a variable it stops (`ParentGoalNotWritten`).
- So is a goal of a plang program this app has started: `call goal Question in %container%` needs no `allow`, since the goal runs in that program. With the name in a variable it stops the same way (`ParentGoalNotWritten`).

| The step stops with | Because | Write |
|---|---|---|
| `AllowMissing` | the name is in a variable and there is no list | `allow` and the goals' names, or a folder of them |
| `AllowNotWritten` | the list holds a variable | the names themselves |
| `ParentGoalNotWritten` | a goal of the parent, or of a program this app started, is picked by a variable | the goal's name in the step |
| `GoalNotAllowed` | the variable holds a name that isn't on the list | add the goal to the list, if it should run |

The build warns about a call with no list, or with a variable in its list, so you find them without running the program.

## Give it values

```plang
- call Visit city="Reykjavik", unit="metric"
```

Each `name=value` is a variable in the called goal. It ends with the call. See [variables](variables.md#where-a-variable-lives).

## Get a value back

```plang
- call Double n=21, write to %answer%
- write out %answer%

Double
- set %result% = %n% * 2
```

Output: `42`. A goal answers with `return`:

```plang
Early
- if %done% is true, return "early"
- return "late"
```

`call Early done=true, write to %answer%` leaves `early` in `%answer%`.

## Wait or not

A plain call waits for the goal to end. A call with `Parallel=true` answers a task at once and the next step runs while the goal is still going. `task.wait(Task=%task%)` waits for it. Both are tests that pass: `test/module/goal/call/PlainCallWaits.test.goal`, `ParallelAnswersATask.test.goal`. They use the action form (`goal.call(Name="Slow", Parallel=true)`); the words that make the builder pick it were not tried.

## A call to a goal that isn't there

The build warns about it, and goes on, since a goal may be made while the app runs. The warning is keyed `GoalNotFound`:

```
'Start' in /Start.goal step 0 calls SendMial: goal 'SendMial' was not found in /: a name without a leading '/' is the calling goal's folder's; '/SendMial' is the app root's
```

What a variable will hold isn't known at build, so a call by a variable is checked against its list: the build warns about a listed name that no goal has, and the run fails when it reaches a name that isn't there.

## A call that builds wrong

A step can build and still mean the wrong thing. In one build, `call Early done=true, write to %got%` was saved with the goal name `Early done=true`, and the run stopped:

```
GoalNotFound (404): Goal 'Early done=true' not found.
  at /Start.goal:14
```

A call built to the wrong goal can also show as a loop. In a test file, `call Add a=2, b=3, write to %sum%` once built with the name of the test's own goal, and the run stopped with `Error: Call stack overflow: exceeded 1500 frames`. A sibling test with the same step text built correctly.

Changing the step's variable name and building again fixed it; the rebuild printed `Properties rejected — retrying` and saved a right step. Look at the step in `.build/start.pr` when a run does not do what the words say. See [how a step becomes an action](how-a-step-becomes-an-action.md).

For the action itself: `os/system/modules/goal/call.description.md`.
