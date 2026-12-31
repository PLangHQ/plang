# Variables

For someone writing a program. The question this page answers: how do I keep a value, and read a part of it?

## Set and read

`set` keeps a value. `%name%` reads it, in a step or inside a quoted text.

```plang
- set %name% = "Ada"
- set %n% = 3
- write out "Hello %name%"
```

Output: `Hello Ada`.

## A plain `%`

A `%` on its own is just a percent (`"100% sure"`). Where the text would read as a variable, write `\%`:

```plang
- set %like% = "\%apple\%"
- set %name% = "Ada"
- write out "\%%name%\%"
- set %folder% = "C:\\%name%"
```

`%like%` is `%apple%`, seven characters. The second line written out is `%Ada%`. In the last step, `\\` before a `%` is one `\`, so `%folder%` is `C:\Ada`. Elsewhere a `\` means what it always does (`\n` is a new line).

A `%` inside a value never needs a `\`: when `%name%` holds `50%`, it is put in as it is. A file read with its variables filled in follows the same rule for its `\%`.

## A file or a folder in a text

A text shows what `write out` shows. A file is its content, a folder is its path:

```plang
- read 'a.txt', write to %c%
- write out "got: %c%"
- write out "at: %c!path%"
- read folder 'box', write to %dir%
- write out "files are in %dir%"
```

`%c!path%` is the file's path, `/a.txt`. The last line writes `files are in /box`: a path from the app's root starts with `/`.

What follows from it:

- A file name built from a file variable holds the file's content. Write `"%c!path%.bak"`, not `"%c%.bak"`.
- A file that can't be read, or is gone since `read`, stops the step with the file's own error. A url in a text is fetched.
- An image in a text is what `write out` shows for it, such as `[70 bytes]`; its path is `%photo!path%`.
- A folder shows its path wherever it is shown or saved, never its files. `list files in %dir%` gives those. A folder can be given to any option that takes a path: `delete %dir%`, `copy %dir% to 'c'`.

## Lists and dicts

A dict is `{key: value}`. A list is `[a, b]`. They nest.

```plang
- set %person% = {name:"Ada", langs:["en","is"]}
- write out %person.name%
- write out %person.langs[1]%
```

Output: `Ada`, then `is`. A dot reaches a field. `[n]` reaches the item at position `n`, counting from 0.

The index can be a variable, written by its name:

```plang
- set %i% = 0
- write out %person.langs[i]%
```

Output: `en`.

## Arithmetic

```plang
- set %attempts% = %attempts% + 1
```

The builder turns this into two actions, `math.add` then `variable.set`. It may print `Properties rejected — retrying` while it does. That is the builder correcting itself, not a failure.

## Add to a list

```plang
- add "alpha" to list %items%
```

(From `test/module/variable/scoping`, which passes.)

## A variable that was never set

A step that reads a variable that was never set stops with `VariableNotFound`, whatever kind of step it is. `write out %nme%`, `if %nme% is empty`, `run git push %nme%` and `call Save name=%nme%` all stop, so a mistyped name is found where it is written.

The one you will meet most is a flag set only inside an `if` and read after it. When the `if` is false, the flag was never set, and the step that reads it stops. Give it a value to start from:

```plang
- set default %big% = false
- if %n% is greater than 100, set %big% = true
- if %big% is true, write out "big"
```

`set default` writes only when the variable is not there. A variable that is there keeps what it holds, also when it is empty.

When a variable may not be there, ask. `if variable %cc% exists` does not read it:

```plang
- if variable %cc% exists, call AddCopy
```

Set and empty are two different things. A variable set to `empty` is there: `is empty` is true for it and so is `is set`. A variable that was never set is not there: `is set` and `exists` are false, and `is empty` stops.

`is set` and `exists` are two questions:

| The step | Asks about | With a path whose file is not there |
|---|---|---|
| `if %path% is set`, `if variable %path% exists`, `is defined`, `was given` | the variable | true |
| `if %path% exists`, `if %path% is there` | what it holds or points to | false |

For a path, a file, a folder and a url, `exists` asks the disk or the server, and reads nothing: a url is asked without fetching it. For every other value the two answer the same, an empty text, `0` and an empty dict included. Neither stops on a variable that was never set; both are false. `assert` asks them the same way. A path that is refused stops `if %path% exists` with the refusal, while `if 'x.txt' exists` and `if %path%` answer no.

A file name written as a plain text is a text, and it exists as one, whatever is on the disk. Write `as path`, or ask `if there is a file at %output%`, which asks the disk for a text too.

```plang
- if %output% is not set, set %output% = 'result.txt' as path
- if %output% exists, write out "there is a result already"
```

The first keeps a path the caller chose, also when its file is not written yet.

Three kinds of step name a variable without reading it, so they never stop on it:

- writing it: `set`, `write to`, `add`, a loop's item and key
- listening to it: `after %total% is set, call Recount`
- asking whether it is set or exists

One write does need the variable there: a property written with `!` (`set %report!format% = "md"`) goes on the variable itself, so on one never set it stops. A name PLang answers itself can't be written that way: `set %config!path% = "x"` on a file is refused with `VariableNotWritable`. And it is a change, so the value no longer names who signed it. A property a task sets on its caller's variable is the task's own: the caller doesn't see it. On a file, `%config!size%` is the file's size, before and after the file's content is used.

Steps under an `if`, in an `on error` or in a callback are asked when they run. An `if` that is false does not stop on a variable its steps read.

A variable written inside a name must be there too: `%items[i]%` needs `%items%` and `%i%`, also in `set %items[i]% = 1`.

A template file is different: `{{ name }}` prints nothing for a name that is not there.

(From `test/plan/never-set/`.)

## A field that is not there

The same holds for what is inside a variable. A field, a key or a row that is not there stops the step that reads it, whatever kind of step it is: `%user.phone%` when `%user%` has no `phone`, `%price[product]%` with no such key, `%items[5]%` past the end.

```plang
- set %user% = {name: "Jon"}
- if %user.phone% is empty, write out "no phone"
```

The `if` stops with `VariableNotFound`, and the error says the ways out:

- ask: `if variable %user.phone% exists`
- give it a value: `set default %user.phone% to empty`
- say what the data may hold, with a [schema](../Documentation/v0.2/schema.md): a field the schema has and the data doesn't is empty, and one neither has stops the step. In a dict `as dict of number`, any missing name is empty.

A field that is there with nothing in it is empty, and stops nothing. A filter on rows (`where phone is empty`) names no variable, so a row without the field is matched as before. (From `test/plan/schema/`.)

### What a called goal is given

A goal reads only what is there. A parameter the call does not give was never set, so the goal asks or gives it a default:

```plang
Save
- set default %phone% = "none"
- write out %phone%
```

| The call | `if %phone% is empty` | after `set default %phone% = "none"` | `if variable %phone% exists` |
|---|---|---|---|
| `call Save` | stops | `none` | false |
| `call Save phone=empty` | true | stays empty | true |

`call Save phone=%phone%` with `%phone%` never set stops in the caller, and `Save` does not run. So does `call Save phone=%user.phone%` when `%user%` has no `phone`.

### Names that start with `!`

PLang knows all its own names. One that does not exist (`%!app.nosuch%`) stops the step. One that exists and holds nothing now is empty: with no error being handled, `"Last error: %!error%"` reads `Last error: `, and `"%!error.message%"` is empty too.

### What PLang answers cannot be written into

`%Now%`, `%GUID%` and `%Identity%` are answered by PLang each time they are read. `add "x" to %Now%` or a write to a field of one (`%!error.x%` with no error included) is refused with `VariableNotWritable`.

## Clear a variable

`clear` and `empty` make one variable hold null, whatever it held (a list, a dict, a text). They are the same as setting it to null. The variable stays. `remove %cart%` takes the variable away, and `clear all variables` removes every one.

```plang
- set %cart% = ["pear", "plum"]
- clear %cart%
- assert %cart% is null
- add "apple" to %cart%
- assert %cart.count% equals 1
```

(From `test/plan/build-checks/module/variable/set/ClearThenAdd.test.goal`.)

A variable holding null takes an `add` or a field as one that was never set does: `add "apple" to %cart%` starts a list, and `set %stock.apple% = 2` starts a dict. An empty text is a text, not null, so `add` to it is refused. A field two levels down (`set %stock.apple.count% = 2`) needs `%stock.apple%` to be there; when it is not, the step fails and `%stock%` is left as it was.

## The result of the last step

A step that gives back a value leaves it in `%!data%`, until the next action succeeds. So the next step can read it:

```plang
- sort [3, 1, 2]
- write out %!data%
```

`write to %answer%` keeps it under a name you choose:

```plang
- call Double n=21, write to %answer%
```

Every action that succeeds replaces `%!data%`, a `set` too. Keep it in a name of your own when you need it more than once:

```plang
- set %file% = %!data%
```

Each goal has its own. A goal you call reads yours until one of its own steps answers, and what it answers last is what you read when it returns. A goal that something else starts (an event, a channel, `on error`) is first given what it is about in `%!data%`; see `events.md`.

## Sort and filter

A query (sort, filter, group, distinct) answers a new list. With no `write to`, the answer goes back to the list it read, so `sort %people% by age` leaves `%people%` sorted. A list written in the step has no variable to go back to, so its answer is in `%!data%`.

If a sort can fail and the step carries `on error ignore`, give it a `write to`: without one, a failed sort does not keep the old list in the variable.

## Where a variable lives

- A called goal sees the caller's variables.
- A name the called goal sets for the first time lands with the caller.
- A parameter you pass (`n=21`) is the callee's own. It ends with the call, and the caller's variable of that name is its own again.
- A loop's `item` ends with the loop.
- `remove` takes the name from where a `set` of it would land: removing a parameter inside the called goal leaves the caller's variable as it was.

These are tests that pass: `test/module/variable/scoping`, `test/module/goal/call/ParameterEndsWithTheCall.test.goal`, `test/module/loop/foreach/LoopItemEndsWithTheLoop.test.goal`.

## A variable that comes from outside

A value can say it is a variable, one that names another. Only your own program's are followed. One that was read from a message, a `.plang` file, a stored value or a saved run is never read, so what somebody sends you can't reach your `%password%`.

- The first step that uses it stops with `CreateItemDeclined`. The rest of the message, or of the run, can still be used.
- A value that holds one can't be sent on, saved or put in the store: that step stops with the same error.
- A list of your own program's variables (`%!app.variable.list%`) kept in a saved run holds such values. The run goes on after a `resume`, but that list can't be read.

## System variables

A name that starts with `!` belongs to PLang: `%!data%` is the last result, `%!error%` is the error being handled (`%!error.message%` is its text).

For the actions that work on variables, see `os/system/modules/variable/`.
