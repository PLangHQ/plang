# Variable Module

Set, get, and manage variables in the memory stack.

Variables in PLang use `%percent%` delimiters and support dot notation for object properties, bracket notation for array access, and special accessors like `.first`, `.last`, and `.random`.

## Actions

### set

Store a value in a variable.

```plang
/ Simple values
- set %name% = 'John'
- set %age% = 30
- set %active% = true

/ Objects
- set %user% = {name: "John", age: 30}

/ Arrays
- set %colors% = ["red", "green", "blue"]

/ Set only when unset — useful for goal parameters with a fallback default
- set default %path% = '.'
```

In a quoted text, `\%` is a plain `%` and `\\` before a `%` is one `\`: see [a plain `%`](../../doc/variables.md#a-plain-).

#### `as`: a type or a schema

`as` makes the value that type, or stops the step and leaves the variable as it was.

```plang
- set %count% = "42" as number
- set %form% = %request% as createUser.schema.json
- set %contact% = %request% as {name: text, phone: text}
- set %orders% = %rows% as list of order.schema.json
- set %price% = %rates% as dict of number
- validate %data% as createUser.schema.json
```

A kind named with `as` is the kind the value gets (`set %price% = 3.10 as decimal`), or the step stops: see [math](math.md#type-preservation).

`validate %data% as …` is the same as `set %data% = %data% as …`. A later write is checked too: with `%form%` a createUser whose schema asks for an age of at least 18, `set %form.age% = 12` stops and `%form%` is as it was. What a schema is: [schema](../../Documentation/v0.2/schema.md).

**Parameters:**

| Name | Type | Required | Default | Description |
|------|------|----------|---------|-------------|
| Name | string | yes | — | Variable name |
| Value | object | no | — | Value to store |
| Type | string | no | — | Type hint (int, string, bool, etc.) |
| Default | bool | no | false | When true, only sets if the variable doesn't already exist; existing value wins |

With `type`, a value that can't be read stops the step with the read's own error, and the variable keeps what it held (`set %x% = %got% as text`). A `sensitive` value is a [secret](../../doc/secrets.md).

#### `set default`

`set default` is the natural form for "use this value, but only if the caller hasn't already provided one." It's the typical pattern for goal-parameter fallbacks:

```plang
ProcessFolder
- set default %path% = '.'
- list files in %path%, write to %files%
```

A caller passing `path=/data` overrides the default; a caller passing nothing falls through to `'.'`. A caller passing `path=empty` gave a value, so it stays empty. It is `variable.set` with `Default=true`.

#### Lists and dictionaries are independent copies

When you `set %x% = %y%` and `%y%` is a list or dictionary, `%x%` is a snapshot — a fresh copy. Mutating `%y%` later does **not** bleed into `%x%`:

```plang
- set %a% = ["one", "two"]
- set %b% = %a%
- add "three" to %a%
/ %a% is ["one","two","three"], %b% is still ["one","two"]
```

If you want both names to refer to the same underlying list (so `add` is visible from either), keep using one name — don't re-assign.

### get

Retrieve a variable's value. Usually you reference `%varName%` directly. A variable that was never set stops the step with `VariableNotFound`; to ask whether it is set, use `defined`.

```plang
- get %name%, write to %result%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Variable name to retrieve |

### defined

Ask whether a variable is set, whatever it holds.

```plang
- if %name% is set, call HandleName
- check if variable %name% exists, write to %nameIsSet%
```

`defined` asks about the variable itself; `is empty` asks about what is in it. After `set %name% to empty`, `%name%` is set and empty. When `%name%` was never set, `defined` is false and `if %name% is empty` stops with `VariableNotFound`.

### exists

Ask whether the thing a variable holds or points to is there.

```plang
- if %report% exists, call Send
- check if %url% exists, write to %there%
```

A path, a file and a folder ask the disk, a url asks the server, and nothing is read. Every other value that is there exists, a file name held as plain text too (write `as path`). A path the app may not see is that refusal, not `false`.

Neither action stops on a variable that was never set: both answer `false`. See [variables](../../doc/variables.md#a-variable-that-was-never-set).

**Parameters** (both):

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | variable | yes | The variable asked about |

**Returns:** `true` or `false`.

### remove

Remove a variable from the memory stack.

```plang
- remove variable %tempData%
```

**Parameters:**

| Name | Type | Required | Description |
|------|------|----------|-------------|
| Name | string | yes | Variable name to remove |

### Clear or empty one variable

`clear %cart%` and `empty %cart%` set the variable to null, whatever it held. The variable stays, and a following `add` starts a list in it. This is `variable.set`, not `variable.clear`.

```plang
- clear %cart%
- add "apple" to %cart%
```

### clear

Remove all variables from the current memory scope.

```plang
- clear all variables
```

No parameters.

## Variable Access Patterns

PLang variables support rich access syntax:

```plang
- set %user% = {name: "John", age: 30, addresses: [{street: "Main St", nr: 1}, {street: "Oak Ave", nr: 2}]}

/ Dot notation
- write out %user.name%              / "John"

/ Nested access
- write out %user.addresses[0].street%  / "Main St"

/ Special accessors
- write out %user.addresses.first.street%   / "Main St"
- write out %user.addresses.last.street%    / "Oak Ave"
- write out %user.addresses.random.street%  / random address

/ Dynamic index
- set %idx% = 1
- write out %user.addresses[idx].street%   / "Oak Ave"
```
