# allow-list

A step that calls a goal by a name in a variable says which goals it may call.

**Status:** done, 2026-12-28. The log is `../summary.md`.

**How it's worked:** the lighter way, two hours, one review at the end, with security reading the diff.

## Why

```plang
- get https://friend.com/next, write to %answer%
- call %answer.goal%
```

The friend sends the text `DeleteDatabase`. That's our own goal, so plang finds it and runs it as the user. Nothing stops it today, and it takes no plang on the other side: any service can send a text.

An llm's tools don't have this: the developer lists the goals, and the llm picks one of them.

## What the developer sees

```plang
- call %answer.goal%, allow ShowPrice, ShowStock
- call %answer.goal%, allow /shop/*
```

The second allows every goal in the folder `shop`, also one that is added there later; `/shop/**` takes the folders under it too. So a folder is for goals that are made to be called from outside.

| `%answer.goal%`, with the first list | |
|---|---|
| `ShowPrice` | runs |
| `DeleteDatabase` | the step stops: `DeleteDatabase` isn't one of the goals it may call |
| any name, and the step has no list | the step stops, and the error says to add `allow` and how |

`call ShowPrice` and `call goal Claude in %!app.parent%` need no list: the step's own words name the goal. Nor does `call goal Question in %container%`, where `%container%` is a plang program this app has started: the goal runs in that program. In both, a goal's name in a variable stops the step.

## How it works

- **`goal.call` gets `Allow`,** the goals the step may call. `Name` is the only option in plang that picks a goal by its name (`module/goal/call.cs`); an error's `call`, an event's, a stream's and an llm's tools each hold a `goal.call`, so they get the list with it.
- **Each name on the list is found as `Name` is,** from the goal the step sits in. A name that finds no goal is said at build as a call's is today (`goal.Missed`). The goals on the list count as called, so `goal.Unreached` no longer has to give up on a file with such a call in it.
- **When a list is needed:** when what names the goal isn't written out in the step. `%goalName%`, `%!data%`, `Show%suffix%` and `%!app.goal[%name%]%` need one. `%!app.parent.goal["Claude"]%` doesn't. It's asked of the name's own parts, its hops and its variables, never of its text.
- **A folder** is a name with a wildcard, which already stands for the goals it matches (`goal/pattern/this.cs`; an event's `each goal in api/*` is one). Nothing new is made for it.
- **The name picks from the list,** as an llm picks one of its tools: `ShowPrice` finds the listed goal of that name, or the one in a listed folder, and no other goal is looked at. So whoever sends the name needs to know nothing of our folders, and can't learn which goals we have. A full address (`/shop/ShowPrice`) works when that goal is on the list. A name two of them have is the first one listed.
- **A goal instead of a name** (`%g%` holds a goal, not a text) has to be one of those on the list itself. So a goal that somebody sent under a listed name isn't the listed one.
- **The name is read once.** What is found on the list is what runs: `%names.random%` is another one at each read, so a second read could run what was never looked for.
- **The list is written in the step.** A variable in it (`allow %answer.names%`, `/%folder%/*`) would let the sender write it. Such a step always stops at run, before the variable in the list is read, and the build warns the developer as it does for a missing list. It's no refusal of the llm's answer either: `Allow=%answer.names%` is the honest answer to what the step says, and an llm asked again would drop it or make a list up.
- **A list is always held to,** also when the name is written out: `call A, allow B` stops. One rule, no special case.
- **A listed name whose goal isn't there** answers `GoalNotFound`, as a call to it does today.
- **The variable is read first.** One that was never set gives its own error (`VariableNotFound`), whether there's a list or not.
- **When:** the name is held to the list at run, since only then is it known. That the list is missing is known at build, since such a step always stops: it's a warning to the developer after the build, where a call to a goal that isn't there is said today (`goal.Missed`). It's never a refusal of the llm's answer: told that a list is missing, the llm would make one up.
- **`goal.Unreached`** is silent about a file only while a list is missing in it, since what that step may call isn't known yet. The missing list is said instead.
- **Teaching:** `allow`, `only`, `one of`, and the same in Icelandic, all mean the list. The builder measures it, 20 of each, and two that must never get a list made up by the llm: `call %name%` with nothing said, and `call %name%, allow %names%`.

The locked core gets nothing.

`test/module/goal/dynamic` calls `%goalName%` with no list. It gets one, and a twin without one that stops.

## Not here

- **What a value sent by another plang app may be** (a goal with its own steps, a file): `from-outside`, talked through together with the service actor.
- **The other places where a name in a variable picks a goal:** `run app '/shop', goal=%answer.goal%`, a page's call and a template's `callGoal`. On the backlog.

## Which patterns

| Pattern | Where |
|---|---|
| One door | `goal.call`, the one action that calls a goal |
| The value answers | a goal and a pattern of goals each say whether the name is theirs |
| One question, one answer | the name picks from the list; there's no search first and a check after it |

## Tests

**plang, in words, in `test/plan/allow-list/`:**

| # | What | Expected |
|---|---|---|
| 1 | `call %name%, allow A, B` with `A`, then with `B` | each runs |
| 2 | the same with `C`, a goal of ours | the step stops and names `C`; `C` didn't run |
| 3 | `call %name%` with no list | the step stops, and the error shows `allow` |
| 4 | `call A` | runs with no list |
| 5 | `foreach %names%, call %item%, allow A, B` | each runs; one not on the list stops the loop |
| 6 | `call %name%, allow /shop/*` with the name of a goal in `shop`, then of one of ours outside it | runs; the step stops |

**C#:**

| # | What | Expected |
|---|---|---|
| 7 | a name on the list that finds no goal; a private goal reached only through a list | said at build; counted as reached |
| 8 | `%!app.goal[%name%]%`, `%!data%`, `Show%suffix%`, `%!app.parent.goal[%name%]%`, and a goal made by `as goal` | need the list |
| 9 | `%!app.parent.goal["X"]%` | needs none |
| 10 | a variable in the list: the whole list, one of its names, a part of a folder | the step's check says nothing, so the llm isn't asked again; a warning after the build that says the list is written in the step; at run the step stops and no goal runs, also when the variable holds a goal's name that would be right |
| 11 | `call %names.random%, allow A` over `[A, C]`, 20 times | `C` never runs |
| 12 | a goal in a folder under the listed one, with `*` and with `**` | stops; runs |
| 13 | `../DeleteDatabase`; the address of a goal in the folder; two listed goals of one name | stops; runs; the first |
| 14 | an error's call, an event's and a stream's, by a name in a variable | need the list, and hold to it |
| 15 | `call A, allow B`; `call A, allow A, B` | stops; runs |
| 16 | a built file with `call %name%` and no list | a warning that says to add `allow`, and none about goals nothing reaches |
| 17 | a listed name whose goal isn't there, sent | `GoalNotFound` |

**Tests that exist and change** (the architect's word for each, 2026-12-28):

| Test | Change |
|---|---|
| `test/module/goal/dynamic` | gets a list (the builder) |
| `SchemaSentTests.S520a` (the goal's), `PlangGoalAnswerTests.S433_TheSameBytes…`, `test/plan/schema/…/ASentGoal_IsNotRun` | get a list with a goal that is there, so they still stop because what was sent is data |
| `OnEventTests`, `call %target%` | gets a list with `Missing` and `Exists`; its keys stay as they are |
| `UnreachedTests.AFileWithADynamicCall_WarnsAboutNothing` | stays, and is named for what holds: it warns about the missing list and about no goal |
| `NeverSetCallTests.E3` | stays |

Each is red before the code, except 4 and 9, which guard what works.
