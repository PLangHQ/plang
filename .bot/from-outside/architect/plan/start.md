# from-outside

What somebody else sends can neither pick a goal of ours nor point at a file of ours.

**Status: waits** (2026-12-28). Ingi isn't sold on part 2 ("I'm not sold on this yet"): what may come in from another plang app is talked through together with the service actor. Part 1, the list on `call`, is a branch of its own and the next one: `.bot/allow-list/architect/plan/start.md`, which holds what counts for it. The log is `../summary.md`.

**Cut out of the first plan:** a value that is saved or sent and comes back as another one, or as nothing. That is `kept-values`, a branch of its own right after this one (`.bot/kept-values/architect/plan/start.md`).

## Why

```plang
- get https://friend.com/next, write to %answer%
- call %answer.goal%
```

There are two things the friend can put in `goal`, and both are open today:

- **A name.** The text `DeleteDatabase` finds our own goal of that name and runs it, as the user.
- **A goal with its own steps.** In plang's own format an answer says what each value is, so a goal arrives as a goal, and `call` runs the friend's steps with this app's rights.

And there is a third, where no code of the friend's runs at all:

```plang
- write out %answer.invoice%
```

`invoice` is sent as a `file` holding only a path, `private.txt`. It's our own step that opens it, so it's **our** `private.txt` that is read, and sent on by the next step. A signature doesn't help: it says who wrote the message, and any app's is taken.

## What the developer sees

**A goal called by a name in a variable is one the step lists:**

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
| a goal with its own steps | the step stops, naming goal. It opens with the service actor, in a branch of its own |

`call ShowPrice` and `call goal Claude in %!app.parent%` need no list: the step's own words name the goal.

**What another app sends comes in with its type, when the type has said it may:**

| Sent | In this app |
|---|---|
| a number, a date, an image, a list, a dict | what was sent, as today |
| a `path` or a `url` | a text with the address. Nothing is read until a step says so |
| a `goal`, `file`, `directory`, `variable`, `setting` or any other type | the step that uses it stops: "a goal can't come from another app" |
| a list or a dict with one of those in it | the rest works; only the one that may not come in stops, when it's used |

The same goes for a `.plang` file, the app's own too: it's the same format, and nobody has to ask where the file came from. plang's own store, a `.pr` and the app's own snapshot keep every type.

`read https://friend.com/x.pr` is a goal by the ending of the address or by the content type it's sent with. It's refused, as an http answer is since `schema`.

## Part 1: the list on `call`

- **`goal.call` gets `Allow`,** the goals the step may call. `Name` is the only option in plang that takes a goal (`module/goal/call.cs`); an error's `call`, an event's, a stream's and an llm's tools each hold a `goal.call`, so they get the list with it.
- **Each name on the list is found as `Name` is,** from the goal the step sits in. A name that finds no goal is said at build as a call's is today (`goal.Missed`). The goals on the list count as called, so `goal.Unreached` no longer has to give up on a file with such a call in it.
- **When a list is needed:** when what names the goal isn't written out in the step. `%goalName%`, `%!data%` and `%!app.goal[%name%]%` need one. `%!app.parent.goal["Claude"]%` doesn't.
- **A folder** is a name with a wildcard, which already stands for the goals it matches (`goal/pattern/this.cs`; an event's `each goal in api/*` is one). Nothing new is made for it.
- **The name picks from the list,** as an llm picks one of its tools: `ShowPrice` finds the listed goal of that name, or the one in a listed folder, and no other goal is looked at. So whoever sends the name needs to know nothing of our folders, and can't learn which goals we have. A full address (`/shop/ShowPrice`) works when that goal is on the list. A name two of them have is the first one listed.
- **A goal instead of a name** has to be one of those on the list itself. So a goal the friend sent under a listed name isn't the listed one, and neither is one read from a file.
- **The name is read once.** What is found on the list is what runs: `%names.random%` is another one at each read, so a second read could run what was never looked for.
- **The list is written in the step.** A variable in it (`allow %answer.names%`, `/%folder%/*`) would let the sender write it, and is refused at build.
- **Written out or not is asked of the name's own parts,** its hops and its variables, never of its text. `Show%suffix%`, `goal[%name%]` and `%answer.app%` all hold a variable, and need the list.
- **When:** at run. The builder can't know whether the variable will hold a name or a goal.
- **Teaching:** `allow`, `only`, `one of`, and the same in Icelandic, all mean the list. The builder measures it, 20 of each.

`test/module/goal/dynamic` calls `%goalName%` with no list. It gets one, and a twin without one that stops.

## Part 2: a type says that it may come in

**Each type says it itself,** by `[In]` on its class, beside its name:

```csharp
[PlangType("number"), In]
```

| Has the mark | |
|---|---|
| values | text, number, bool, date, datetime, time, duration, guid, hash, size, status, tag, culture, code |
| bytes | binary, base64, image |
| hold others, each one asked for itself | list, dict, item, table |
| other | null, sensitive, identity, error |
| come in as a text | path, url, type |

New against the first plan: `table` (csv is read as one), `code` (the source of an html, css or js file, a text with its language that nothing runs, `type/code/this.cs`) and `type`, which comes in as its name. An `identity` that is sent is a claim, never a proof: who sent something is what its signature says.

**The type answers, for all it's made of.** A `list` of kind `goal` makes goals of its rows, a `binary` of kind `pr` is read as a goal, and a schema's field can be a file, though `list`, `binary` and `dict` have the mark. So the type is asked one thing, what a value of it comes in as: itself, `text` for a path and a url, or nothing. It asks its element, its kind and its schema's fields the same.

**It's asked where a slice written for others is first opened** (`type/item/wire/this.cs`, which holds the view it was written for), and nowhere else. The first plan had it in `View.Reader`, but the program's own values are read there in the same view, and would be refused.

- **Lazy:** nothing walks an answer when it arrives. The signature is checked over the bytes as they came, before any type is asked.
- **No way around it** (by reading). Every row is captured as such a slice (`type.Read`), except a type that is read at once (`variable`, `error`, `snapshot`: `IsEager`) and a row marked a template, which is held without its view. From outside, a type that is read at once and may not come in is captured as a slice too, and the template mark counts for nothing: such a row holds no variables today either (`source`, "anything else: none"). So there is still one place. A slice also opens by more than one way (its kind's `Parse`, its reader, a nested type's), and the question comes before all of them.
- **A record's own members** (`error`, `identity`) are read as what their class says, which no sender picks. Whoever puts the mark on a class answers for them.
- **Passed on unopened,** a slice goes on as it came, with nothing of this app in it.
- **A snapshot can always be taken,** also with such an answer in a variable, or a program that fails couldn't save its run. The snapshot is written in its own view, so it opens the slice, which is when it's asked; what may not come in is kept as its refusal, and is refused after a resume as before it. The store reads every type back, so there it stops the save.

**An address that is a `.pr`:** an http answer asks its format whether it's one plang keeps things in (`module/http/code/Default.cs`, `Refused`). A `url` asks the same (`type/item/url/this.cs`, `Format`).

**A snapshot from somebody else isn't opened,** by the check `resume` makes. Its slices are written in the snapshot's own view, which holds every type, so the rule wouldn't reach them. The app's own works as today.

## What the locked core gets

| | Ingi |
|---|---|
| `[In]` can stand on a class (`View.cs`). It exists, says it is for what arrives, and nothing uses it | yes, 2026-12-26: each type says it itself |
| **NEW**, one internal member on `type`, `In`: what a value of this type comes in as | **to ask** |

`Allow` is an option on a module's action, no part of the core.

## Not here

- **Running a sent goal:** the service actor, a branch of its own, worked the heavier way (backlog, "service-actor").
- **A file saved or sent under the type `file`:** `kept-values`. Until then a `.plang` file with one in it gives an error when it's read, where today it gives nothing.
- **What a step itself takes from the sender:** `read %answer.name%`, `as %answer.type%`, `run app '/shop', goal=%answer.goal%`. There the developer hands the choice over in the step, as `call` did. The last one is the same danger as `call`'s and goes to the backlog. The docs say it in a line.
- **A `.pr` that a program reads by itself** (`read file 'x.pr'`): read as today. Calling it needs the list, and it isn't on it.

## Which patterns

| Pattern | Where |
|---|---|
| The value answers | the type says what it comes in as; no list of types somewhere else |
| One door | the slice, where it's opened; `goal.call`, the one place a goal is called |
| The first asker loads it | a row is asked when it's opened |
| One question, one answer | `In` for a type, its element, its kind and its fields; the format's own question for http and url |

## Tests

**plang, in words, in `test/plan/from-outside/`:**

| # | What | Expected |
|---|---|---|
| 1 | `call %name%, allow A, B` with `A`, then with `B` | each runs |
| 2 | the same with `C`, a goal of ours | the step stops and names `C`; `C` didn't run |
| 3 | `call %name%` with no list | the step stops, and the error shows `allow` |
| 4 | `call A` | runs with no list |
| 5 | `foreach %names%, call %item%, allow A, B` | each runs; one not on the list stops the loop |
| 5a | `call %name%, allow /shop/*` with the name of a goal in `shop`, then of one of ours outside it | runs; the step stops |
| 6 | a dict with a file in it, saved to a `.plang` file and read back: its number, then its file | the number; the file's step stops, naming file |
| 7 | the same with a goal, `call %back.next%, allow A` | stops, none of its steps ran |
| 8 | a url saved to a `.plang` file and read back | a text with the address |

**C#:**

| # | What | Expected |
|---|---|---|
| 9 | a name on the list that finds no goal; a private goal reached only through a list | said at build; counted as reached |
| 10 | `%!app.goal[%name%]%`, `%!data%`, `Show%suffix%`, `%!app.parent.goal[%name%]%`, and a goal made by `as goal` | need the list |
| 10a | a variable in the list | refused at build |
| 10b | `call %names.random%, allow A` over `[A, C]`, 20 times | `C` never runs |
| 11 | `%!app.parent.goal["X"]%` | needs none |
| 12 | a sent goal with a listed name | stops |
| 12a | a goal in a folder under the listed one, with `*` and with `**`; `../DeleteDatabase`; the address of a goal in the folder; two listed goals of one name | stops, runs; stops; runs; the first |
| 13 | **every type plang has,** sent by another app: as a row's type, as a list's kind, a dict's, a `binary`'s, as a schema's field, in a value's properties, and marked a template | in when it has the mark, else refused. Walked over the app's types, so a new type is in it from its first day |
| 13a | a row of type `file`, sent with a template mark and without | the same answer |
| 13b | a sent identity with a `secret` in it; a sent error whose key is that of a refused permission | no secret in it; a plain error |
| 13c | an action that runs a value of type `code` | none exists: the test goes red when one is made, so `code`'s mark is thought through again |
| 14 | each of file, goal and variable: at the top, in a dict, in a list, three deep | the step that uses it stops; the rest works |
| 15 | the top value refused | our error, never `DataHashMismatch` |
| 16 | a message this app signed, sent back to it, with a file in it | refused as any other |
| 17 | an answer nobody opened: sent on; in a variable when a snapshot is taken, and resumed; saved to the store | goes on as it came; the snapshot and the resume work, and the value is still refused; the save stops, naming the type |
| 18 | `read https://friend.com/x.pr`: with that content type, with none, and with `application/json` | the first two stop; the last is a dict |
| 19 | another app's snapshot opened; the app's own, from a `.plang` file, resumed | refused; goes on, as today |
| 20 | a web page, a css, a csv, a yaml and an xml from an address | as today, and no value in them is of a type without the mark |

Each is red before its part is built, except 4, 11, 20 and the first half of 17, which guard what works.
